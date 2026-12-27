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
/// T5-18 (D-933): when the 8-px local pass finds nothing, Normal looks again with 4-px blocks
/// before the global pass. Blurred, unevenly lit codes that the 8-px blocks lose are read; an
/// image where the first pass found something is not looked at again.
/// </summary>
public sealed class FineSecondLookTests(ITestOutputHelper output)
{
    private static LuminanceImage Scene(int k)
    {
        bool micro = k % 2 == 0;
        string text = "Fine " + k;
        LuminanceImage symbol = micro
            ? RasterRenderer.Render(MicroQrEncoder.Encode(text, new MicroQrEncodeOptions { Version = 3 + (k % 4 / 2), ErrorCorrection = MicroQrErrorCorrectionLevel.L }), new RasterRenderOptions { ModuleSize = 1 })
            : RasterRenderer.Render(QrEncoder.Encode(text, new QrEncodeOptions { Version = 2 + (k % 3), ErrorCorrection = QrErrorCorrectionLevel.M }), new RasterRenderOptions { ModuleSize = 1 });
        double moduleSize = 3.5 + (k % 5 * 0.25);
        double size = symbol.Width * moduleSize;
        int canvas = (int)(size * 1.8) + 20;
        return new Scene(canvas, canvas)
            .Place(symbol, Support.Scene.Square(canvas / 2.0, canvas / 2.0, size, k * 17 % 360))
            .Light(1, 0.35 + (k % 4 * 0.05))
            .Blur(moduleSize * (0.45 + (k % 3 * 0.05)))
            .Noise(4, k)
            .ToImage();
    }

    [Fact]
    public void ReadsBlurredDimCodesTheFirstPassLoses()
    {
        int read = 0;
        List<int> misses = [];
        for (int k = 0; k < 60; k++)
        {
            IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(Scene(k));
            if (results.Any(r => r.Text == "Fine " + k))
            {
                read++;
            }
            else
            {
                misses.Add(k);
            }

            results.Where(r => r.Text != "Fine " + k).Should().BeEmpty("no wrong reads");
        }

        output.WriteLine($"read {read} of 60; missed {string.Join(", ", misses)}");
        read.Should().BeGreaterThanOrEqualTo(FloorRead);
    }

    /// <summary>Measured at T5h: 29 of 60 without the second look, 33 with it.</summary>
    private const int FloorRead = 33;
}
