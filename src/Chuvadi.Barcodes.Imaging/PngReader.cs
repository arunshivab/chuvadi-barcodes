using System;
using System.Threading;
using Chuvadi.Barcodes.Imaging.Png;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Reads PNG files.</summary>
/// <remarks>
/// Every colour type, bit depth and interlace method of the PNG specification is read; every
/// chunk's CRC is checked; malformed files give an <see cref="ImageDecodingException"/>.
/// Gamma, colour-space and significant-bits chunks are ignored. For animated PNG, the default
/// image is returned.
/// </remarks>
public static class PngReader
{
    /// <summary>Decodes a PNG file to 8-bit pixels.</summary>
    /// <remarks>
    /// This is a <b>conversion</b>, not the file's own values: 16-bit samples become 8-bit by
    /// round(v × 255 / 65535) (lossy), low bit depths are scaled to 0–255 and palettes are
    /// expanded. The format is <see cref="PixelFormat.Gray8"/> for greyscale without
    /// transparency, <see cref="PixelFormat.Rgb24"/> for colour or palette without
    /// transparency, and <see cref="PixelFormat.Rgba32"/> otherwise (alpha kept as stored).
    /// </remarks>
    /// <param name="file">The whole file.</param>
    /// <param name="limits">Size and memory limits; <see cref="ReadLimits.Default"/> when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The pixels.</returns>
    /// <exception cref="ImageDecodingException">The file is not a valid PNG.</exception>
    /// <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>
    public static PixelBuffer Read(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
    {
        ReadLimits l = limits ?? ReadLimits.Default;
        PngDecoder png = PngDecoder.Parse(file, l, headerOnly: false);
        PixelFormat format = png.NaturalFormat;
        l.RequireWorkingBytes(PixelSink.PlannedBytes(png.Width, png.Height, format));
        PixelSink sink = PixelSink.ForPixels(png.Width, png.Height, format);
        png.Decode(file, sink, l, cancellationToken);
        return sink.ToPixelBuffer();
    }

    /// <summary>Decodes a PNG file to 8-bit luminance.</summary>
    /// <remarks>
    /// This is a <b>lossy conversion</b>: colour becomes grey by (299 R + 587 G + 114 B) / 1000
    /// (rounded), alpha is composited over white, and 16-bit samples are first reduced to 8-bit.
    /// </remarks>
    /// <param name="file">The whole file.</param>
    /// <param name="limits">Size and memory limits; <see cref="ReadLimits.Default"/> when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The luminance image.</returns>
    /// <exception cref="ImageDecodingException">The file is not a valid PNG.</exception>
    /// <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>
    public static LuminanceImage ReadLuminance(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
    {
        ReadLimits l = limits ?? ReadLimits.Default;
        PngDecoder png = PngDecoder.Parse(file, l, headerOnly: false);
        l.RequireWorkingBytes(PixelSink.PlannedBytes(png.Width, png.Height, null));
        PixelSink sink = PixelSink.ForLuminance(png.Width, png.Height);
        png.Decode(file, sink, l, cancellationToken);
        return sink.ToLuminance();
    }

    /// <summary>Reads a PNG file's header: size and EXIF orientation. Chunks are checked up to the first IDAT.</summary>
    /// <param name="file">The file, or at least its chunks up to the first IDAT.</param>
    /// <returns>The image information.</returns>
    /// <exception cref="ImageDecodingException">The header is not valid PNG.</exception>
    public static ImageInfo ReadInfo(ReadOnlySpan<byte> file)
    {
        PngDecoder png = PngDecoder.Parse(file, ReadLimits.ForTrustedInput(), headerOnly: true);
        return new ImageInfo(ImageFileFormat.Png, png.Width, png.Height, png.ExifOrientation, png.ExifStatus);
    }
}
