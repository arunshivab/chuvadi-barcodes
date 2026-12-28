using System.Collections.Generic;
using Chuvadi.Barcodes.Rendering;
using ZXing;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>ZXing.Net as a black-box decoder (test oracle only, D-016).</summary>
internal static class ZxingOracle
{
    // ZXing.Net looks Shift_JIS up through Encoding.GetEncoding; register the BCL code pages for the oracle (test process only).
    static ZxingOracle()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    }

    public static Result? Decode(MatrixSymbol symbol, string? characterSet = null)
    {
        return DecodeAt(symbol, characterSet, 4, pure: true)
            ?? DecodeAt(symbol, characterSet, 4, pure: false)
            ?? DecodeAt(symbol, characterSet, 6, pure: false);
    }

    /// <summary>
    /// Reads a Data Matrix grid. Every use of ZXing.Net in this project must go through this class:
    /// if ZXing.Net starts before the code pages above are registered, its Shift JIS support stays
    /// off for the whole test run and the QR Kanji tests fail.
    /// </summary>
    public static Result? DecodeDataMatrix(BitMatrix matrix)
    {
        const int Scale = 4;
        const int Margin = 4;
        int width = (matrix.Width + (2 * Margin)) * Scale;
        int height = (matrix.Height + (2 * Margin)) * Scale;
        byte[] pixels = new byte[width * height];
        System.Array.Fill(pixels, (byte)255);
        for (int y = 0; y < matrix.Height * Scale; y++)
        {
            for (int x = 0; x < matrix.Width * Scale; x++)
            {
                if (matrix[x / Scale, y / Scale])
                {
                    pixels[((y + (Margin * Scale)) * width) + x + (Margin * Scale)] = 0;
                }
            }
        }

        BarcodeReaderGeneric reader = new()
        {
            AutoRotate = false,
        };
        reader.Options.PureBarcode = true;
        reader.Options.PossibleFormats = new List<ZXing.BarcodeFormat> { ZXing.BarcodeFormat.DATA_MATRIX };
        return reader.Decode(new RGBLuminanceSource(pixels, width, height, RGBLuminanceSource.BitmapFormat.Gray8));
    }

    private static Result? DecodeAt(MatrixSymbol symbol, string? characterSet, int moduleSize, bool pure)
    {
        LuminanceImage image = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = moduleSize, Limits = RenderLimits.ForTrustedInput() });
        byte[] pixels = image.Pixels.ToArray();
        RGBLuminanceSource source = new(pixels, image.Width, image.Height, RGBLuminanceSource.BitmapFormat.Gray8);
        BarcodeReaderGeneric reader = new()
        {
            AutoRotate = false,
        };
        reader.Options.PureBarcode = pure;
        reader.Options.TryHarder = true;
        reader.Options.PossibleFormats = new List<ZXing.BarcodeFormat> { ZXing.BarcodeFormat.QR_CODE };
        if (characterSet is not null)
        {
            reader.Options.CharacterSet = characterSet;
        }

        return reader.Decode(source);
    }

    /// <summary>The payload bytes ZXing reports (byte segments joined), or null.</summary>
    public static byte[]? ByteSegments(Result result)
    {
        if (result.ResultMetadata is null || !result.ResultMetadata.TryGetValue(ResultMetadataType.BYTE_SEGMENTS, out object? value) || value is not IList<byte[]> segments)
        {
            return null;
        }

        List<byte> all = [];
        foreach (byte[] segment in segments)
        {
            all.AddRange(segment);
        }

        return [.. all];
    }
}
