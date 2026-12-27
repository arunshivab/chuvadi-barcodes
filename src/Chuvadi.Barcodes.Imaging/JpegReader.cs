using System;
using System.Globalization;
using System.Threading;
using Chuvadi.Barcodes.Imaging.Jpeg;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Reads JPEG files: baseline, extended sequential and progressive, 8-bit, Huffman-coded.</summary>
/// <remarks>
/// One to four components are read (grey, YCbCr, RGB, CMYK, YCCK). 12-bit, arithmetic-coded,
/// lossless and hierarchical files give <see cref="ImageDecodingFailure.UnsupportedFeature"/>.
/// EXIF orientation is reported in <see cref="ImageInfo"/> and never applied to the pixels.
/// Malformed files, including data that ends early or bytes after EOI, give an
/// <see cref="ImageDecodingException"/>.
/// </remarks>
public static class JpegReader
{
    /// <summary>Decodes a JPEG file to 8-bit pixels.</summary>
    /// <remarks>
    /// This is a <b>conversion</b>: JPEG is lossy and every decoder's arithmetic differs slightly.
    /// Chroma is upsampled by replication; YCbCr becomes RGB by the JFIF equations; CMYK and
    /// YCCK become RGB by an approximation without colour management. One- and two-component
    /// files give <see cref="PixelFormat.Gray8"/> from the first component; others
    /// <see cref="PixelFormat.Rgb24"/>.
    /// </remarks>
    /// <param name="file">The whole file.</param>
    /// <param name="limits">Size and memory limits; <see cref="ReadLimits.Default"/> when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The pixels.</returns>
    /// <exception cref="ImageDecodingException">The file is not a valid supported JPEG.</exception>
    /// <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>
    public static PixelBuffer Read(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
    {
        Require(file);
        (JpegDecoder jpeg, JpegResult result) = JpegDecoder.Decode(file, luminanceOnly: false, limits ?? ReadLimits.Default, cancellationToken);
        PixelBuffer pixels = result.ToPixelBuffer();
        return TrailingDataWarning(file, jpeg) is ImageDecodeWarning warning ? pixels.WithWarnings([warning]) : pixels;
    }

    /// <summary>Decodes a JPEG file to 8-bit luminance.</summary>
    /// <remarks>
    /// This is a <b>lossy conversion</b>. For grey and YCbCr files only the first (Y) component is
    /// decoded and used as is; RGB files use (299 R + 587 G + 114 B) / 1000; CMYK and YCCK files
    /// use the approximation 255 − min(255, 0.299 C + 0.587 M + 0.114 Y + K).
    /// </remarks>
    /// <param name="file">The whole file.</param>
    /// <param name="limits">Size and memory limits; <see cref="ReadLimits.Default"/> when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The luminance image.</returns>
    /// <exception cref="ImageDecodingException">The file is not a valid supported JPEG.</exception>
    /// <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>
    public static LuminanceImage ReadLuminance(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
    {
        Require(file);
        (JpegDecoder jpeg, JpegResult result) = JpegDecoder.Decode(file, luminanceOnly: true, limits ?? ReadLimits.Default, cancellationToken);
        LuminanceImage image = result.ToLuminance();
        return TrailingDataWarning(file, jpeg) is ImageDecodeWarning warning ? image.WithWarnings([warning]) : image;
    }

    /// <summary>Reads a JPEG file's header: size and EXIF orientation. At most the first 1 MB is scanned.</summary>
    /// <remarks>A height of 0 means the file defines its height later, in a DNL marker.</remarks>
    /// <param name="file">The file, or at least its first segments.</param>
    /// <returns>The image information.</returns>
    /// <exception cref="ImageDecodingException">No valid frame header was found.</exception>
    public static ImageInfo ReadInfo(ReadOnlySpan<byte> file)
    {
        Require(file);
        JpegDecoder jpeg = JpegDecoder.ReadHeader(file, ReadLimits.ForTrustedInput());
        return new ImageInfo(ImageFileFormat.Jpeg, jpeg.Width, jpeg.Height, jpeg.ExifOrientation, jpeg.ExifStatus);
    }

    /// <summary>
    /// Rule 5 T5-16: the warning for bytes after EOI, or null when there are none. The bytes are
    /// recognised by signature only (an embedded JPEG's FF D8 FF at the start; a vendor block's "SEFT" at
    /// the end), never decoded.
    /// </summary>
    private static ImageDecodeWarning? TrailingDataWarning(ReadOnlySpan<byte> file, JpegDecoder jpeg)
    {
        if (jpeg.TrailingDataStart < 0)
        {
            return null;
        }

        ReadOnlySpan<byte> trailer = file[jpeg.TrailingDataStart..];
        ImageTrailerContent content = ImageTrailerContent.Unknown;
        if (trailer.Length >= 3 && trailer[0] == 0xFF && trailer[1] == 0xD8 && trailer[2] == 0xFF)
        {
            content |= ImageTrailerContent.EmbeddedJpeg;
        }

        if (trailer.EndsWith("SEFT"u8))
        {
            content |= ImageTrailerContent.VendorTrailer;
        }

        string kind = content switch
        {
            ImageTrailerContent.Unknown => "not recognised",
            ImageTrailerContent.EmbeddedJpeg => "an embedded JPEG",
            ImageTrailerContent.VendorTrailer => "a vendor trailer block ending in SEFT",
            _ => "an embedded JPEG and a vendor trailer block ending in SEFT",
        };
        string message = string.Create(
            CultureInfo.InvariantCulture,
            $"{trailer.Length} bytes after the JPEG's end-of-image marker, from offset {jpeg.TrailingDataStart}, were not decoded ({kind}).");
        return new ImageDecodeWarning(ImageDecodeWarningKind.TrailingDataIgnored, jpeg.TrailingDataStart, trailer.Length, content, message);
    }

    private static void Require(ReadOnlySpan<byte> file)
    {
        if (!JpegDecoder.HasSignature(file))
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadSignature, 0, "Not a JPEG (no SOI marker).");
        }
    }
}
