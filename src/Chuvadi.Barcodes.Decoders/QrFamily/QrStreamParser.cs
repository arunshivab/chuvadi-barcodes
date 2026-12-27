using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>Parses a corrected QR data-codeword stream into segments (Rule 5 B-47b, B-55).</summary>
/// <remarks>
/// Mode indicators (4 bits): 0001 numeric, 0010 alphanumeric, 0100 byte, 1000 Kanji,
/// 0111 ECI, 0011 structured append, 0101 FNC1 first position, 1001 FNC1 second position,
/// 0000 terminator (S-QR-1). Numeric: 3 digits in 10 bits, 2 in 7, 1 in 4. Alphanumeric: 2
/// characters in 11 bits as 45·a + b, 1 in 6. Kanji: 13 bits, the inverse of the encoder's
/// compaction (S-QR-3). ECI designator: 1, 2 or 3 bytes by its leading bits 0, 10, 110.
/// Any value out of range, any count that doesn't fit, an unknown indicator, a non-zero bit
/// between the terminator and the byte boundary, or a header after data makes the stream
/// implausible, and the symbol gives no result.
/// </remarks>
internal static class QrStreamParser
{
    private const string Alphanumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

    public static ParsedStream? Parse(byte[] data, StreamLayout layout) => Parse(data, data.Length * 8, layout);

    /// <summary>Parses the first <paramref name="bitLength"/> bits (Micro QR M1 and M3 end in a 4-bit half codeword).</summary>
    public static ParsedStream? Parse(byte[] data, int bitLength, StreamLayout layout)
    {
        if (layout.Micro)
        {
            return ParseMicro(data, bitLength, layout);
        }

        StreamBits bits = new(data, bitLength);
        List<DecodedSegment> segments = [];
        int eci = -1;
        int firstEci = -1;
        QrFnc1Mode fnc1 = QrFnc1Mode.None;
        string? aim = null;
        QrStructuredAppendInfo? structuredAppend = null;
        bool terminated = false;
        while (true)
        {
            if (bits.Remaining < layout.ModeBits)
            {
                // A terminator cut short by the end of capacity: whatever is left must be zero.
                if (bits.Remaining > 0 && bits.Read(bits.Remaining) != 0)
                {
                    return null;
                }

                break;
            }

            int mode = bits.Read(layout.ModeBits);
            switch (mode)
            {
                case 0b0000:
                    terminated = true;
                    break;
                case 0b0001:
                    if (!ReadNumeric(bits, layout, eci, segments))
                    {
                        return null;
                    }

                    break;
                case 0b0010:
                    if (!ReadAlphanumeric(bits, layout, eci, fnc1 != QrFnc1Mode.None, segments))
                    {
                        return null;
                    }

                    break;
                case 0b0100:
                    if (!ReadBytes(bits, layout, eci, segments))
                    {
                        return null;
                    }

                    break;
                case 0b1000:
                    if (!ReadKanji(bits, layout, eci, segments))
                    {
                        return null;
                    }

                    break;
                case 0b0111:
                    eci = ReadEci(bits);
                    if (eci < 0)
                    {
                        return null;
                    }

                    if (firstEci < 0)
                    {
                        firstEci = eci;
                    }

                    break;
                case 0b0011:
                    if (structuredAppend is not null || segments.Count > 0 || fnc1 != QrFnc1Mode.None || firstEci >= 0 || bits.Remaining < 16)
                    {
                        return null;
                    }

                    int index = bits.Read(4);
                    int count = bits.Read(4) + 1;
                    int parity = bits.Read(8);
                    if (index >= count)
                    {
                        return null;
                    }

                    structuredAppend = new QrStructuredAppendInfo(index, count, parity);
                    break;
                case 0b0101:
                    if (fnc1 != QrFnc1Mode.None || segments.Count > 0)
                    {
                        return null;
                    }

                    fnc1 = QrFnc1Mode.Gs1;
                    break;
                case 0b1001:
                    if (fnc1 != QrFnc1Mode.None || segments.Count > 0 || bits.Remaining < 8)
                    {
                        return null;
                    }

                    aim = AimIndicator(bits.Read(8));
                    if (aim is null)
                    {
                        return null;
                    }

                    fnc1 = QrFnc1Mode.Aim;
                    break;
                default:
                    return null;
            }

            if (terminated)
            {
                break;
            }
        }

        // Zero bits up to the byte boundary, then pad codewords.
        bool nonStandard = false;
        if (terminated)
        {
            int toBoundary = (8 - (bits.Position & 7)) & 7;
            if (toBoundary > bits.Remaining || bits.Read(toBoundary) != 0)
            {
                return null;
            }

            for (int k = 0; bits.Remaining >= 8; k++)
            {
                nonStandard |= bits.Read(8) != (k % 2 == 0 ? 0xEC : 0x11);
            }
        }

        return new ParsedStream(segments, firstEci, fnc1, aim, structuredAppend, nonStandard);
    }

