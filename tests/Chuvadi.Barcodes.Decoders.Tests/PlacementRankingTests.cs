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

/// <summary>
/// T5-14 (D-910): Micro QR placement slots on small, tilted symbols. Measured (TRACE §15, T5f): the
/// four-slot cut never removed the true size here, because the true size never passed the timing gate
/// in the scenes it missed. These tests pin today's levels so a later fix (T5-15) shows as a gain and
/// a regression shows as a failure.
/// </summary>
public sealed class PlacementRankingTests(ITestOutputHelper output)
{
    /// <summary>
    /// The scenes: M1–M4 with 4 px modules, tilted 20–32° with the camera 1.5 code widths away,
    /// light blur and noise, like the corpus perspective images where the true size went missing.
    /// </summary>
    internal static IEnumerable<(int Version, double Tilt, int Index, LuminanceImage Image, Homography Truth)> Scenes()
    {
        int index = 0;
        foreach (int version in new[] { 1, 2, 3, 4 })
        {
            foreach (double tilt in new[] { 20.0, 26.0, 32.0 })
            {
                foreach (double axis in new[] { 10.0, 80.0, 150.0, 230.0, 300.0 })
                {
                    string text = version == 1 ? "12345" : "T5F" + index;
                    MicroQrEncodeOptions options = version == 1
                        ? new MicroQrEncodeOptions { Version = 1, ErrorCorrection = MicroQrErrorCorrectionLevel.DetectionOnly }
                        : new MicroQrEncodeOptions { Version = version, ErrorCorrection = MicroQrErrorCorrectionLevel.L };
                    LuminanceImage symbol = RasterRenderer.Render(MicroQrEncoder.Encode(text, options), new RasterRenderOptions { ModuleSize = 1 });
                    int n = (2 * version) + 9;
                    double q = (symbol.Width - n) / 2.0;
                    (double X, double Y)[] corners = Scene.Tilted(160, 160, symbol.Width * 4, axis / 2, tilt, axis);
                    LuminanceImage image = new Scene(320, 320, 235).Place(symbol, corners).Blur(0.6).Noise(3, index).ToImage();
                    Homography truth = Homography.FromPoints([(-q, -q), (n + q, -q), (n + q, n + q), (-q, n + q)], corners)!;
                    yield return (version, tilt, index, image, truth);
                    index++;
                }
            }
        }
    }

    [Fact]
    public void TheTrueSizeReachesAPlacementSlot()
    {
        int scenes = 0;
        int reached = 0;
        List<string> misses = [];
        foreach ((int version, double tilt, int index, LuminanceImage image, Homography truth) in Scenes())
        {
            scenes++;
            int n = (2 * version) + 9;
            GreyImage grey = GreyImage.From(image);
            BlockThreshold threshold = BlockThreshold.Compute(grey, local: true);
            (double X, double Y) centre = truth.Map(3.5, 3.5);
            (double X, double Y) step = truth.Map(4.5, 3.5);
            double module = Math.Sqrt(((step.X - centre.X) * (step.X - centre.X)) + ((step.Y - centre.Y) * (step.Y - centre.Y)));
            List<MicroQrLocator.Placement> placements = MicroQrLocator.Locate(grey, threshold, inverted: false, centre, module, allowMirrored: true);
            placements.Count.Should().BeLessThanOrEqualTo(MicroQrLocator.MaxPlacements, "the slot cap is unchanged");

            // The true size, in the true orientation: the symbol's centre lands within 1.5 modules of the truth.
            (double X, double Y) middle = truth.Map(n / 2.0, n / 2.0);
            bool found = placements.Any(p =>
            {
                if (p.Size != n || p.Mirrored)
                {
                    return false;
                }

                (double X, double Y) m = p.Map.Map(n / 2.0, n / 2.0);
                return Math.Sqrt(((m.X - middle.X) * (m.X - middle.X)) + ((m.Y - middle.Y) * (m.Y - middle.Y))) < 1.5 * module;
            });
            if (found)
            {
                reached++;
            }
            else
            {
                misses.Add($"#{index} M{version} tilt {tilt}: slots {string.Join(", ", placements.Select(p => $"{p.Size}{(p.Mirrored ? "m" : string.Empty)}:{p.Score:F2}"))}");
            }
        }

        misses.ForEach(output.WriteLine);
        output.WriteLine($"true size reached a slot in {reached}/{scenes}");
        // Measured: 50 of 60 at T5f, 60 of 60 since T5-15. The floor is one below, for floating-point
        // differences between platforms.
        reached.Should().BeGreaterThanOrEqualTo(59);
    }

    [Fact]
    public void ReadsSmallTiltedMicroQr()
    {
        int scenes = 0;
        int read = 0;
        foreach ((int version, double tilt, int index, LuminanceImage image, Homography _) in Scenes())
        {
            scenes++;
            string text = version == 1 ? "12345" : "T5F" + index;
            IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
            results.Where(r => r.Text != text).Should().BeEmpty("a wrong read is never acceptable");
            if (results.Count == 1)
            {
                read++;
            }
        }

        output.WriteLine($"read {read}/{scenes}");
        // Measured: 29 of 60 at T5f, 51 of 60 since T5-15. The floor is one below, for floating-point
        // differences between platforms.
        read.Should().BeGreaterThanOrEqualTo(50);
    }
}
