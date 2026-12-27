using System;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Where decoders write pixels: either 8-bit pixels in a chosen format, or luminance.</summary>
internal sealed class PixelSink
{
    private readonly byte[] _buffer;

    private PixelSink(int width, int height, PixelFormat? format)
    {
        Width = width;
        Height = height;
        Format = format;
        int bytesPerPixel = format is PixelFormat f ? PixelBuffer.BytesPerPixel(f) : 1;
        _buffer = new byte[checked(width * height * bytesPerPixel)];
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>The pixel format, or null for luminance.</summary>
    public PixelFormat? Format { get; }

    public long OutputBytes => _buffer.Length;

    public static long PlannedBytes(long width, long height, PixelFormat? format) =>
        width * height * (format is PixelFormat f ? PixelBuffer.BytesPerPixel(f) : 1);

    public static PixelSink ForPixels(int width, int height, PixelFormat format) => new(width, height, format);

    public static PixelSink ForLuminance(int width, int height) => new(width, height, null);

    public void Set(int x, int y, byte r, byte g, byte b, byte a)
    {
        int i = (y * Width) + x;
        switch (Format)
        {
            case null:
                _buffer[i] = a == 255 ? LuminanceImage.Luma(r, g, b) : LuminanceImage.OverWhite(LuminanceImage.Luma(r, g, b), a);
                break;
            case PixelFormat.Gray8:
                _buffer[i] = r;
                break;
            case PixelFormat.Rgb24:
                _buffer[3 * i] = r;
                _buffer[(3 * i) + 1] = g;
                _buffer[(3 * i) + 2] = b;
                break;
            default:
                _buffer[4 * i] = r;
                _buffer[(4 * i) + 1] = g;
                _buffer[(4 * i) + 2] = b;
                _buffer[(4 * i) + 3] = a;
                break;
        }
    }

    /// <summary>Writes <paramref name="count"/> RGBA pixels to row <paramref name="y"/>, starting at <paramref name="x0"/> and stepping <paramref name="step"/> columns.</summary>
    public void SetRow(int y, int x0, int step, ReadOnlySpan<byte> rgba, int count)
    {
        int rowStart = y * Width;
        switch (Format)
        {
            case null:
                for (int k = 0, x = x0; k < count; k++, x += step)
                {
                    byte a = rgba[(4 * k) + 3];
                    byte luma = LuminanceImage.Luma(rgba[4 * k], rgba[(4 * k) + 1], rgba[(4 * k) + 2]);
                    _buffer[rowStart + x] = a == 255 ? luma : LuminanceImage.OverWhite(luma, a);
                }

                return;
            case PixelFormat.Gray8:
                for (int k = 0, x = x0; k < count; k++, x += step)
                {
                    _buffer[rowStart + x] = rgba[4 * k];
                }

                return;
            case PixelFormat.Rgb24:
                for (int k = 0, x = x0; k < count; k++, x += step)
                {
                    int i = 3 * (rowStart + x);
                    _buffer[i] = rgba[4 * k];
                    _buffer[i + 1] = rgba[(4 * k) + 1];
                    _buffer[i + 2] = rgba[(4 * k) + 2];
                }

                return;
            default:
                if (step == 1)
                {
                    rgba[..(4 * count)].CopyTo(_buffer.AsSpan(4 * (rowStart + x0)));
                    return;
                }

                for (int k = 0, x = x0; k < count; k++, x += step)
                {
                    rgba.Slice(4 * k, 4).CopyTo(_buffer.AsSpan(4 * (rowStart + x)));
                }

                return;
        }
    }

    /// <summary>Writes palette indexes through a luminance table; an index ≥ <paramref name="entries"/> is an error (B-59).</summary>
    public void SetGrayRow(int y, int x0, int step, ReadOnlySpan<int> indexes, byte[] table, int entries)
    {
        int rowStart = y * Width;
        for (int k = 0, x = x0; k < indexes.Length; k++, x += step)
        {
            int index = indexes[k];
            if (index >= entries)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, -1, $"Palette index {index} is outside PLTE.");
            }

            _buffer[rowStart + x] = table[index];
        }
    }

    /// <summary>Writes a grey value directly (luminance or Gray8 sinks).</summary>
    public void SetGray(int x, int y, byte v) => _buffer[(y * Width) + x] = v;

    public PixelBuffer ToPixelBuffer() => PixelBuffer.FromOwned(_buffer, Width, Height, Format ?? throw new InvalidOperationException("Luminance sink."));

    public LuminanceImage ToLuminance() => LuminanceImage.FromOwnedBuffer(_buffer, Width, Height);

    public Span<byte> Raw => _buffer;
}
