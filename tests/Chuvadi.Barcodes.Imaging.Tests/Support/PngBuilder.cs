using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Chuvadi.Barcodes.Imaging.Png;

namespace Chuvadi.Barcodes.Imaging.Tests.Support;

/// <summary>Builds small PNG files chunk by chunk, so tests can break one rule at a time.</summary>
internal sealed class PngBuilder
{
    private readonly List<byte> _bytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static byte[] Header(int width, int height, int bitDepth, int colourType, int interlace = 0)
    {
        byte[] data = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(data, (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), (uint)height);
        data[8] = (byte)bitDepth;
        data[9] = (byte)colourType;
        data[12] = (byte)interlace;
        return data;
    }

    /// <summary>zlib-compresses filtered rows (each row already starts with its filter byte).</summary>
    public static byte[] Deflate(byte[] raw)
    {
        using MemoryStream output = new();
        using (ZLibStream z = new(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            z.Write(raw);
        }

        return output.ToArray();
    }

    public PngBuilder Chunk(string type, byte[] data, bool badCrc = false)
    {
        byte[] t = Encoding.ASCII.GetBytes(type);
        byte[] length = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        _bytes.AddRange(length);
        _bytes.AddRange(t);
        _bytes.AddRange(data);
        uint crc = Crc32.Compute(t, data) ^ (badCrc ? 1u : 0u);
        byte[] c = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(c, crc);
        _bytes.AddRange(c);
        return this;
    }

    public PngBuilder Raw(params byte[] bytes)
    {
        _bytes.AddRange(bytes);
        return this;
    }

    public PngBuilder End() => Chunk("IEND", []);

    public byte[] Build() => [.. _bytes];

    /// <summary>A valid 2 × 2 8-bit greyscale image: rows 10 20 / 30 40.</summary>
    public static PngBuilder Grey2x2() =>
        new PngBuilder().Chunk("IHDR", Header(2, 2, 8, 0)).Chunk("IDAT", Deflate([0, 10, 20, 0, 30, 40]));
}
