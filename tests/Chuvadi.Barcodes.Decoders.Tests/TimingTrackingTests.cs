using System;
using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.Geometry;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>B-48 (2): the least-squares homography fit and Micro QR timing-pattern tracking (TRACE §15).</summary>
public sealed class TimingTrackingTests(ITestOutputHelper output)
{
    [Fact]
    public void LeastSquaresFitRecoversAnExactHomographyFromManyPoints()
    {
        (double U, double V)[] square = [(0, 0), (17, 0), (17, 17), (0, 17)];
        (double X, double Y)[] quad = [(120.5, 80.25), (310.75, 101.5), (289.0, 333.125), (95.5, 290.0)];
        Homography truth = Homography.FromPoints(square, quad)!;
        List<(double U, double V)> from = [];
        for (int k = 0; k <= 17; k++)
        {
            from.Add((k + 0.5, 0.5));
            from.Add((0.5, k + 0.5));
        }

        (double X, double Y)[] to = [.. from.Select(p => truth.Map(p.U, p.V))];
        Homography fit = Homography.FitLeastSquares([.. from], to)!;
        foreach ((double u, double v) in new[] { (17.0, 17.0), (8.5, 8.5), (0.0, 17.0), (17.0, 0.0) })
        {
            (double X, double Y) a = truth.Map(u, v);
            (double X, double Y) b = fit.Map(u, v);
            Math.Abs(a.X - b.X).Should().BeLessThan(1e-6);
            Math.Abs(a.Y - b.Y).Should().BeLessThan(1e-6);
        }
    }

    [Fact]
    public void LeastSquaresFitRefusesTooFewOrMismatchedPoints()
    {
        Homography.FitLeastSquares([(0, 0), (1, 0), (0, 1)], [(0, 0), (1, 0), (0, 1)]).Should().BeNull();
        Homography.FitLeastSquares([(0, 0), (1, 0), (0, 1), (1, 1)], [(0, 0), (1, 0), (0, 1)]).Should().BeNull();
    }

    [Fact]
    public void TrackingFindsTheFarCornerOfATiltedMicroQr()
    {
        const int N = 17;
        LuminanceImage symbol = RasterRenderer.Render(
            MicroQrEncoder.Encode("TILTED M4", new MicroQrEncodeOptions { Version = 4, ErrorCorrection = MicroQrErrorCorrectionLevel.L }),
            new RasterRenderOptions { ModuleSize = 1 });
        double q = (symbol.Width - N) / 2.0;
        List<string> lines = [];
        int tracked = 0;
        double worstTracked = 0;
        double worstAffine = 0;
        int cases = 0;
        foreach (double tilt in new[] { 30.0, 40.0, 50.0 })
        {
            foreach (double axis in new[] { 0.0, 45.0, 90.0, 135.0, 200.0, 290.0 })
            {
                cases++;
                (double X, double Y)[] corners = Scene.Tilted(300, 300, symbol.Width * 9, axis / 3, tilt, axis);
                LuminanceImage image = new Scene(600, 600, 235).Place(symbol, corners).ToImage();
                Homography truth = Homography.FromPoints([(-q, -q), (N + q, -q), (N + q, N + q), (-q, N + q)], corners)!;
                Homography affine = Homography.Affine((3.5, 3.5), (4.5, 3.5), (3.5, 4.5), truth.Map(3.5, 3.5), truth.Map(4.5, 3.5), truth.Map(3.5, 4.5))!;
                GreyImage grey = GreyImage.From(image);
                BlockThreshold threshold = BlockThreshold.Compute(grey, local: true);
                double affineError = ModulesApart(truth, affine, N);
                worstAffine = Math.Max(worstAffine, affineError);
                Homography? map = MicroQrLocator.TrackTiming(grey, threshold, inverted: false, affine, N);
                string result = "none";
                if (map is not null)
                {
                    tracked++;
                    double e = ModulesApart(truth, map, N);
                    worstTracked = Math.Max(worstTracked, e);
                    result = e.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                }

                lines.Add($"tilt {tilt} axis {axis}: affine {affineError:F3} tracked {result}");
            }
        }

        lines.ForEach(output.WriteLine);
        output.WriteLine($"tracked {tracked}/{cases}, worst tracked {worstTracked:F3}, worst affine {worstAffine:F3}");
        // Measured (TRACE §15): 16 of 18 tracked; the affine map misses by 1.9–6.8 modules. The two
        // that don't track are 50° with the camera 1.5 code widths away. Worst tracked: 0.61 at T5e;
        // 0.84 since T5-15 (the measured module size is a 7-module average, which strong perspective
        // skews in this one extreme render, 50° at 1.5 code widths). The end-to-end guard is
        // ReadsStronglyTiltedMicroQr, which went from 11 to 23 of 24 with the same change.
        tracked.Should().BeGreaterThanOrEqualTo(16);
        worstTracked.Should().BeLessThan(0.9);
        worstAffine.Should().BeGreaterThan(1.5);
    }

    /// <summary>Micro QR M2–M4 tilted 30–45° with the camera 1.5 code widths away, 8 px modules, light blur and noise.</summary>
    [Fact]
    public void ReadsStronglyTiltedMicroQr()
    {
        int read = 0;
        List<string> misses = [];
        for (int k = 0; k < 24; k++)
        {
            int version = 2 + (k % 3);
            string text = "TILT" + k;
            LuminanceImage symbol = RasterRenderer.Render(
                MicroQrEncoder.Encode(text, new MicroQrEncodeOptions { Version = version, ErrorCorrection = MicroQrErrorCorrectionLevel.L }),
                new RasterRenderOptions { ModuleSize = 1 });
            double tilt = 30 + ((k % 4) * 5);
            (double X, double Y)[] corners = Scene.Tilted(250, 250, symbol.Width * 8, k * 15, tilt, k * 37);
            LuminanceImage image = new Scene(500, 500, 235).Place(symbol, corners).Blur(0.5).Noise(3, k).ToImage();
            IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
            results.Where(r => r.Text != text).Should().BeEmpty();
            if (results.Count == 1)
            {
                read++;
            }
            else
            {
                misses.Add($"M{version} tilt {tilt} turn {k * 15} axis {k * 37}");
            }
        }

        misses.ForEach(output.WriteLine);
        output.WriteLine($"read {read}/24");
        // Measured (TRACE §15): 0 of 24 without tracking, 11 with it (T5e), 23 with T5-15. The floor
        // is one below, for floating-point differences between platforms; wrong reads must stay at none.
        read.Should().BeGreaterThanOrEqualTo(22);
    }

    /// <summary>The worst distance, in modules, between where two maps put the module centres of the far row and column.</summary>
    private static double ModulesApart(Homography truth, Homography map, int n)
    {
        double worst = 0;
        double module = Distance(truth.Map(0, 0), truth.Map(n, 0)) / n;
        for (int k = 0; k < n; k++)
        {
            worst = Math.Max(worst, Distance(truth.Map(k + 0.5, n - 0.5), map.Map(k + 0.5, n - 0.5)) / module);
            worst = Math.Max(worst, Distance(truth.Map(n - 0.5, k + 0.5), map.Map(n - 0.5, k + 0.5)) / module);
        }

        return worst;
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
