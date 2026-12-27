using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Writes QR mode headers and segment content into a <see cref="BitSink"/>.</summary>
/// <remarks>
/// Mode indicators (Wikipedia "QR code", encoding table): numeric 0001, alphanumeric 0010,
/// byte 0100, Kanji 1000, ECI 0111, structured append 0011, FNC1 first position 0101,
/// FNC1 second position 1001. ECI designator: 1, 2 or 3 bytes with leading 0, 10, 110
/// (same source). Numeric groups of 3/2/1 digits in 10/7/4 bits; alphanumeric pairs
/// 45·a + b in 11 bits, a single character in 6 (Thonky, "Data Encoding").
/// </remarks>
internal static class QrBitStream
{
    public static int EciBits(int assignment) => 4 + (assignment < 128 ? 8 : (assignment < 16384 ? 16 : 24));

    public static void WriteEci(BitSink sink, int assignment)
    {
        sink.Write(0b0111, 4);
        if (assignment < 128)
        {
            sink.Write(assignment, 8);
        }
        else if (assignment < 16384)
        {
            sink.Write(0b10, 2);
            sink.Write(assignment, 14);
        }
        else
        {
            sink.Write(0b110, 3);
            sink.Write(assignment, 21);
        }
    }

    public static void WriteStructuredAppend(BitSink sink, QrStructuredAppendInfo info)
    {
        sink.Write(0b0011, 4);
        sink.Write(info.Index, 4);
        sink.Write(info.Count - 1, 4);
        sink.Write(info.Parity, 8);
    }

    public static int ModeIndicator(QrSegmentMode mode) => mode switch
    {
        QrSegmentMode.Numeric => 0b0001,
        QrSegmentMode.Alphanumeric => 0b0010,
        QrSegmentMode.Byte => 0b0100,
        QrSegmentMode.Kanji => 0b1000,
        _ => 0b0111,
    };

    /// <summary>Bits a segment needs in a band, headers included.</summary>
    public static int SegmentBits(QrSegment segment, int band)
    {
        if (segment.Mode == QrSegmentMode.Eci)
        {
            return EciBits(segment.EciAssignment);
        }

        int count = segment.CharacterCount;
        int body = segment.Mode switch
        {
            QrSegmentMode.Numeric => (10 * (count / 3)) + (count % 3 == 0 ? 0 : (count % 3 == 1 ? 4 : 7)),
            QrSegmentMode.Alphanumeric => (11 * (count / 2)) + (6 * (count % 2)),
            QrSegmentMode.Byte => 8 * count,
            _ => 13 * count,
        };
        return Segmenter.ModeIndicatorBits + Segmenter.CountBits(segment.Mode, band) + body;
    }

    /// <summary>Writes one QR Code segment (mode indicator, count, content).</summary>
    public static void WriteSegment(BitSink sink, QrSegment segment, int band)
    {
        if (segment.Mode == QrSegmentMode.Eci)
        {
            WriteEci(sink, segment.EciAssignment);
            return;
        }

        sink.Write(ModeIndicator(segment.Mode), 4);
        sink.Write(segment.CharacterCount, Segmenter.CountBits(segment.Mode, band));
        WriteContent(sink, segment);
    }

    /// <summary>Writes one Micro QR segment (mode indicator of version − 1 bits, count, content).</summary>
    public static void WriteMicroSegment(BitSink sink, QrSegment segment, int version)
    {
        sink.Write(MicroQrFacts.ModeIndicatorValue(segment.Mode), MicroQrFacts.ModeIndicatorBits(version));
        sink.Write(segment.CharacterCount, MicroQrFacts.CountBits(segment.Mode, version));
        WriteContent(sink, segment);
    }

    /// <summary>Bits a Micro QR segment needs, or -1 when the version doesn't offer its mode.</summary>
    public static int MicroSegmentBits(QrSegment segment, int version)
    {
        int countBits = MicroQrFacts.CountBits(segment.Mode, version);
        if (countBits < 0 || segment.CharacterCount >= (1 << countBits))
        {
            return -1;
        }

        return SegmentBits(segment, 0) - Segmenter.ModeIndicatorBits - Segmenter.CountBits(segment.Mode, 0) + MicroQrFacts.ModeIndicatorBits(version) + countBits;
    }

