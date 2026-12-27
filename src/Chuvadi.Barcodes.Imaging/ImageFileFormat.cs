namespace Chuvadi.Barcodes.Imaging;

/// <summary>Image file formats the readers understand.</summary>
public enum ImageFileFormat
{
    /// <summary>PNG (W3C PNG Specification, third edition).</summary>
    Png = 1,

    /// <summary>JPEG (ITU-T T.81), including JFIF and Exif files.</summary>
    Jpeg = 2,
}
