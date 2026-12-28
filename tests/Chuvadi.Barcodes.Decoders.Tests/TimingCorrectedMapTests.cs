using System;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Geometry;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// A QR on a page that isn't flat (tuning photo A03; curled pages): no single homography fits it.
/// The alignment-anchored map, corrected along the walked timing patterns, fits both (0.2.0 T2-8,
/// D-058).
/// </summary>
public sealed class TimingCorrectedMapTests
{
    public static TheoryData<double, double, double> Curled => new()
    {
        // module size, cylinder radius as a share of the symbol width, axis degrees; then blur
        { 6, 0.6, 0 },
        { 6, 0.6, 30 },
        { 6, 0.6, 90 },
        { 9, 0.6, 0 },
        { 9, 0.6, 30 },
        { 9, 0.6, 90 },
    };

    [Theory]
    [MemberData(nameof(Curled))]
    public void ReadsAQrOnATightlyCurledPage(double module, double radius, double axis)
    {
        const string Text = "BENT PAGE V5";
        LuminanceImage flat = RasterRenderer.Render(QrEncoder.Encode(Text, new QrEncodeOptions { Version = 5, ErrorCorrection = QrErrorCorrectionLevel.Q }), new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });
        double width = 37 * module;
        int size = (int)(width * 1.6) + 100;
        foreach (double blur in new[] { 0.0, 1.5 })
        {
            LuminanceImage image = new Scene(size, size).PlaceOnCylinder(flat, size / 2.0, size / 2.0, width, width * radius, axis).Blur(blur).Noise(3, 3).ToImage();
            ReadStats stats = new();

            BarcodeReader.Read(image, null, default, stats).Should().ContainSingle($"blur {blur}").Which.Text.Should().Be(Text);
            stats.Attempts.Should().BeLessThanOrEqualTo(ReadLimits.Default.MaxSymbolAttempts);
        }
    }

    [Fact]
    public void ItIsExactAtTheFindersTheAlignmentAndTheWalkedModules()
    {
        const int N = 37;
        Homography anchored = Homography.FromPoints([(0, 0), (N, 0), (N, N), (0, N)], [(100, 100), (470, 110), (480, 480), (90, 470)])!;

        // Walked centres displaced from the anchored map by a smooth bulge.
        (double X, double Y)[] row = [.. Enumerable.Range(0, N - 14).Select(k => Bulge(anchored.Map(k + 7.5, 6.5), k))];
        (double X, double Y)[] column = [.. Enumerable.Range(0, N - 14).Select(k => Bulge(anchored.Map(6.5, k + 7.5), -k))];

        TimingCorrectedMap map = TimingCorrectedMap.Create(anchored, N, N - 7, row, column)!;

        for (int k = 0; k < N - 14; k++)
        {
            Close(map.Map(k + 7.5, 6.5), row[k]);
            Close(map.Map(6.5, k + 7.5), column[k]);
        }

        foreach ((double u, double v) in new[] { (3.5, 3.5), (N - 3.5, 3.5), (3.5, N - 3.5), (N - 6.5, N - 6.5) })
        {
            Close(map.Map(u, v), anchored.Map(u, v));
        }
    }

    [Fact]
    public void ItRefusesWalksOfTheWrongLength()
    {
        Homography anchored = Homography.FromPoints([(0, 0), (25, 0), (25, 25), (0, 25)], [(0, 0), (250, 0), (250, 250), (0, 250)])!;
        (double X, double Y)[] tooShort = new (double X, double Y)[10];

        TimingCorrectedMap.Create(anchored, 25, 18, tooShort, new (double X, double Y)[11]).Should().BeNull();
    }

    private static (double X, double Y) Bulge((double X, double Y) p, int k) => (p.X + (3 * Math.Sin(k / 4.0)), p.Y + (2 * Math.Cos(k / 5.0)));

    private static void Close((double X, double Y) actual, (double X, double Y) expected)
    {
        actual.X.Should().BeApproximately(expected.X, 1e-6);
        actual.Y.Should().BeApproximately(expected.Y, 1e-6);
    }
}
