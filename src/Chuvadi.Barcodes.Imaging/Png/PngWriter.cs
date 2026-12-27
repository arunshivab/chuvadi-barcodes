using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace Chuvadi.Barcodes.Imaging.Png;

/// <summary>Writes two-colour PNG images (1-bit indexed colour).</summary>
/// <remarks>
/// Layout from the W3C PNG Specification (Third Edition): signature; IHDR (bit depth 1,
/// colour type 3, compression 0, filter method 0, no interlace); PLTE; tRNS when a palette
/// entry is not opaque; pHYs when a resolution is given (pixels per metre, unit 1); IDAT
/// holding a zlib stream of rows, each a filter-type byte 0 then the packed bits, most
/// significant bit first; IEND. Compression: the BCL's <see cref="ZLibStream"/> at
/// <see cref="CompressionLevel.SmallestSize"/> (D-431 Q-20).
/// </remarks>
internal static class PngWriter
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Writes an image whose pixels are palette index 0 or 1.</summary>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="isIndexOne">Returns whether pixel (x, y) uses palette entry 1.</param>
    /// <param name="palette">RGBA of entry 0 then entry 1 (8 bytes).</param>
    /// <param name="pixelsPerMetre">Resolution for pHYs, or 0 for none.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public static byte[] WriteIndexed1Bit(int width, int height, Func<int, int, bool> isIndexOne, ReadOnlySpan<byte> palette, int pixelsPerMetre, CancellationToken cancellationToken)
    {
        using MemoryStream output = new();
        output.Write(Signature);

        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], height);
        header[8] = 1;
        header[9] = 3;
        header[10] = 0;
        header[11] = 0;
        header[12] = 0;
        WriteChunk(output, "IHDR"u8, header);

        Span<byte> plte = [palette[0], palette[1], palette[2], palette[4], palette[5], palette[6]];
        WriteChunk(output, "PLTE"u8, plte);
        if (palette[3] != 255 || palette[7] != 255)
        {
            Span<byte> trns = [palette[3], palette[7]];
            WriteChunk(output, "tRNS"u8, trns);
        }

        if (pixelsPerMetre > 0)
        {
            Span<byte> phys = stackalloc byte[9];
            BinaryPrimitives.WriteInt32BigEndian(phys, pixelsPerMetre);
            BinaryPrimitives.WriteInt32BigEndian(phys[4..], pixelsPerMetre);
            phys[8] = 1;
            WriteChunk(output, "pHYs"u8, phys);
        }

        int rowBytes = 1 + ((width + 7) / 8);
        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            byte[] row = new byte[rowBytes];
            for (int y = 0; y < height; y++)
            {
                if ((y & 63) == 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }

                Array.Clear(row);
                for (int x = 0; x < width; x++)
                {
                    if (isIndexOne(x, y))
                    {
                        row[1 + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }

                zlib.Write(row);
            }
        }

        WriteChunk(output, "IDAT"u8, compressed.GetBuffer().AsSpan(0, (int)compressed.Length));
        WriteChunk(output, "IEND"u8, []);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        output.Write(number);
        output.Write(type);
        output.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc32.Compute(type, data));
        output.Write(number);
    }
}
