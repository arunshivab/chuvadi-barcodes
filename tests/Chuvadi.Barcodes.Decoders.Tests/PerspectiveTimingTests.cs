using System;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// A large QR seen at a steep angle, one side much nearer the camera (tuning photos A22, A24): the
/// three finder centres give no perspective, the finder-edge corner misses, and every version's
/// timing check failed. The timing patterns are walked between lines measured at each finder's own
/// outer ring, and the map through the walked modules reads the symbol (0.2.0 T2-5, D-054).
/// </summary>
public sealed class PerspectiveTimingTests
{
    // The quads are the corner positions of the two tuning-photo symbols (top-left, top-right,
    // bottom-right, bottom-left), scaled; only the geometry is taken, no pixels.
    private static readonly (double X, double Y)[] NearBottomV10 = [(510, 432), (1617, 390), (1866, 1353), (390, 1413)];
    private static readonly (double X, double Y)[] NearBottomV20 = [(762, 519), (2256, 528), (2505, 1962), (516, 1947)];

    public static TheoryData<int, double, int, double> Cases => new()
    {
        // version (10: the first quad, 20: the second), scale, quarter turns, blur
        { 10, 0.5, 1, 0 },
        { 10, 0.5, 1, 2 },
        { 10, 0.5, 2, 0 },
        { 10, 0.5, 3, 1 },
        { 10, 0.35, 0, 0 },
        { 10, 0.35, 3, 0 },
        { 20, 0.5, 2, 0 },
        { 20, 0.5, 2, 2 },
        { 20, 0.5, 3, 1 },
        { 20, 0.35, 2, 0 },
        { 20, 0.35, 3, 1 },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReadsAQrWithStrongPerspective(int version, double scale, int turns, double blur)
    {
        string text = $"PERSPECTIVE V{version}";
        QrErrorCorrectionLevel level = version == 10 ? QrErrorCorrectionLevel.M : QrErrorCorrectionLevel.H;
        LuminanceImage flat = RasterRenderer.Render(QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = level }), new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });
        (double X, double Y)[] quad = version == 10 ? NearBottomV10 : NearBottomV20;
        double minX = quad.Min(p => p.X);
        double minY = quad.Min(p => p.Y);
        (double X, double Y)[] placed = [.. quad.Select(p => (((p.X - minX) * scale) + 60, ((p.Y - minY) * scale) + 60))];
        int width = (int)(placed.Max(p => p.X) + 60);
        int height = (int)(placed.Max(p => p.Y) + 60);

        // The symbol turned by quarter turns inside the same quad.
        (double X, double Y)[] corners = [.. Enumerable.Range(0, 4).Select(i => placed[(i + turns) % 4])];
        LuminanceImage image = new Scene(width, height).Place(flat, corners).Blur(blur).Noise(3, 7).ToImage();

        ReadStats stats = new();
        BarcodeReader.Read(image, null, default, stats).Should().ContainSingle().Which.Text.Should().Be(text);
        stats.Attempts.Should().BeLessThanOrEqualTo(ReadLimits.Default.MaxSymbolAttempts);
    }

    [Fact]
    public void TheWalkCountsTheTimingPatternThroughASpeck()
    {
        const int Module = 8;
        const int Quiet = 4;
        const int Version = 10;
        const int N = (4 * Version) + 17;
        (GreyImage image, BlockThreshold threshold) = Straight(Version, Module, Quiet, speck: true);
        double row = (Quiet + 6.5) * Module;
        (double X, double Y) from = ((Quiet + 3.5) * Module, row);
        (double X, double Y) to = ((Quiet + N - 3.5) * Module, row);

        TimingWalk? walk = QrSampler.WalkTiming(image, threshold, false, from, to, Module, Module);

        walk.Should().NotBeNull("a one-pixel fleck is not a module");
        walk!.Size.Should().Be(N);
        walk.Centres.Should().HaveCount(N - 14);
        for (int k = 0; k < walk.Centres.Length; k++)
        {
            Math.Abs(walk.Centres[k].X - ((Quiet + k + 7.5) * Module)).Should().BeLessThan(0.3 * Module, $"module {k + 7}");
        }
    }

    [Fact]
    public void TheWalkRefusesABrokenPattern()
    {
        const int Module = 8;
        const int Quiet = 4;
        (GreyImage image, BlockThreshold threshold) = Straight(10, Module, Quiet, speck: false);

        // One row too low: the line runs through the separator and data, not the timing pattern.
        double row = (Quiet + 7.5) * Module;
        QrSampler.WalkTiming(image, threshold, false, ((Quiet + 3.5) * Module, row), ((Quiet + 57 - 3.5) * Module, row), Module, Module).Should().BeNull();
    }

    [Fact]
    public void TheOuterRingCentreIsOnRowSix()
    {
        const int Module = 8;
        const int Quiet = 4;
        (GreyImage image, BlockThreshold threshold) = Straight(10, Module, Quiet, speck: false);
        (double X, double Y) centre = ((Quiet + 3.5) * Module, (Quiet + 3.5) * Module);

        (double X, double Y)? down = QrSampler.OuterRingCentre(image, threshold, false, centre, (0, 1), Module);
        (double X, double Y)? across = QrSampler.OuterRingCentre(image, threshold, false, centre, (1, 0), Module);

        down.Should().NotBeNull();
        across.Should().NotBeNull();
        Math.Abs(down!.Value.Y - ((Quiet + 6.5) * Module)).Should().BeLessThan(0.2 * Module);
        Math.Abs(across!.Value.X - ((Quiet + 6.5) * Module)).Should().BeLessThan(0.2 * Module);

        // From a point that isn't a finder centre there's no such ring.
        QrSampler.OuterRingCentre(image, threshold, false, (2.0 * Module, 2.0 * Module), (0, 1), Module).Should().BeNull();
    }

    // A straight-on QR, Module pixels per module; with speck, a one-pixel light line across the
    // dark timing module 8 of row 6.
    private static (GreyImage Image, BlockThreshold Threshold) Straight(int version, int module, int quiet, bool speck)
    {
        LuminanceImage rendered = RasterRenderer.Render(QrEncoder.Encode("SPECK", new QrEncodeOptions { Version = version, ErrorCorrection = QrErrorCorrectionLevel.M }), new RasterRenderOptions { ModuleSize = module, QuietZone = quiet });
        byte[] pixels = new byte[rendered.Width * rendered.Height];
        for (int y = 0; y < rendered.Height; y++)
        {
            rendered.Pixels.Span.Slice(y * rendered.Stride, rendered.Width).CopyTo(pixels.AsSpan(y * rendered.Width));
        }

        if (speck)
        {
            int x = ((quiet + 8) * module) + (module / 2);
            for (int y = (quiet + 6) * module; y < (quiet + 7) * module; y++)
            {
                pixels[(y * rendered.Width) + x] = 255;
            }
        }

        GreyImage image = GreyImage.From(LuminanceImage.FromGray8(pixels, rendered.Width, rendered.Height, rendered.Width));
        return (image, BlockThreshold.Compute(image, true));
    }
}
