using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace Chuvadi.Barcodes.Imaging.Png;

/// <summary>Decodes PNG files (W3C PNG Specification, third edition).</summary>
/// <remarks>
/// Chunk layout, CRC, ordering rules, IHDR combinations, filters (None, Sub, Up, Average,
/// Paeth with the predictor of §9.4), Adam7 (§8.2), tRNS and the APNG default image (§4.9.1)
/// follow the specification. Decompression is the BCL's <see cref="ZLibStream"/>; the exact
/// decompressed size is computed from IHDR and enforced (Rule 5 L-7). Every CRC is checked;
/// any error is an <see cref="ImageDecodingException"/> (Rule 5 B-58, B-59, B-59a).
/// </remarks>
internal sealed class PngDecoder
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // Adam7 passes: starting row, starting column, row step, column step (§8.2).
    private static readonly int[] PassRow = [0, 0, 4, 0, 2, 0, 1];
    private static readonly int[] PassCol = [0, 4, 0, 2, 0, 1, 0];
    private static readonly int[] PassRowStep = [8, 8, 8, 4, 4, 2, 2];
    private static readonly int[] PassColStep = [8, 8, 4, 4, 2, 2, 1];

    private readonly List<(int Offset, int Length)> _idat = [];
    private byte[]? _palette;
    private byte[]? _transparency;

    private PngDecoder()
    {
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public int BitDepth { get; private set; }

    public int ColourType { get; private set; }

    public bool Interlaced { get; private set; }

    public int ExifOrientation { get; private set; } = 1;

    public ExifStatus ExifStatus { get; private set; }

    public static bool HasSignature(ReadOnlySpan<byte> file) => file.Length >= 8 && file[..8].SequenceEqual(Signature);

    /// <summary>Parses and checks every chunk; reads no pixel data.</summary>
    public static PngDecoder Parse(ReadOnlySpan<byte> file, ReadLimits limits, bool headerOnly)
    {
        if (!HasSignature(file))
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadSignature, 0, "Not a PNG signature.");
        }

        PngDecoder png = new();
        int at = 8;
        bool seenHeader = false;
        bool seenPalette = false;
        bool seenTransparency = false;
        bool seenEnd = false;
        bool idatDone = false;
        while (at < file.Length)
        {
            if (seenEnd)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.TrailingData, at, "Data after IEND.");
            }

            if (file.Length - at < 8)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "Chunk header cut short.");
            }

            uint rawLength = BinaryPrimitives.ReadUInt32BigEndian(file[at..]);
            if (rawLength > int.MaxValue)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Chunk length over 2^31 - 1.");
            }

            int length = (int)rawLength;
            ReadOnlySpan<byte> type = file.Slice(at + 4, 4);
            foreach (byte t in type)
            {
                if (!((t >= 'A' && t <= 'Z') || (t >= 'a' && t <= 'z')))
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at + 4, "Chunk type is not four ASCII letters.");
                }
            }

            if ((long)at + 12 + length > file.Length)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "Chunk data cut short.");
            }

            ReadOnlySpan<byte> data = file.Slice(at + 8, length);
            uint crc = BinaryPrimitives.ReadUInt32BigEndian(file[(at + 8 + length)..]);
            if (crc != Crc32.Compute(type, data))
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadChecksum, at, "Chunk CRC mismatch.");
            }

            bool critical = type[0] >= 'A' && type[0] <= 'Z';
            if (!seenHeader && !type.SequenceEqual("IHDR"u8))
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "IHDR must come first.");
            }

            if (png._idat.Count > 0 && !type.SequenceEqual("IDAT"u8))
            {
                idatDone = true;
            }

            if (type.SequenceEqual("IHDR"u8))
            {
                if (seenHeader)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Second IHDR.");
                }

                png.ReadHeader(data, at, limits);
                seenHeader = true;
            }
            else if (type.SequenceEqual("PLTE"u8))
            {
                if (seenPalette || png._idat.Count > 0 || seenTransparency)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "PLTE repeated or after tRNS/IDAT.");
                }

                if (png.ColourType == 0 || png.ColourType == 4)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "PLTE in a greyscale image.");
                }

                if (length == 0 || length % 3 != 0 || length / 3 > 256 || (png.ColourType == 3 && length / 3 > (1 << png.BitDepth)))
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "PLTE length invalid.");
                }

                seenPalette = true;
                if (png.ColourType == 3)
                {
                    png._palette = data.ToArray();
                }
            }
            else if (type.SequenceEqual("tRNS"u8))
            {
                if (seenTransparency || png._idat.Count > 0)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "tRNS repeated or after IDAT.");
                }

                png.ReadTransparency(data, at, seenPalette);
                seenTransparency = true;
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                if (idatDone)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "IDAT chunks are not consecutive.");
                }

                if (png.ColourType == 3 && !seenPalette)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Palette image without PLTE.");
                }

                png._idat.Add((at + 8, length));
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                if (length != 0)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "IEND carries data.");
                }

                seenEnd = true;
            }
            else if (critical)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Unknown critical chunk (S-PNG-1 §5.4).");
            }
            else
            {
                if (length > limits.MaxAncillaryChunkBytes)
                {
                    throw new BarcodeLimitExceededException(nameof(ReadLimits.MaxAncillaryChunkBytes), limits.MaxAncillaryChunkBytes, length);
                }

                if (type.SequenceEqual("eXIf"u8))
                {
                    (png.ExifOrientation, png.ExifStatus) = ExifReader.ReadOrientation(data);
                }
            }

            at += 12 + length;
            if (headerOnly && seenHeader && png._idat.Count > 0)
            {
                return png;
            }
        }

        if (!seenEnd)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "No IEND chunk.");
        }

        if (png._idat.Count == 0)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "No IDAT chunk.");
        }

        png.RequirePlausibleLength();

        return png;
    }

    /// <summary>Bits per pixel.</summary>
    private int PixelBits => BitDepth * ColourType switch
    {
        0 => 1,
        2 => 3,
        3 => 1,
        4 => 2,
        _ => 4,
    };

    /// <summary>
    /// Rejects, before any output is allocated, image data too short for the size IHDR declares
    /// (Rule 5 line T4-A1, owner review A1-1). Deflate can't expand more than 1032:1 (a
    /// 258-byte match coded in 2 bits), so fewer than expected ÷ 1032 compressed bytes, with
    /// 1 KB of slack for block headers, can never hold the image: <c>Truncated</c>, at no cost
    /// to any valid file.
    /// </summary>
    private void RequirePlausibleLength()
    {
        double expected = 0;
        if (!Interlaced)
        {
            expected = Height * (1.0 + RowBytes(Width));
        }
        else
        {
            for (int p = 0; p < 7; p++)
            {
                long cols = PassSize(Width, PassCol[p], PassColStep[p]);
                long rows = PassSize(Height, PassRow[p], PassRowStep[p]);
                if (cols > 0 && rows > 0)
                {
                    expected += rows * (1.0 + RowBytes(cols));
                }
            }
        }

        double compressed = 0;
        foreach ((_, int length) in _idat)
        {
            compressed += length;
        }

        if ((compressed * 1032) + 1024 < expected)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, _idat[0].Offset, $"{compressed} bytes of image data can't hold the {expected} bytes IHDR declares.");
        }
    }

    /// <summary>The exact decompressed size implied by IHDR.</summary>
    internal long ExpectedBytes()
    {
        long total = 0;
        if (!Interlaced)
        {
            return Height * (1 + RowBytes(Width));
        }

        for (int p = 0; p < 7; p++)
        {
            long cols = PassSize(Width, PassCol[p], PassColStep[p]);
            long rows = PassSize(Height, PassRow[p], PassRowStep[p]);
            if (cols > 0 && rows > 0)
            {
                total += rows * (1 + RowBytes(cols));
            }
        }

        return total;
    }

    /// <summary>The 8-bit pixel format that holds this image without losing alpha or colour.</summary>
    public PixelFormat NaturalFormat => ColourType switch
    {
        0 when _transparency is null => PixelFormat.Gray8,
        2 or 3 when _transparency is null => PixelFormat.Rgb24,
        _ => PixelFormat.Rgba32,
    };

    /// <summary>Decodes to the output a <see cref="PixelSink"/> wants.</summary>
    public void Decode(ReadOnlySpan<byte> file, PixelSink sink, ReadLimits limits, CancellationToken cancellationToken)
    {
        long expected = ExpectedBytes();
        long rowBuffers = 2 * (RowBytes(Width) + 1);
        limits.RequireWorkingBytes(sink.OutputBytes + rowBuffers + TotalIdatLength() + 65_536);
        byte[] compressed = new byte[TotalIdatLength()];
        int filled = 0;
        foreach ((int offset, int length) in _idat)
        {
            file.Slice(offset, length).CopyTo(compressed.AsSpan(filled));
            filled += length;
        }

        CheckZlibHeader(compressed);
        using MemoryStream input = new(compressed, writable: false);
        using ZLibStream inflate = new(input, CompressionMode.Decompress);
        try
        {
            if (!Interlaced)
            {
                DecodePass(inflate, Width, Height, 0, 0, 1, 1, sink, cancellationToken);
            }
            else
            {
                for (int p = 0; p < 7; p++)
                {
                    int cols = (int)PassSize(Width, PassCol[p], PassColStep[p]);
                    int rows = (int)PassSize(Height, PassRow[p], PassRowStep[p]);
                    if (cols == 0 || rows == 0)
                    {
                        continue;
                    }

                    DecodePass(inflate, cols, rows, PassCol[p], PassRow[p], PassColStep[p], PassRowStep[p], sink, cancellationToken);
                }
            }

            Span<byte> extra = stackalloc byte[1];
            if (inflate.Read(extra) != 0)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.TrailingData, _idat[0].Offset, $"Decompressed data is longer than the {expected} bytes IHDR implies.");
            }
        }
        catch (InvalidDataException error)
        {
            throw new ImageDecodingException(ImageDecodingFailure.CorruptCompressedData, _idat[0].Offset, "Corrupt zlib data: " + error.Message);
        }
    }

    private void DecodePass(ZLibStream inflate, int cols, int rows, int col0, int row0, int colStep, int rowStep, PixelSink sink, CancellationToken cancellationToken)
    {
        int rowBytes = (int)RowBytes(cols);
        int bpp = Math.Max(1, PixelBits / 8);
        byte[] previous = new byte[rowBytes];
        byte[] current = new byte[rowBytes];
        byte[] rgba = new byte[4 * cols];
        byte[]? paletteRgba = ColourType == 3 ? PaletteRgba() : null;
        int samplesPerPixel = PixelBits / BitDepth;
        int[] samples = new int[cols * samplesPerPixel];

        // Palette straight to luminance: one look-up per pixel.
        byte[]? paletteLuma = paletteRgba is not null && sink.Format is null ? PaletteLuma(paletteRgba) : null;
        byte[] filterByte = new byte[1];
        for (int y = 0; y < rows; y++)
        {
            if ((y & 63) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            ReadExactly(inflate, filterByte);
            ReadExactly(inflate, current);
            Unfilter(filterByte[0], current, previous, bpp);
            Unpack(current, samples);
            if (paletteLuma is not null)
            {
                sink.SetGrayRow(row0 + (y * rowStep), col0, colStep, samples, paletteLuma, _palette!.Length / 3);
            }
            else
            {
                ToRgba(samples, cols, rgba, paletteRgba);
                sink.SetRow(row0 + (y * rowStep), col0, colStep, rgba, cols);
            }

            (previous, current) = (current, previous);
        }
    }

    /// <summary>The luminance of each palette entry, alpha composited over white.</summary>
    private static byte[] PaletteLuma(byte[] paletteRgba)
    {
        byte[] luma = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            byte l = LuminanceImage.Luma(paletteRgba[4 * i], paletteRgba[(4 * i) + 1], paletteRgba[(4 * i) + 2]);
            byte a = paletteRgba[(4 * i) + 3];
            luma[i] = a == 255 ? l : LuminanceImage.OverWhite(l, a);
        }

        return luma;
    }

    /// <summary>Unpacks every sample of a row (high bits first for depths below 8; big-endian for 16).</summary>
    private void Unpack(byte[] row, int[] samples)
    {
        switch (BitDepth)
        {
            case 8:
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] = row[i];
                }

                return;
            case 16:
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] = (row[2 * i] << 8) | row[(2 * i) + 1];
                }

                return;
            default:
                {
                    int perByte = 8 / BitDepth;
                    int mask = (1 << BitDepth) - 1;
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int shift = 8 - (BitDepth * ((i % perByte) + 1));
                        samples[i] = (row[i / perByte] >> shift) & mask;
                    }

                    return;
                }
        }
    }

    /// <summary>The palette as RGBA, with tRNS alpha (255 where tRNS is shorter than PLTE).</summary>
    private byte[] PaletteRgba()
    {
        int entries = _palette!.Length / 3;
        byte[] table = new byte[4 * 256];
        for (int i = 0; i < entries; i++)
        {
            table[4 * i] = _palette[3 * i];
            table[(4 * i) + 1] = _palette[(3 * i) + 1];
            table[(4 * i) + 2] = _palette[(3 * i) + 2];
            table[(4 * i) + 3] = _transparency is not null && i < _transparency.Length ? _transparency[i] : (byte)255;
        }

        return table;
    }

    /// <summary>Converts one row of unpacked samples to 8-bit RGBA (the conversions of B-61; tRNS on full-depth values).</summary>
    private void ToRgba(int[] samples, int cols, byte[] rgba, byte[]? paletteRgba)
    {
        switch (ColourType)
        {
            case 3:
                {
                    int entries = _palette!.Length / 3;
                    for (int x = 0; x < cols; x++)
                    {
                        int index = samples[x];
                        if (index >= entries)
                        {
                            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, -1, $"Palette index {index} is outside PLTE.");
                        }

                        Buffer.BlockCopy(paletteRgba!, 4 * index, rgba, 4 * x, 4);
                    }

                    return;
                }

            case 0:
                {
                    int key = _transparency is null ? -1 : (_transparency[0] << 8) | _transparency[1];
                    for (int x = 0; x < cols; x++)
                    {
                        int raw = samples[x];
                        byte v = To8(raw);
                        rgba[4 * x] = v;
                        rgba[(4 * x) + 1] = v;
                        rgba[(4 * x) + 2] = v;
                        rgba[(4 * x) + 3] = raw == key ? (byte)0 : (byte)255;
                    }

                    return;
                }

            case 2:
                {
                    for (int x = 0; x < cols; x++)
                    {
                        int r = samples[3 * x];
                        int g = samples[(3 * x) + 1];
                        int b = samples[(3 * x) + 2];
                        bool clear = _transparency is not null
                            && r == ((_transparency[0] << 8) | _transparency[1])
                            && g == ((_transparency[2] << 8) | _transparency[3])
                            && b == ((_transparency[4] << 8) | _transparency[5]);
                        rgba[4 * x] = To8(r);
                        rgba[(4 * x) + 1] = To8(g);
                        rgba[(4 * x) + 2] = To8(b);
                        rgba[(4 * x) + 3] = clear ? (byte)0 : (byte)255;
                    }

                    return;
                }

            case 4:
                for (int x = 0; x < cols; x++)
                {
                    byte v = To8(samples[2 * x]);
                    rgba[4 * x] = v;
                    rgba[(4 * x) + 1] = v;
                    rgba[(4 * x) + 2] = v;
                    rgba[(4 * x) + 3] = To8(samples[(2 * x) + 1]);
                }

                return;
            default:
                for (int i = 0; i < 4 * cols; i++)
                {
                    rgba[i] = To8(samples[i]);
                }

                return;
        }
    }

    private static void ReadExactly(ZLibStream inflate, byte[] buffer)
    {
        int read = 0;
        while (read < buffer.Length)
        {
            int n = inflate.Read(buffer, read, buffer.Length - read);
            if (n == 0)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.Truncated, -1, "Decompressed data is shorter than IHDR implies.");
            }

            read += n;
        }
    }

    /// <summary>Reverses one row filter in place (§9.2–9.4).</summary>
    private static void Unfilter(byte type, byte[] row, byte[] above, int bpp)
    {
        switch (type)
        {
            case 0:
                return;
            case 1:
                for (int i = bpp; i < row.Length; i++)
                {
                    row[i] += row[i - bpp];
                }

                return;
            case 2:
                for (int i = 0; i < row.Length; i++)
                {
                    row[i] += above[i];
                }

                return;
            case 3:
                for (int i = 0; i < row.Length; i++)
                {
                    int left = i >= bpp ? row[i - bpp] : 0;
                    row[i] += (byte)((left + above[i]) >> 1);
                }

                return;
            case 4:
                for (int i = 0; i < row.Length; i++)
                {
                    int a = i >= bpp ? row[i - bpp] : 0;
                    int b = above[i];
                    int c = i >= bpp ? above[i - bpp] : 0;
                    row[i] += (byte)Paeth(a, b, c);
                }

                return;
            default:
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, -1, $"Unknown filter type {type}.");
        }
    }

    /// <summary>The Paeth predictor (PNG §9.4): the neighbour nearest to a + b − c, ties in the order a, b, c.</summary>
    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a);
        int pb = Math.Abs(p - b);
        int pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc)
        {
            return a;
        }

        return pb <= pc ? b : c;
    }

    /// <summary>Converts a sample to 8 bits: low depths scaled to full range (§13.12), 16-bit as round(v × 255 / 65535) (lossy, B-61).</summary>
    private byte To8(int sample) => BitDepth switch
    {
        8 => (byte)sample,
        16 => (byte)(((sample * 255) + 32767) / 65535),
        _ => (byte)(sample * 255 / ((1 << BitDepth) - 1)),
    };

    private long RowBytes(long pixels) => ((pixels * PixelBits) + 7) / 8;

    private static long PassSize(long size, int start, int step) => size <= start ? 0 : ((size - start) + step - 1) / step;

    private int TotalIdatLength()
    {
        long total = 0;
        foreach ((_, int length) in _idat)
        {
            total += length;
        }

        if (total > int.MaxValue)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.UnsupportedFeature, _idat[0].Offset, "Compressed image data over 2 GB.");
        }

        return (int)total;
    }

    private void CheckZlibHeader(byte[] compressed)
    {
        if (compressed.Length < 2)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, _idat[0].Offset, "zlib header cut short.");
        }

        int cmf = compressed[0];
        int flg = compressed[1];
        if ((cmf & 0x0F) != 8 || (cmf >> 4) > 7 || (((cmf << 8) | flg) % 31) != 0 || (flg & 0x20) != 0)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, _idat[0].Offset, "zlib header invalid (method, window, check bits or preset dictionary).");
        }
    }

    private void ReadHeader(ReadOnlySpan<byte> data, int at, ReadLimits limits)
    {
        if (data.Length != 13)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "IHDR length must be 13.");
        }

        uint width = BinaryPrimitives.ReadUInt32BigEndian(data);
        uint height = BinaryPrimitives.ReadUInt32BigEndian(data[4..]);
        if (width == 0 || height == 0 || width > int.MaxValue || height > int.MaxValue)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Width and height must be 1 to 2^31 - 1.");
        }

        BitDepth = data[8];
        ColourType = data[9];
        bool valid = ColourType switch
        {
            0 => BitDepth is 1 or 2 or 4 or 8 or 16,
            3 => BitDepth is 1 or 2 or 4 or 8,
            2 or 4 or 6 => BitDepth is 8 or 16,
            _ => false,
        };
        if (!valid || data[10] != 0 || data[11] != 0 || data[12] > 1)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Invalid IHDR field combination.");
        }

        Interlaced = data[12] == 1;
        limits.RequireSize(width, height);
        Width = (int)width;
        Height = (int)height;
    }

    private void ReadTransparency(ReadOnlySpan<byte> data, int at, bool seenPalette)
    {
        switch (ColourType)
        {
            case 0 when data.Length == 2:
            case 2 when data.Length == 6:
                break;
            case 3 when seenPalette && data.Length <= (_palette?.Length ?? 0) / 3:
                break;
            default:
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "tRNS not allowed or wrong length for this colour type.");
        }

        _transparency = data.ToArray();
    }
}
