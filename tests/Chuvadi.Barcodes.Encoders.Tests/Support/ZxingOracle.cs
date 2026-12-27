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
