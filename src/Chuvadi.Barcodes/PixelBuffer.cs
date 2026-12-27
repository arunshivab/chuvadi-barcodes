using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes;

/// <summary>An image as 8-bit pixels with a row stride. Wraps the memory it is given without copying it.</summary>
/// <remarks>The caller must not change the memory while a read that uses the buffer is running.</remarks>
public sealed class PixelBuffer
{
    private PixelBuffer(ReadOnlyMemory<byte> pixels, int width, int height, int stride, PixelFormat format, IReadOnlyList<ImageDecodeWarning>? warnings = null)
    {
        Pixels = pixels;
        Width = width;
        Height = height;
        Stride = stride;
        Format = format;
        Warnings = warnings ?? [];
    }

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the number of bytes from the start of one row to the start of the next.</summary>
    public int Stride { get; }

    /// <summary>Gets the pixel layout.</summary>
    public PixelFormat Format { get; }

    /// <summary>Gets the pixel bytes.</summary>
    public ReadOnlyMemory<byte> Pixels { get; }

    /// <summary>
    /// Gets what the decoder that made this buffer did not decode, such as data after a JPEG's end
    /// (Rule 5 T5-16); empty when there was nothing, and for buffers made from the caller's memory.
    /// <see cref="LuminanceImage.FromPixels"/> carries these over.
    /// </summary>
    public IReadOnlyList<ImageDecodeWarning> Warnings { get; }

    /// <summary>Gets the bytes per pixel of a format.</summary>
    /// <param name="format">The format.</param>
    /// <returns>1, 3 or 4.</returns>
    public static int BytesPerPixel(PixelFormat format) => format switch
    {
        PixelFormat.Gray8 => 1,
        PixelFormat.Rgb24 => 3,
        PixelFormat.Rgba32 => 4,
        PixelFormat.Bgra32 => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown pixel format."),
    };

    /// <summary>Wraps pixel memory, checking (with 64-bit arithmetic) that the sizes fit the buffer.</summary>
    /// <param name="pixels">The pixel bytes.</param>
    /// <param name="width">Width in pixels, at least 1.</param>
    /// <param name="height">Height in pixels, at least 1.</param>
    /// <param name="stride">Bytes from one row start to the next, at least width × bytes per pixel.</param>
    /// <param name="format">The pixel layout.</param>
    /// <returns>The buffer.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A size or the format is out of range.</exception>
    /// <exception cref="ArgumentException">The memory is too short for the sizes.</exception>
    public static PixelBuffer Create(ReadOnlyMemory<byte> pixels, int width, int height, int stride, PixelFormat format)
    {
        int bytesPerPixel = BytesPerPixel(format);
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        long rowBytes = (long)width * bytesPerPixel;
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, rowBytes);
        long needed = ((long)(height - 1) * stride) + rowBytes;
        if (needed > pixels.Length)
        {
            throw new ArgumentException($"The buffer holds {pixels.Length} bytes, but {needed} are needed.", nameof(pixels));
        }

        return new PixelBuffer(pixels, width, height, stride, format);
    }

    /// <summary>Wraps a buffer this library has just filled (rows packed, no stride padding).</summary>
    internal static PixelBuffer FromOwned(byte[] pixels, int width, int height, PixelFormat format) =>
        new(pixels, width, height, width * BytesPerPixel(format), format);

    /// <summary>Wraps a buffer this library has just filled, with row padding.</summary>
    internal static PixelBuffer FromOwned(byte[] pixels, int width, int height, int stride, PixelFormat format) =>
        new(pixels, width, height, stride, format);

    /// <summary>The same buffer (sharing its pixels) with the decoder's warnings attached.</summary>
    internal PixelBuffer WithWarnings(IReadOnlyList<ImageDecodeWarning> warnings) =>
        new(Pixels, Width, Height, Stride, Format, warnings);
}
