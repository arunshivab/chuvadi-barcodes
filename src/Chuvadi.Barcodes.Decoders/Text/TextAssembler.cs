using System.Collections.Generic;
using System.Text;

namespace Chuvadi.Barcodes.Decoders.Text;

/// <summary>Turns decoded segments into text, strictly, with the ECI in force (Rule 5 B-56).</summary>
/// <remarks>
/// Kanji-mode segments are Shift JIS (code page 932). Other segments use the character set of
/// the ECI in force. Without an ECI, numeric and alphanumeric data is ASCII and byte data
/// follows <see cref="DefaultTextEncoding"/>: ISO-8859-1, or UTF-8 when every no-ECI byte taken
/// together is valid UTF-8 and holds a multi-byte sequence (D-431 Q-6). Adjacent segments with
/// the same character set are decoded as one run, so a multi-byte character may span them.
/// Any invalid byte gives no text, never a substitute character.
/// </remarks>
internal static class TextAssembler
{
    public static (string? Text, TextDecodingFailure? Error, TextSource Source) Decode(IReadOnlyList<DecodedSegment> segments, DefaultTextEncoding policy)
    {
        bool anyEci = false;
        bool anyByteWithoutEci = false;
        bool anyKanji = false;
        foreach (DecodedSegment s in segments)
        {
            anyEci |= s.RawEci >= 0;
            anyKanji |= s.Mode == DecodedSegmentMode.Kanji;
            anyByteWithoutEci |= s.RawEci < 0 && s.Mode == DecodedSegmentMode.Byte;
        }

        CharacterSet noEci = CharacterSet.Latin1;
        bool heuristic = false;
        if (policy == DefaultTextEncoding.Utf8IfValid && anyByteWithoutEci && LooksLikeUtf8(segments))
        {
            noEci = CharacterSet.Utf8;
            heuristic = true;
        }

        TextSource source = anyEci ? TextSource.Eci
            : anyByteWithoutEci ? (heuristic ? TextSource.Utf8Heuristic : TextSource.SpecDefault)
            : anyKanji ? TextSource.KanjiMode
            : TextSource.SpecDefault;

        StringBuilder text = new();
        int offset = 0;
        int i = 0;
        while (i < segments.Count)
        {
            DecodedSegment first = segments[i];
            if (first.RawEci == 899 && first.Mode != DecodedSegmentMode.Kanji)
            {
                return (null, new TextDecodingFailure(TextDecodingFailureReason.BinaryData, null, 899), source);
            }

            CharacterSet? set = SetFor(first, noEci);
            if (set is null)
            {
                return (null, new TextDecodingFailure(TextDecodingFailureReason.UnsupportedEci, null, first.Eci), source);
            }

            int runStart = offset;
            List<byte> run = [];
            int j = i;
            while (j < segments.Count && SameSet(segments[j], first, noEci))
            {
                run.AddRange(segments[j].Bytes.Span);
                offset += segments[j].Bytes.Length;
                j++;
            }

            if (!set.TryDecode(run.ToArray(), out string part, out int invalidAt))
            {
                return (null, new TextDecodingFailure(TextDecodingFailureReason.InvalidBytes, runStart + invalidAt, first.Mode == DecodedSegmentMode.Kanji ? null : first.Eci), source);
            }

            text.Append(part);
            i = j;
        }

        return (text.ToString(), null, source);
    }

    private static CharacterSet? SetFor(DecodedSegment segment, CharacterSet noEci)
    {
        if (segment.Mode == DecodedSegmentMode.Kanji)
        {
            return CharacterSet.ShiftJis;
        }

        return segment.RawEci < 0 ? noEci : CharacterSet.ForEci(segment.RawEci);
    }

    private static bool SameSet(DecodedSegment a, DecodedSegment b, CharacterSet noEci) =>
        ReferenceEquals(SetFor(a, noEci), SetFor(b, noEci)) && (a.RawEci == 899) == (b.RawEci == 899);

    /// <summary>True when the bytes of every no-ECI, non-Kanji segment, taken in order, are valid UTF-8 with at least one byte ≥ 0x80.</summary>
    private static bool LooksLikeUtf8(IReadOnlyList<DecodedSegment> segments)
    {
        List<byte> bytes = [];
        bool high = false;
        foreach (DecodedSegment s in segments)
        {
            if (s.RawEci < 0 && s.Mode != DecodedSegmentMode.Kanji)
            {
                foreach (byte b in s.Bytes.Span)
                {
                    bytes.Add(b);
                    high |= b >= 0x80;
                }
            }
        }

        return high && CharacterSet.Utf8.TryDecode(bytes.ToArray(), out _, out _);
    }
}
