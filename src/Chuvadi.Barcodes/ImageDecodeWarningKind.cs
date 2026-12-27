namespace Chuvadi.Barcodes;

/// <summary>What an <see cref="ImageDecodeWarning"/> reports.</summary>
public enum ImageDecodeWarningKind
{
    /// <summary>
    /// Bytes after the end of the image were not decoded: the image was decoded from the file up to
    /// its end marker, and <see cref="ImageDecodeWarning.Length"/> bytes after it were ignored.
    /// </summary>
    TrailingDataIgnored = 1,
}
