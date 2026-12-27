using System;
using System.Threading;
using Chuvadi.Barcodes.Imaging.Jpeg;
using Chuvadi.Barcodes.Imaging.Png;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Reads PNG or JPEG files, chosen by their signature.</summary>
/// <remarks>Anything that is neither gives <see cref="ImageDecodingFailure.UnsupportedFormat"/>. See <see cref="PngReader"/> and <see cref="JpegReader"/> for what each reads and converts.</remarks>
public static class ImageReader
{
    /// <summary>Detects the file format from its signature.</summary>
    /// <param name="file">The file, or at least its first 8 bytes.</param>
    /// <returns>The format, or null if neither PNG nor JPEG.</returns>
    internal static ImageFileFormat? DetectFormat(ReadOnlySpan<byte> file)
    {
        if (PngDecoder.HasSignature(file))
        {
            return ImageFileFormat.Png;
        }

        return JpegDecoder.HasSignature(file) ? ImageFileFormat.Jpeg : null;
    }

    /// <summary>Decodes a PNG or JPEG file to 8-bit pixels (a conversion; see <see cref="PngReader.Read"/> and <see cref="JpegReader.Read"/>).</summary>
    /// <param name="file">The whole file.</param>
    /// <param name="limits">Size and memory limits; <see cref="ReadLimits.Default"/> when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The pixels.</returns>
    /// <exception cref="ImageDecodingException">The file is not a valid PNG or supported JPEG.</exception>
    /// <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>
    public static PixelBuffer Read(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default) =>
        Format(file) == ImageFileFormat.Png ? PngReader.Read(file, limits, cancellationToken) : JpegReader.Read(file, limits, cancellationToken);

    /// <summary>Decodes a PNG or JPEG file to 8-bit luminance (a lossy conversion; see <see cref="PngReader.ReadLuminance"/> and <see cref="JpegReader.ReadLuminance"/>).</summary>
    /// <param name="file">The whole file.</param>
    /// <param name="limits">Size and memory limits; <see cref="ReadLimits.Default"/> when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The luminance image.</returns>
    /// <exception cref="ImageDecodingException">The file is not a valid PNG or supported JPEG.</exception>
    /// <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>
    public static LuminanceImage ReadLuminance(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default) =>
        Format(file) == ImageFileFormat.Png ? PngReader.ReadLuminance(file, limits, cancellationToken) : JpegReader.ReadLuminance(file, limits, cancellationToken);

    /// <summary>Reads a PNG or JPEG file's header.</summary>
    /// <param name="file">The file, or at least its header.</param>
    /// <returns>The image information.</returns>
    /// <exception cref="ImageDecodingException">The header is not valid.</exception>
    public static ImageInfo ReadInfo(ReadOnlySpan<byte> file) =>
        Format(file) == ImageFileFormat.Png ? PngReader.ReadInfo(file) : JpegReader.ReadInfo(file);

    private static ImageFileFormat Format(ReadOnlySpan<byte> file) =>
        DetectFormat(file) ?? throw ImageDecodingException.At(ImageDecodingFailure.UnsupportedFormat, 0, "Neither a PNG nor a JPEG signature.");
}
