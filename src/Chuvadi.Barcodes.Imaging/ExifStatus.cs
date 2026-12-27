namespace Chuvadi.Barcodes.Imaging;

/// <summary>What the reader found in an image's EXIF block.</summary>
public enum ExifStatus
{
    /// <summary>The file has no EXIF block.</summary>
    None,

    /// <summary>The EXIF block was read; <see cref="ImageInfo.ExifOrientation"/> is its Orientation value (1 when absent).</summary>
    Ok,

    /// <summary>The EXIF block is malformed; orientation is reported as 1. The image itself is still read.</summary>
    Malformed,
}
