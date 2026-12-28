using System;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// A QR whose one finder can't be detected (a hard shadow edge across it, glare, a sticker): the
/// other two are found, the third is placed where a square symbol puts it, and the symbol is read
/// from its timing patterns and data (0.2.0 T2-10, D-060).
/// </summary>
public sealed class PairInferenceTests
{
    public enum Hidden
    {
        TopLeft,
        TopRight,
        BottomLeft,
    }

    public static TheoryData<int, Hidden, double> Cases => new()
    {
        // version, the finder hidden, rotation in degrees
        { 1, Hidden.TopLeft, 0 },
        { 2, Hidden.TopRight, 20 },
        { 3, Hidden.BottomLeft, -35 },
        { 5, Hidden.TopLeft, 50 },
        { 7, Hidden.TopRight, 0 },
        { 10, Hidden.BottomLeft, 15 },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReadsAQrWithOneFinderHidden(int version, Hidden hidden, double degrees)
    {
        string text = $"HIDDEN FINDER V{version}";
        LuminanceImage image = Scene(version, hidden, degrees, text);
        ReadStats stats = new();

        BarcodeReader.Read(image, null, default, stats).Should().ContainSingle().Which.Text.Should().Be(text);
        stats.PairInferences.Should().BeGreaterThan(0, "two finders are all there is to find");
        stats.Attempts.Should().BeLessThanOrEqualTo(ReadLimits.Default.MaxSymbolAttempts);
    }

    [Fact]
    public void AWholeSymbolNeedsNoInference()
    {
        ReadStats stats = new();
        LuminanceImage image = Scene(3, null, 20, "WHOLE");

        BarcodeReader.Read(image, null, default, stats).Should().ContainSingle().Which.Text.Should().Be("WHOLE");
        stats.PairInferences.Should().Be(0, "inference runs only for finders no triple used");
    }

    // The symbol at 5 px a module, turned by degrees about the scene centre, with the hidden finder's
    // 7 × 7 modules (and its separator) painted the light colour.
    private static LuminanceImage Scene(int version, Hidden? hidden, double degrees, string text)
    {
        LuminanceImage flat = RasterRenderer.Render(QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = QrErrorCorrectionLevel.M }), new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });
        int n = flat.Width;
        byte[] pixels = new byte[n * n];
        for (int y = 0; y < n; y++)
        {
            flat.Pixels.Span.Slice(y * flat.Stride, n).CopyTo(pixels.AsSpan(y * n));
        }

        if (hidden is Hidden h)
        {
            (int x0, int y0) = h switch
            {
                Hidden.TopLeft => (0, 0),
                Hidden.TopRight => (n - 8, 0),
                _ => (0, n - 8),
            };
            for (int y = y0; y < y0 + 8; y++)
            {
                for (int x = x0; x < x0 + 8; x++)
                {
                    pixels[(y * n) + x] = 255;
                }
            }
        }

        LuminanceImage symbol = LuminanceImage.FromGray8(pixels, n, n, n);
        double w = n * 5.0;
        int size = (int)(w * 1.8) + 40;
        double c = size / 2.0;
        double a = degrees * Math.PI / 180;
        (double X, double Y)[] corners = [.. new (double X, double Y)[] { (-w / 2, -w / 2), (w / 2, -w / 2), (w / 2, w / 2), (-w / 2, w / 2) }
            .Select(p => (c + (p.X * Math.Cos(a)) - (p.Y * Math.Sin(a)), c + (p.X * Math.Sin(a)) + (p.Y * Math.Cos(a))))];
        return new Scene(size, size).Place(symbol, corners).Blur(0.6).Noise(3, version).ToImage();
    }
}