    /// <summary>
    /// Micro QR: no ECI, FNC1 or structured append. A terminator is 2V + 1 zero bits (or
    /// whatever is left, if fewer), checked before each mode indicator because a terminator
    /// looks like a numeric segment of length 0.
    /// </summary>
    private static ParsedStream? ParseMicro(byte[] data, int bitLength, StreamLayout layout)
    {
        StreamBits bits = new(data, bitLength);
        List<DecodedSegment> segments = [];
        bool terminated = false;
        while (bits.Remaining > 0)
        {
            int peek = Math.Min(bits.Remaining, layout.TerminatorBits);
            if (bits.Peek(peek) == 0)
            {
                bits.Read(peek);
                terminated = true;
                break;
            }

            if (bits.Remaining < layout.ModeBits)
            {
                return null;
            }

            int mode = layout.ModeBits == 0 ? 0 : bits.Read(layout.ModeBits);
            bool ok = mode switch
            {
                0 => ReadNumeric(bits, layout, -1, segments),
                1 => layout.CountBits(DecodedSegmentMode.Alphanumeric) > 0 && ReadAlphanumeric(bits, layout, -1, false, segments),
                2 => layout.CountBits(DecodedSegmentMode.Byte) > 0 && ReadBytes(bits, layout, -1, segments),
                3 => layout.CountBits(DecodedSegmentMode.Kanji) > 0 && ReadKanji(bits, layout, -1, segments),
                _ => false,
            };
            if (!ok)
            {
                return null;
            }
        }

        bool nonStandard = false;
        if (terminated)
        {
            int toBoundary = Math.Min((8 - (bits.Position & 7)) & 7, bits.Remaining);
            if (bits.Read(toBoundary) != 0)
            {
                return null;
            }

            for (int k = 0; bits.Remaining >= 8; k++)
            {
                nonStandard |= bits.Read(8) != (k % 2 == 0 ? 0xEC : 0x11);
            }

            nonStandard |= bits.Remaining > 0 && bits.Read(bits.Remaining) != 0;
        }

        return new ParsedStream(segments, -1, QrFnc1Mode.None, null, null, nonStandard);
    }

    /// <summary>Two digits are stored as their value 0–99; a letter as its ASCII code + 100.</summary>
    private static string? AimIndicator(int value)
    {
        if (value <= 99)
        {
            return value.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
        }

        int letter = value - 100;
        return (letter is >= 'A' and <= 'Z') || (letter is >= 'a' and <= 'z') ? ((char)letter).ToString() : null;
    }

    private static int ReadEci(StreamBits bits)
    {
        if (bits.Remaining < 8)
        {
            return -1;
        }

        int first = bits.Read(8);
        if ((first & 0x80) == 0)
        {
            return first;
        }

        if ((first & 0xC0) == 0x80)
        {
            return bits.Remaining < 8 ? -1 : ((first & 0x3F) << 8) | bits.Read(8);
        }

        if ((first & 0xE0) == 0xC0)
        {
            if (bits.Remaining < 16)
            {
                return -1;
            }

            int value = ((first & 0x1F) << 16) | bits.Read(16);
            return value <= 999_999 ? value : -1;
        }

        return -1;
    }

    private static bool ReadNumeric(StreamBits bits, StreamLayout layout, int eci, List<DecodedSegment> segments)
    {
        int countBits = layout.CountBits(DecodedSegmentMode.Numeric);
        if (bits.Remaining < countBits)
        {
            return false;
        }

        int count = bits.Read(countBits);
        long needed = (10L * (count / 3)) + (count % 3 == 2 ? 7 : count % 3 == 1 ? 4 : 0);
        if (needed > bits.Remaining)
        {
            return false;
        }

        byte[] digits = new byte[count];
        int k = 0;
        while (count - k >= 3)
        {
            int v = bits.Read(10);
            if (v > 999)
            {
                return false;
            }

            digits[k++] = (byte)('0' + (v / 100));
            digits[k++] = (byte)('0' + (v / 10 % 10));
            digits[k++] = (byte)('0' + (v % 10));
        }

        if (count - k == 2)
        {
            int v = bits.Read(7);
            if (v > 99)
            {
                return false;
            }

            digits[k++] = (byte)('0' + (v / 10));
            digits[k++] = (byte)('0' + (v % 10));
        }
        else if (count - k == 1)
        {
            int v = bits.Read(4);
            if (v > 9)
            {
                return false;
            }

            digits[k] = (byte)('0' + v);
        }

        segments.Add(new DecodedSegment(DecodedSegmentMode.Numeric, eci, count, digits));
        return true;
    }

