using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// T3 bar: clean images and scans. Rotation 0–345°; perspective shrinking the far edge by up to
/// 26 %; blur up to σ = 0.45 module; noise σ up to 32 grey levels; light falling to 25 %;
/// contrast down to 25 %; 1.6–12 px per module; several codes; inverted; mirrored. Heavier
/// conditions (the camera families of the Rule 5 test plan) are T5.
/// </summary>
public sealed class SyntheticSceneTests(ITestOutputHelper output)
{
    private static LuminanceImage Render(string text, int version, QrErrorCorrectionLevel level = QrErrorCorrectionLevel.M) =>
        RasterRenderer.Render(QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = level }), new RasterRenderOptions { ModuleSize = 1 });

    public static TheoryData<string> Conditions() => ["rotate", "tilt", "blur", "noise", "light", "contrast", "scale"];

    [Theory]
    [MemberData(nameof(Conditions))]
    public void ReadsEveryCaseOfACondition(string condition)
    {
        int total = 0;
        int read = 0;
        List<string> misses = [];
        for (int k = 0; k < 24; k++)
        {
            int version = new[] { 1, 2, 4, 7, 10, 15 }[k % 6];
            string text = version == 1 ? condition[..3] + k : "Scene " + condition + " " + k;
            LuminanceImage symbol = Render(text, version);
            int modules = symbol.Width;
            double moduleSize = condition == "scale" ? 1.6 + (k * 0.45) : 4;
            double size = modules * moduleSize;
            int canvas = (int)(size * 1.6) + 20;
            Scene scene = new(canvas, canvas, 235);
            double angle = condition == "rotate" ? k * 15.0 : 3;
            double tilt = condition == "tilt" ? 0.05 + (0.009 * k) : 0;
            scene.Place(symbol, Scene.Square(canvas / 2.0, canvas / 2.0, size, angle, tilt, k * 37));
            scene.Blur(condition == "blur" ? 0.3 + (0.065 * k) : 0.4);
            if (condition == "noise")
            {
                scene.Noise(4 + (k * 1.2), k);
            }

            if (condition == "light")
            {
                scene.Light(1.0, 0.25 + (0.02 * k), 1.0, 0.7);
            }

            if (condition == "contrast")
            {
                scene.Contrast(0.25 + (0.02 * k), -40 + (3 * k));
            }

            total++;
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

        output.WriteLine($"{condition}: {read}/{total} read; misses: {string.Join(", ", misses)}");
        read.Should().Be(total, string.Join(", ", misses));
    }

    [Fact]
    public void ReadsSeveralCodesInOrder()
    {
        Scene scene = new(900, 700, 240);
        string[] texts = ["first", "second", "third", "fourth"];
        (double, double)[] centres = [(200, 160), (650, 170), (210, 520), (660, 540)];
        for (int i = 0; i < 4; i++)
        {
            scene.Place(Render(texts[i], 2 + i), Scene.Square(centres[i].Item1, centres[i].Item2, 200, (i * 7) - 10));
        }

        // Order (B-50): rows top to bottom, each row left to right, by each symbol's first corner.
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(scene.Blur(0.5).ToImage());
        results.Select(r => r.Text).Should().Equal(texts);
    }

    [Fact]
    public void ReadsInvertedSymbolsOnlyWhenAllowed()
    {
        Scene scene = new(400, 400, 20);
        scene.Place(Render("inverted", 3), Scene.Square(200, 200, 230, 10), invert: true);
        LuminanceImage image = scene.Blur(0.4).ToImage();
        BarcodeResult result = BarcodeReader.Read(image).Should().ContainSingle().Subject;
        result.Text.Should().Be("inverted");
        result.Inverted.Should().BeTrue();
        BarcodeReader.Read(image, new ReadOptions { TryInverted = false }).Should().BeEmpty();
        BarcodeReader.Read(image, new ReadOptions { Effort = ReadEffort.Fast }).Should().BeEmpty();
        BarcodeReader.Read(image, new ReadOptions { Effort = ReadEffort.Fast, TryInverted = true }).Should().ContainSingle();
    }

    [Fact]
    public void ReadsMirroredSymbolsOnlyWhenAllowed()
    {
        LuminanceImage symbol = Render("mirrored", 4);
        Scene scene = new(400, 400, 240);

        // Mirror: swap the corner order left ↔ right.
        (double X, double Y)[] c = Scene.Square(200, 200, 250, 5);
        scene.Place(symbol, [c[1], c[0], c[3], c[2]]);
        LuminanceImage image = scene.Blur(0.4).ToImage();
        BarcodeResult result = BarcodeReader.Read(image).Should().ContainSingle().Subject;
        result.Text.Should().Be("mirrored");
        result.Mirrored.Should().BeTrue();
        BarcodeReader.Read(image, new ReadOptions { TryMirrored = false }).Should().BeEmpty();
    }

    [Fact]
    public void FindsNothingInBlankAndTextureImages()
    {
        BarcodeReader.Read(new Scene(300, 200, 255).ToImage()).Should().BeEmpty();
        BarcodeReader.Read(new Scene(300, 200, 128).Noise(40, 1).ToImage()).Should().BeEmpty();
        byte[] checker = new byte[256 * 256];
        for (int i = 0; i < checker.Length; i++)
        {
            checker[i] = (byte)((((i % 256) / 4) + (i / 256 / 4)) % 2 == 0 ? 0 : 255);
        }

        BarcodeReader.Read(LuminanceImage.FromGray8(checker, 256, 256, 256)).Should().BeEmpty();
    }
}
