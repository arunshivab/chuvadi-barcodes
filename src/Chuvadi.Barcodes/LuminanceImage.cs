using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes;

/// <summary>An immutable 8-bit greyscale image (0 = black, 255 = white), the input the reader works on.</summary>
public sealed class LuminanceImage
{
    private readonly ReadOnlyMemory<byte> _pixels;

    private LuminanceImage(ReadOnlyMemory<byte> pixels, int width, int height, int stride, IReadOnlyList<ImageDecodeWarning>? warnings = null)
    {
        _pixels = pixels;
        Width = width;
        Height = height;
        Stride = stride;
        Warnings = warnings ?? [];
    }

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the number of bytes from the start of one row to the start of the next.</summary>
    public int Stride { get; }

    /// <summary>Gets the pixel bytes, row by row, <see cref="Stride"/> bytes apart.</summary>
    public ReadOnlyMemory<byte> Pixels => _pixels;

    /// <summary>
    /// Gets what the decoder that made this image did not decode, such as data after a JPEG's end
    /// (Rule 5 T5-16); empty when there was nothing, and for images made from the caller's pixels.
    /// </summary>
    public IReadOnlyList<ImageDecodeWarning> Warnings { get; }

    /// <summary>Wraps 8-bit grey pixels without copying them.</summary>
    /// <param name="gray">The pixels; the caller must not change them while the image is in use.</param>
    /// <param name="width">Width in pixels, at least 1.</param>
    /// <param name="height">Height in pixels, at least 1.</param>
    /// <param name="stride">Bytes from one row start to the next, at least <paramref name="width"/>.</param>
    /// <returns>The image.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A size is out of range.</exception>
    /// <exception cref="ArgumentException">The buffer is too short for the sizes given.</exception>
    public static LuminanceImage FromGray8(ReadOnlyMemory<byte> gray, int width, int height, int stride)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, width);
        long needed = checked(((long)(height - 1) * stride) + width);
        if (needed > gray.Length)
        {
            throw new ArgumentException($"The buffer holds {gray.Length} bytes, but {needed} are needed.", nameof(gray));
        }

        return new LuminanceImage(gray, width, height, stride);
    }

    /// <summary>Converts pixels to luminance (a lossy conversion): Y = 0.299 R + 0.587 G + 0.114 B, rounded (ITU-T T.871, clause 7); alpha is composited over white.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="limits">Limits, or <see langword="null"/> for <see cref="ReadLimits.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A new image owning its pixels (a Gray8 input without padding is still copied, so later changes to the input don't affect it).</returns>
    /// <exception cref="BarcodeLimitExceededException">The image passes a limit.</exception>
    public static LuminanceImage FromPixels(PixelBuffer pixels, ReadLimits? limits = null, System.Threading.CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        limits ??= ReadLimits.Default;
        limits.RequireSize(pixels.Width, pixels.Height);
        limits.RequireWorkingBytes((long)pixels.Width * pixels.Height);
        int w = pixels.Width;
        int h = pixels.Height;
        byte[] gray = new byte[w * h];
        ReadOnlySpan<byte> source = pixels.Pixels.Span;
        for (int y = 0; y < h; y++)
        {
            if ((y & 63) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            ReadOnlySpan<byte> row = source.Slice(y * pixels.Stride);
            Span<byte> output = gray.AsSpan(y * w, w);
            switch (pixels.Format)
            {
                case PixelFormat.Gray8:
                    row[..w].CopyTo(output);
                    break;
                case PixelFormat.Rgb24:
                    for (int x = 0; x < w; x++)
                    {
                        output[x] = Luma(row[3 * x], row[(3 * x) + 1], row[(3 * x) + 2]);
                    }

                    break;
                case PixelFormat.Rgba32:
                    for (int x = 0; x < w; x++)
                    {
                        output[x] = OverWhite(Luma(row[4 * x], row[(4 * x) + 1], row[(4 * x) + 2]), row[(4 * x) + 3]);
                    }

                    break;
                default:
                    for (int x = 0; x < w; x++)
                    {
                        output[x] = OverWhite(Luma(row[(4 * x) + 2], row[(4 * x) + 1], row[4 * x]), row[(4 * x) + 3]);
                    }

                    break;
            }
        }

        return new LuminanceImage(gray, w, h, w, pixels.Warnings);
    }

    /// <summary>Y = round(0.299 R + 0.587 G + 0.114 B), in exact integer arithmetic.</summary>
    internal static byte Luma(int r, int g, int b) => (byte)(((299 * r) + (587 * g) + (114 * b) + 500) / 1000);

    /// <summary>Composites a grey value with alpha over white: round((v·a + 255·(255 − a)) / 255).</summary>
    internal static byte OverWhite(int value, int alpha) => (byte)(((value * alpha) + (255 * (255 - alpha)) + 127) / 255);

    /// <summary>Wraps a buffer this library has just filled; no validation beyond debug checks.</summary>
    internal static LuminanceImage FromOwnedBuffer(byte[] gray, int width, int height) =>
        new(gray, width, height, width);

    /// <summary>Wraps a buffer this library has just filled, with row padding.</summary>
    internal static LuminanceImage FromOwnedBuffer(byte[] gray, int width, int height, int stride) =>
        new(gray, width, height, stride);

    /// <summary>The same image (sharing its pixels) with the decoder's warnings attached.</summary>
    internal LuminanceImage WithWarnings(IReadOnlyList<ImageDecodeWarning> warnings) =>
        new(_pixels, Width, Height, Stride, warnings);
}