    private static bool ReadAlphanumeric(StreamBits bits, StreamLayout layout, int eci, bool gs1, List<DecodedSegment> segments)
    {
        int countBits = layout.CountBits(DecodedSegmentMode.Alphanumeric);
        if (bits.Remaining < countBits)
        {
            return false;
        }

        int count = bits.Read(countBits);
        long needed = (11L * (count / 2)) + (count % 2 == 1 ? 6 : 0);
        if (needed > bits.Remaining)
        {
            return false;
        }

        char[] chars = new char[count];
        int k = 0;
        while (count - k >= 2)
        {
            int v = bits.Read(11);
            if (v > (45 * 45) - 1)
            {
                return false;
            }

            chars[k++] = Alphanumeric[v / 45];
            chars[k++] = Alphanumeric[v % 45];
        }

        if (count - k == 1)
        {
            int v = bits.Read(6);
            if (v > 44)
            {
                return false;
            }

            chars[k] = Alphanumeric[v];
        }

        List<byte> bytes = new(count);
        for (int i = 0; i < count; i++)
        {
            if (gs1 && chars[i] == '%')
            {
                // GS1 / AIM FNC1: "%%" is a literal '%', a single '%' is the GS separator (B-16 in reverse).
                if (i + 1 < count && chars[i + 1] == '%')
                {
                    bytes.Add((byte)'%');
                    i++;
                }
                else
                {
                    bytes.Add(0x1D);
                }
            }
            else
            {
                bytes.Add((byte)chars[i]);
            }
        }

        segments.Add(new DecodedSegment(DecodedSegmentMode.Alphanumeric, eci, count, [.. bytes]));
        return true;
    }

    private static bool ReadBytes(StreamBits bits, StreamLayout layout, int eci, List<DecodedSegment> segments)
    {
        int countBits = layout.CountBits(DecodedSegmentMode.Byte);
        if (bits.Remaining < countBits)
        {
            return false;
        }

        int count = bits.Read(countBits);
        if (8L * count > bits.Remaining)
        {
            return false;
        }

        byte[] bytes = new byte[count];
        for (int i = 0; i < count; i++)
        {
            bytes[i] = (byte)bits.Read(8);
        }

        segments.Add(new DecodedSegment(DecodedSegmentMode.Byte, eci, count, bytes));
        return true;
    }

    private static bool ReadKanji(StreamBits bits, StreamLayout layout, int eci, List<DecodedSegment> segments)
    {
        int countBits = layout.CountBits(DecodedSegmentMode.Kanji);
        if (bits.Remaining < countBits)
        {
            return false;
        }

        int count = bits.Read(countBits);
        if (13L * count > bits.Remaining)
        {
            return false;
        }

        byte[] bytes = new byte[2 * count];
        for (int i = 0; i < count; i++)
        {
            int v = bits.Read(13);

            // Inverse of the compaction: v = high × 0xC0 + low of (code − 0x8140) or (code − 0xC140).
            int offset = ((v / 0xC0) << 8) | (v % 0xC0);
            int code = offset + 0x8140 <= 0x9FFC ? offset + 0x8140 : offset + 0xC140;
            int low = code & 0xFF;
            bool inRange = (code >= 0x8140 && code <= 0x9FFC) || (code >= 0xE040 && code <= 0xEBBF);
            if (!inRange || low < 0x40 || low > 0xFC || low == 0x7F)
            {
                return false;
            }

            bytes[2 * i] = (byte)(code >> 8);
            bytes[(2 * i) + 1] = (byte)low;
        }

        segments.Add(new DecodedSegment(DecodedSegmentMode.Kanji, eci, count, bytes));
        return true;
    }
}

/// <summary>A parsed bit stream.</summary>
internal sealed record ParsedStream(
    IReadOnlyList<DecodedSegment> Segments,
    int FirstEci,
    QrFnc1Mode Fnc1,
    string? AimApplicationIndicator,
    QrStructuredAppendInfo? StructuredAppend,
    bool NonStandardPadding)
{
    /// <summary>Gets all segment bytes in order.</summary>
    public byte[] Bytes()
    {
        int total = 0;
        foreach (DecodedSegment s in Segments)
        {
            total += s.Bytes.Length;
        }

        byte[] all = new byte[total];
        int at = 0;
        foreach (DecodedSegment s in Segments)
        {
            s.Bytes.Span.CopyTo(all.AsSpan(at));
            at += s.Bytes.Length;
        }

        return all;
    }
}
