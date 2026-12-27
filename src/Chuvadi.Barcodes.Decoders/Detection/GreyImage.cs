using System;

namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>A read-only view of 8-bit luminance with stride, plus the scale back to the caller's pixels.</summary>
internal sealed class GreyImage
{
    private readonly ReadOnlyMemory<byte> _pixels;

    public GreyImage(ReadOnlyMemory<byte> pixels, int width, int height, int stride, int scale)
    {
        _pixels = pixels;
        Width = width;
        Height = height;
        Stride = stride;
        Scale = scale;
    }

    public int Width { get; }

    public int Height { get; }

    public int Stride { get; }

    /// <summary>Gets how many input pixels one pixel here covers per axis (1 = full resolution).</summary>
    public int Scale { get; }

    public ReadOnlySpan<byte> Row(int y) => _pixels.Span.Slice(y * Stride, Width);

    public byte this[int x, int y] => _pixels.Span[(y * Stride) + x];

    public static GreyImage From(LuminanceImage image) => new(image.Pixels, image.Width, image.Height, image.Stride, 1);

    /// <summary>The <paramref name="width"/> × <paramref name="height"/> region at (<paramref name="x"/>, <paramref name="y"/>), at full resolution, as a view of the same pixels (no copy; Thorough's tiles, T5-12).</summary>
    public GreyImage Tile(int x, int y, int width, int height) =>
        new(_pixels[((y * Stride) + x)..], width, height, Stride, 1);

    /// <summary>A box-filtered copy reduced by an integer factor so it has at most <paramref name="maxPixels"/> pixels (Rule 5 B-48 / §4b: detection on ≤ 4 MP).</summary>
    public GreyImage Reduced(long maxPixels, ReadLimits limits)
    {
        int factor = 1;
        while ((long)(Width / factor) * (Height / factor) > maxPixels)
        {
            factor++;
        }

        if (factor == 1)
        {
            return this;
        }

        int w = Width / factor;
        int h = Height / factor;
        limits.RequireWorkingBytes((long)w * h);
        byte[] reduced = new byte[w * h];
        ReadOnlySpan<byte> source = _pixels.Span;
        int area = factor * factor;
        int[] sums = new int[w];
        for (int y = 0; y < h; y++)
        {
            Array.Clear(sums);
            for (int dy = 0; dy < factor; dy++)
            {
                ReadOnlySpan<byte> row = source.Slice(((y * factor) + dy) * Stride, w * factor);
                int i = 0;
                for (int x = 0; x < w; x++)
                {
                    int s = 0;
                    for (int k = 0; k < factor; k++)
                    {
                        s += row[i++];
                    }

                    sums[x] += s;
                }
            }

            Span<byte> output = reduced.AsSpan(y * w, w);
            for (int x = 0; x < w; x++)
            {
                output[x] = (byte)((sums[x] + (area / 2)) / area);
            }
        }

        return new GreyImage(reduced, w, h, w, factor);
    }
}