    private static void WriteContent(BitSink sink, QrSegment segment)
    {
        switch (segment.Mode)
        {
            case QrSegmentMode.Numeric:
                WriteDigits(sink, segment.Text!);
                break;
            case QrSegmentMode.Alphanumeric:
                WriteAlphanumeric(sink, segment.Text!);
                break;
            case QrSegmentMode.Byte:
                ReadOnlySpan<byte> bytes = segment.Data.Span;
                foreach (byte b in bytes)
                {
                    sink.Write(b, 8);
                }

                break;
            default:
                foreach (int value in segment.KanjiValues!)
                {
                    sink.Write(value, 13);
                }

                break;
        }
    }

    /// <summary>Checks a segment's count fits its count field in a band.</summary>
    public static bool CountFits(QrSegment segment, int band) =>
        segment.Mode == QrSegmentMode.Eci || segment.CharacterCount < (1 << Segmenter.CountBits(segment.Mode, band));

    /// <summary>Turns planned runs into segments.</summary>
    public static List<QrSegment> ToSegments(DataUnits units, List<UnitRun> runs)
    {
        List<QrSegment> segments = new(runs.Count);
        foreach (UnitRun run in runs)
        {
            switch (run.Mode)
            {
                case QrSegmentMode.Numeric:
                    {
                        char[] digits = new char[run.End - run.Start];
                        List<byte> bytes = [];
                        units.CopyBytes(run.Start, run.End, bytes);
                        for (int i = 0; i < digits.Length; i++)
                        {
                            digits[i] = (char)bytes[i];
                        }

                        segments.Add(QrSegment.Checked(QrSegmentMode.Numeric, new string(digits)));
                        break;
                    }

                case QrSegmentMode.Alphanumeric:
                    {
                        List<char> chars = [];
                        for (int u = run.Start; u < run.End; u++)
                        {
                            for (int k = 0; k < units.AlphanumericLength(u); k++)
                            {
                                chars.Add(QrCharacters.AlphanumericSet[units.AlphanumericValue(u, k)]);
                            }
                        }

                        segments.Add(QrSegment.Checked(QrSegmentMode.Alphanumeric, new string([.. chars])));
                        break;
                    }

                case QrSegmentMode.Byte:
                    {
                        List<byte> bytes = [];
                        units.CopyBytes(run.Start, run.End, bytes);
                        segments.Add(QrSegment.OwnedBytes([.. bytes]));
                        break;
                    }

                default:
                    {
                        int[] values = new int[run.End - run.Start];
                        char[] chars = new char[values.Length];
                        for (int u = run.Start; u < run.End; u++)
                        {
                            values[u - run.Start] = units.KanjiValue(u);
                            chars[u - run.Start] = units.KanjiCharacter(u);
                        }

                        segments.Add(QrSegment.OwnedKanji(new string(chars), values));
                        break;
                    }
            }
        }

        return segments;
    }

    private static void WriteDigits(BitSink sink, string digits)
    {
        int i = 0;
        for (; i + 3 <= digits.Length; i += 3)
        {
            sink.Write(((digits[i] - '0') * 100) + ((digits[i + 1] - '0') * 10) + (digits[i + 2] - '0'), 10);
        }

        int rest = digits.Length - i;
        if (rest == 2)
        {
            sink.Write(((digits[i] - '0') * 10) + (digits[i + 1] - '0'), 7);
        }
        else if (rest == 1)
        {
            sink.Write(digits[i] - '0', 4);
        }
    }

    private static void WriteAlphanumeric(BitSink sink, string text)
    {
        int i = 0;
        for (; i + 2 <= text.Length; i += 2)
        {
            sink.Write((45 * QrCharacters.AlphanumericValue(text[i])) + QrCharacters.AlphanumericValue(text[i + 1]), 11);
        }

        if (i < text.Length)
        {
            sink.Write(QrCharacters.AlphanumericValue(text[i]), 6);
        }
    }
}
