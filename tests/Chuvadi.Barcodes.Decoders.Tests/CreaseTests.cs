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
/// T5-20: creased paper moves the modules near a crease off any single map. Up to v6, the last
/// sampled grid is the best map with local shifts measured from the image
/// (<c>ShiftedModuleMap</c>), so creased codes read; never more than four grids per version.
/// </summary>
public sealed class CreaseTests(ITestOutputHelper output)
{
    private static LuminanceImage Scene(int k)
    {
        string text = "Crease " + k;
        int version = 2 + (k % 5);
        LuminanceImage symbol = RasterRenderer.Render(
            QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = QrErrorCorrectionLevel.M }),
            new RasterRenderOptions { ModuleSize = 1 });
        double moduleSize = 5 + (k % 3);
        double size = symbol.Width * moduleSize;
        int canvas = (int)(size * 1.6) + 20;
        double c = canvas / 2.0;
        return new Scene(canvas, canvas)
            .Place(symbol, Support.Scene.Square(c, c, size, k * 23 % 360))
            .Crease(c + ((k % 7) - 3) * moduleSize, c, 20 + (k * 37 % 140), moduleSize * (0.65 + (k % 4 * 0.05)), moduleSize * 2)
            .Crease(c, c + ((k % 5) - 2) * moduleSize * 2, 100 + (k * 53 % 140), moduleSize * 0.6, moduleSize * 2.5)
            .Blur(moduleSize * 0.2)
            .Noise(3, k)
            .ToImage();
    }

    [Fact]
    public void ReadsCreasedCodes()
    {
        int read = 0;
        List<int> misses = [];
        for (int k = 0; k < 60; k++)
        {
            IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(Scene(k));
            if (results.Any(r => r.Text == "Crease " + k))
            {
                read++;
            }
            else
            {
                misses.Add(k);
            }

            results.Where(r => r.Text != "Crease " + k).Should().BeEmpty("no wrong reads");
        }

        output.WriteLine($"read {read} of 60; missed {string.Join(", ", misses)}");
        read.Should().BeGreaterThanOrEqualTo(FloorRead);
    }

    /// <summary>Measured at T5h: 26 of 60 without the shifted grid, 31 with it (5 more, none lost).</summary>
    private const int FloorRead = 31;
}
