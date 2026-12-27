using System;
using Chuvadi.Barcodes.Encoders.QrFamily;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>One explicit data segment of a QR or Micro QR symbol. Immutable: content is copied when the segment is created.</summary>
public sealed class QrSegment
{
    private readonly byte[] _bytes;

    private QrSegment(QrSegmentMode mode, string? text, byte[] bytes, int eciAssignment, int[]? kanjiValues)
    {
        Mode = mode;
        Text = text;
        _bytes = bytes;
        EciAssignment = eciAssignment;
        KanjiValues = kanjiValues;
    }

    /// <summary>Gets the segment kind.</summary>
    public QrSegmentMode Mode { get; }

    /// <summary>Gets the characters of a numeric, alphanumeric or Kanji segment; <see langword="null"/> for byte and ECI segments.</summary>
    public string? Text { get; }

    /// <summary>Gets the bytes of a byte segment (a read-only view of the segment's own copy); empty for other kinds.</summary>
    public ReadOnlyMemory<byte> Data => _bytes;

    /// <summary>Gets the ECI assignment number of an ECI segment; -1 for other kinds.</summary>
    public int EciAssignment { get; }

    /// <summary>Gets the 13-bit Kanji values (internal).</summary>
    internal int[]? KanjiValues { get; }

    /// <summary>Gets the number of characters (numeric, alphanumeric, Kanji) or bytes (byte) the character-count field holds; 0 for ECI.</summary>
    internal int CharacterCount => Mode switch
    {
        QrSegmentMode.Byte => _bytes.Length,
        QrSegmentMode.Eci => 0,
        QrSegmentMode.Kanji => KanjiValues!.Length,
        _ => Text!.Length,
    };

    /// <summary>Creates a numeric segment.</summary>
    /// <param name="digits">One or more ASCII digits 0–9.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="digits"/> is empty or holds a non-digit.</exception>
    public static QrSegment Numeric(string digits)
    {
        ArgumentNullException.ThrowIfNull(digits);
        RequireNotEmpty(digits.Length, nameof(digits));
        for (int i = 0; i < digits.Length; i++)
        {
            if (!QrCharacters.IsDigit(digits[i]))
            {
                throw new ArgumentException($"Character at index {i} is not a digit 0–9.", nameof(digits));
            }
        }

        return new QrSegment(QrSegmentMode.Numeric, digits, [], -1, null);
    }

    /// <summary>Creates an alphanumeric segment.</summary>
    /// <param name="text">One or more characters from 0–9, A–Z, space and <c>$ % * + - . / :</c>.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static QrSegment Alphanumeric(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        RequireNotEmpty(text.Length, nameof(text));
        for (int i = 0; i < text.Length; i++)
        {
            if (QrCharacters.AlphanumericValue(text[i]) < 0)
            {
                throw new ArgumentException($"Character at index {i} is not in the alphanumeric set.", nameof(text));
            }
        }

        return new QrSegment(QrSegmentMode.Alphanumeric, text, [], -1, null);
    }

    /// <summary>Creates a byte segment from a copy of <paramref name="data"/>.</summary>
    /// <param name="data">One or more bytes.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="data"/> is empty.</exception>
    public static QrSegment Bytes(ReadOnlySpan<byte> data)
    {
        RequireNotEmpty(data.Length, nameof(data));
        return new QrSegment(QrSegmentMode.Byte, null, data.ToArray(), -1, null);
    }

    /// <summary>Creates a Kanji segment.</summary>
    /// <param name="text">One or more characters whose Shift JIS (code page 932) form is a double-byte code in 0x8140–0x9FFC or 0xE040–0xEBBF.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static QrSegment Kanji(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        RequireNotEmpty(text.Length, nameof(text));
        int[] values = new int[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            int value = ShiftJisText.KanjiValue(text[i]);
            if (value < 0)
            {
                throw new ArgumentException($"Character at index {i} is not a Shift JIS Kanji-mode character.", nameof(text));
            }

            values[i] = value;
        }

        return new QrSegment(QrSegmentMode.Kanji, text, [], -1, values);
    }

    /// <summary>Creates an ECI segment.</summary>
    /// <param name="assignment">The ECI assignment number, 0 to 999999.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="assignment"/> is out of range.</exception>
    public static QrSegment Eci(int assignment)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(assignment);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(assignment, 999_999);
        return new QrSegment(QrSegmentMode.Eci, null, [], assignment, null);
    }

    /// <summary>Creates a byte segment that takes ownership of an array the encoder built.</summary>
    internal static QrSegment OwnedBytes(byte[] data) => new(QrSegmentMode.Byte, null, data, -1, null);

    /// <summary>Creates a Kanji segment from values the encoder already computed.</summary>
    internal static QrSegment OwnedKanji(string text, int[] values) => new(QrSegmentMode.Kanji, text, [], -1, values);

    /// <summary>Creates a numeric or alphanumeric segment from text the encoder already checked.</summary>
    internal static QrSegment Checked(QrSegmentMode mode, string text) => new(mode, text, [], -1, null);

    private static void RequireNotEmpty(int length, string name)
    {
        if (length == 0)
        {
            throw new ArgumentException("A segment must not be empty.", name);
        }
    }
}
