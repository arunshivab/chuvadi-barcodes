using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Micro QR from pixels: every version, rotations, blur, noise, mirrored, inverted, mixed with QR.</summary>
public sealed class MicroQrImageTests(ITestOutputHelper output)
{
    private static LuminanceImage Render(string text, int version, MicroQrErrorCorrectionLevel level) =>
        RasterRenderer.Render(MicroQrEncoder.Encode(text, new MicroQrEncodeOptions { Version = version, ErrorCorrection = level }), new RasterRenderOptions { ModuleSize = 1 });

    public static TheoryData<int, MicroQrErrorCorrectionLevel> Symbols() => new()
    {
        { 1, MicroQrErrorCorrectionLevel.DetectionOnly }, { 2, MicroQrErrorCorrectionLevel.L }, { 2, MicroQrErrorCorrectionLevel.M },
        { 3, MicroQrErrorCorrectionLevel.L }, { 3, MicroQrErrorCorrectionLevel.M }, { 4, MicroQrErrorCorrectionLevel.L },
        { 4, MicroQrErrorCorrectionLevel.M }, { 4, MicroQrErrorCorrectionLevel.Q },
    };

    [Theory]
    [MemberData(nameof(Symbols))]
    public void ReadsCleanRenders(int version, MicroQrErrorCorrectionLevel level)
    {
        string text = version == 1 ? "123" : "M" + version + level;
        foreach (int moduleSize in new[] { 2, 3, 5 })
        {
            LuminanceImage image = RasterRenderer.Render(MicroQrEncoder.Encode(text, new MicroQrEncodeOptions { Version = version, ErrorCorrection = level }), new RasterRenderOptions { ModuleSize = moduleSize });
            BarcodeResult r = BarcodeReader.Read(image).Should().ContainSingle().Subject;
            r.Format.Should().Be(BarcodeFormat.MicroQrCode);
            r.Text.Should().Be(text);
            r.Qr!.Version.Should().Be(version);
            r.Qr!.MicroQrLevel.Should().Be(level);
            r.Qr!.QrLevel.Should().BeNull();
        }
    }

    [Fact]
    public void ReadsRotatedBlurredAndNoisyScenes()
    {
        int read = 0;
        List<string> misses = [];
        for (int k = 0; k < 48; k++)
        {
            int version = 2 + (k % 3);
            string text = "MQ" + k;
            LuminanceImage symbol = Render(text, version, MicroQrErrorCorrectionLevel.L);
            double size = symbol.Width * (3 + (k % 4));
            Scene scene = new((int)(size * 2), (int)(size * 2), 235);
            scene.Place(symbol, Scene.Square(size, size, size, k * 7.5, (k % 5) * 0.03, k * 41));
            scene.Blur(0.3 + ((k % 4) * 0.15)).Noise(3 + (k % 6), k);
            IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(scene.ToImage());
            if (results.Count == 1 && results[0].Text == text)
            {
                read++;
            }
            else
            {
                misses.Add($"k={k} v={version}");
            }
        }

        output.WriteLine($"Micro QR scenes: {read}/48; misses {string.Join(", ", misses)}");
        read.Should().Be(48, string.Join(", ", misses));
    }

    [Fact]
    public void ReadsMirroredAndInverted()
    {
        LuminanceImage symbol = Render("FLIP", 3, MicroQrErrorCorrectionLevel.L);
        Scene mirrored = new(150, 150, 240);
        (double X, double Y)[] c = Scene.Square(75, 75, 80, 20);
        mirrored.Place(symbol, [c[1], c[0], c[3], c[2]]);
        BarcodeResult m = BarcodeReader.Read(mirrored.Blur(0.4).ToImage()).Should().ContainSingle().Subject;
        m.Text.Should().Be("FLIP");
        m.Mirrored.Should().BeTrue();
        BarcodeReader.Read(mirrored.ToImage(), new ReadOptions { TryMirrored = false }).Should().BeEmpty();

        Scene inverted = new(150, 150, 15);
        inverted.Place(symbol, Scene.Square(75, 75, 80, -15), invert: true);
        BarcodeResult i = BarcodeReader.Read(inverted.Blur(0.4).ToImage()).Should().ContainSingle().Subject;
        i.Text.Should().Be("FLIP");
        i.Inverted.Should().BeTrue();
    }

    [Fact]
    public void ReadsMicroQrNextToQrAndHonoursTheFormatFilter()
    {
        Scene scene = new(700, 360, 240);
        LuminanceImage qrSymbol = RasterRenderer.Render(QrEncoder.Encode("big brother", new QrEncodeOptions { Version = 3 }), new RasterRenderOptions { ModuleSize = 1 });
        scene.Place(qrSymbol, Scene.Square(180, 180, 37 * 7, 4));
        scene.Place(Render("SMALL", 3, MicroQrErrorCorrectionLevel.M), Scene.Square(520, 180, 19 * 8, -8));
        LuminanceImage image = scene.Blur(0.5).ToImage();
        IReadOnlyList<BarcodeResult> both = BarcodeReader.Read(image);
        both.Select(r => (r.Format, r.Text)).Should().Equal((BarcodeFormat.QrCode, "big brother"), (BarcodeFormat.MicroQrCode, "SMALL"));
        BarcodeReader.Read(image, new ReadOptions { Formats = BarcodeFormats.MicroQrCode }).Should().ContainSingle().Which.Text.Should().Be("SMALL");
        BarcodeReader.Read(image, new ReadOptions { Formats = BarcodeFormats.QrCode }).Should().ContainSingle().Which.Text.Should().Be("big brother");
    }
}
