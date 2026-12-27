using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Chuvadi.Barcodes.Imaging.Tests.Support;

internal static class Fixtures
{
    public static string PngSuite => Path.Combine(AppContext.BaseDirectory, "Fixtures", "PngSuite");

    public static string Jpeg => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Jpeg");

    public static string Oracle(string name) => Path.Combine(AppContext.BaseDirectory, "Oracles", name);

    public static IEnumerable<string[]> Tsv(string path) =>
        File.ReadAllLines(path).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t'));

    public static string Sha256(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>Copies a pixel buffer's rows without stride padding.</summary>
    public static byte[] Tight(PixelBuffer pixels)
    {
        int row = pixels.Width * PixelBuffer.BytesPerPixel(pixels.Format);
        byte[] tight = new byte[row * pixels.Height];
        for (int y = 0; y < pixels.Height; y++)
        {
            pixels.Pixels.Span.Slice(y * pixels.Stride, row).CopyTo(tight.AsSpan(y * row));
        }

        return tight;
    }

    public static byte[] Tight(LuminanceImage image)
    {
        byte[] tight = new byte[image.Width * image.Height];
        for (int y = 0; y < image.Height; y++)
        {
            image.Pixels.Span.Slice(y * image.Stride, image.Width).CopyTo(tight.AsSpan(y * image.Width));
        }

        return tight;
    }
}
