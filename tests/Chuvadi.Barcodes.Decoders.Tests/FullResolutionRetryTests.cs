using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// An image over 4 MP is searched on a reduced copy, so a small code's finders are measured at half
/// resolution. When the first attempt fails, a second one uses the finders re-measured in the full
/// image (0.2.0 T2-3).
/// </summary>
public sealed class FullResolutionRetryTests
{
    public static TheoryData<string, double> Cases => new()
    {
        { "micro M4", 3.5 },
        { "micro M2", 5.0 },
        { "qr v2", 2.5 },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReadsSmallBlurredCodesInA6MegapixelImage(string name, double module)
    {
        (MatrixSymbol symbol, string text) = name switch
        {
            "micro M4" => ((MatrixSymbol)MicroQrEncoder.Encode("REFINE 01", new MicroQrEncodeOptions { Version = 4 }), "REFINE 01"),
            "micro M2" => (MicroQrEncoder.Encode("12345678", new MicroQrEncodeOptions { Version = 2 }), "12345678"),
            _ => (QrEncoder.Encode("REFINE QR 01", new QrEncodeOptions { Version = 2 }), "REFINE QR 01"),
        };
        LuminanceImage flat = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });

        for (int seed = 1; seed <= 4; seed++)
        {
            // 3,000 × 2,000 pixels: detection runs on a copy reduced 2 times.
            LuminanceImage image = new Scene(3000, 2000)
                .Place(flat, Scene.Square(700 + (seed * 300), 600 + (seed * 200), module * flat.Width, 0))
                .Blur(module * 0.45)
                .Noise(5, seed)
                .ToImage();

            BarcodeReader.Read(image).Should().ContainSingle($"seed {seed}").Which.Text.Should().Be(text);
        }
    }
}
