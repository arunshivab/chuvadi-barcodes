namespace Chuvadi.Barcodes;

/// <summary>Layout of one pixel in a <see cref="PixelBuffer"/>.</summary>
public enum PixelFormat
{
    /// <summary>One byte: grey, 0 black to 255 white.</summary>
    Gray8,

    /// <summary>Three bytes: red, green, blue.</summary>
    Rgb24,

    /// <summary>Four bytes: red, green, blue, alpha (255 opaque).</summary>
    Rgba32,

    /// <summary>Four bytes: blue, green, red, alpha (255 opaque).</summary>
    Bgra32,
}
