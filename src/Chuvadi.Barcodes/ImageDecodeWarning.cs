namespace Chuvadi.Barcodes;

/// <summary>
/// Something an image decoder did not decode, reported instead of being dropped silently
/// (Rule 5 T5-16). The decoded pixels are unaffected.
/// </summary>
/// <param name="Kind">What is reported.</param>
/// <param name="Offset">The offset in the file of the first byte concerned.</param>
/// <param name="Length">The number of bytes concerned.</param>
/// <param name="Trailer">For <see cref="ImageDecodeWarningKind.TrailingDataIgnored"/>, what the bytes were recognised as.</param>
/// <param name="Message">A sentence describing the warning, for logs.</param>
public sealed record ImageDecodeWarning(ImageDecodeWarningKind Kind, long Offset, long Length, ImageTrailerContent Trailer, string Message);
