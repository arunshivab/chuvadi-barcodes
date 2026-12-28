using System;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// A Micro QR seen at a steep angle is squashed along one axis, and blur then joins the finder's
/// ring to its core along that axis (tuning photos B03, B08, B13 at 45°). The ring edge is then much
/// nearer the centre than the finder's average module size predicts, the first look gets the axes
/// wrong, and a second look with a ring-edge walk from inside the core reads it (0.2.0 T2-4).
/// </summary>
public sealed class MicroSecondLookTests
{
    public static TheoryData<double, double, int> Cases => new()
    {
        // squash (short axis / long axis), rotation in degrees, seed
        { 0.55, 0, 1 },
        { 0.5, 0, 2 },
        { 0.55, 15, 3 },
        { 0.6, -20, 4 },
        { 0.5, 90, 5 },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReadsASquashedBlurredMicroQr(double squash, double degrees, int seed)
    {
        MicroQrSymbol symbol = MicroQrEncoder.Encode("B03 0", new MicroQrEncodeOptions { Version = 2, ErrorCorrection = MicroQrErrorCorrectionLevel.M });
        LuminanceImage flat = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });

        // 15 px modules along the long axis, squash x 15 along the short one; the far edge 10 %
        // shorter (keystone); heavy blur and low contrast, as in harsh light at 45 degrees.
        double long_ = 15 * flat.Width;
        double short_ = long_ * squash;
        (double X, double Y)[] corners = Quad(300, 220, long_, short_, degrees, keystone: 0.1);
        LuminanceImage image = new Scene(600, 440)
            .Place(flat, corners)
            .Blur(15 * squash * 0.5)
            .Contrast(0.45, 70)
            .Noise(3, seed)
            .ToImage();

        BarcodeReader.Read(image).Should().ContainSingle($"seed {seed}").Which.Text.Should().Be("B03 0");
    }

    [Fact]
    public void SecondLooksAreCountedAndComeAfterEveryFirstAttempt()
    {
        MicroQrSymbol symbol = MicroQrEncoder.Encode("B03 0", new MicroQrEncodeOptions { Version = 2, ErrorCorrection = MicroQrErrorCorrectionLevel.M });
        LuminanceImage flat = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });
        double long_ = 15 * flat.Width;

        // The second theory case: since D-055 the first look reads the 0.55 / seed 1 scene, so
        // this test uses one whose first look still fails.
        LuminanceImage image = new Scene(600, 440)
            .Place(flat, Quad(300, 220, long_, long_ * 0.5, 0, keystone: 0.1))
            .Blur(15 * 0.5 * 0.5)
            .Contrast(0.45, 70)
            .Noise(3, 2)
            .ToImage();

        ReadStats stats = new();
        BarcodeReader.Read(image, null, default, stats).Should().ContainSingle();
        stats.MicroSecondLooks.Should().BeGreaterThan(0, "the first look failed");
        stats.Attempts.Should().BeLessThanOrEqualTo(ReadLimits.Default.MaxSymbolAttempts);
    }

    // A long_ x short_ rectangle centred at (cx, cy), the short side's far edge shortened by
    // keystone, then rotated.
    private static (double X, double Y)[] Quad(double cx, double cy, double long_, double short_, double degrees, double keystone)
    {
        double a = degrees * Math.PI / 180;
        (double X, double Y)[] local =
        [
            (-0.5 * long_ * (1 - keystone), -0.5 * short_),
            (0.5 * long_ * (1 - keystone), -0.5 * short_),
            (0.5 * long_, 0.5 * short_),
            (-0.5 * long_, 0.5 * short_),
        ];
        (double X, double Y)[] result = new (double, double)[4];
        for (int i = 0; i < 4; i++)
        {
            (double x, double y) = local[i];
            result[i] = (cx + (x * Math.Cos(a)) - (y * Math.Sin(a)), cy + (x * Math.Sin(a)) + (y * Math.Cos(a)));
        }

        return result;
    }
}
