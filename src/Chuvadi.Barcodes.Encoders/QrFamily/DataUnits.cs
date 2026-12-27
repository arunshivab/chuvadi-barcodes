using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>
/// The input split into units: one unit per character (text) or per byte (bytes), with the
/// bytes it occupies and which compact modes can carry it.
/// </summary>
internal sealed class DataUnits
{
    private readonly List<byte> _bytes = [];
    private readonly List<int> _byteStart = [0];
    private readonly List<bool> _digit = [];
    private readonly List<int> _alnumFirst = [];
    private readonly List<int> _alnumSecond = [];
    private readonly List<int> _kanji = [];
    private readonly List<char> _kanjiChar = [];

    public int Count => _digit.Count;

    public bool IsDigit(int unit) => _digit[unit];

    /// <summary>Number of alphanumeric characters the unit needs (0 = not alphanumeric, 2 = GS1 literal '%').</summary>
    public int AlphanumericLength(int unit) => _alnumFirst[unit] < 0 ? 0 : (_alnumSecond[unit] < 0 ? 1 : 2);

    public int AlphanumericValue(int unit, int index) => index == 0 ? _alnumFirst[unit] : _alnumSecond[unit];

    public int KanjiValue(int unit) => _kanji[unit];

    public char KanjiCharacter(int unit) => _kanjiChar[unit];

    public int ByteLength(int unit) => _byteStart[unit + 1] - _byteStart[unit];

    public void CopyBytes(int start, int end, List<byte> destination)
    {
        for (int i = _byteStart[start]; i < _byteStart[end]; i++)
        {
            destination.Add(_bytes[i]);
        }
    }

    public byte[] AllBytes() => [.. _bytes];

    /// <summary>Returns the units in [start, end) as a new instance.</summary>
    public DataUnits Slice(int start, int end)
    {
        DataUnits part = new();
        for (int u = start; u < end; u++)
        {
            for (int b = _byteStart[u]; b < _byteStart[u + 1]; b++)
            {
                part._bytes.Add(_bytes[b]);
            }

            part._byteStart.Add(part._bytes.Count);
            part._digit.Add(_digit[u]);
            part._alnumFirst.Add(_alnumFirst[u]);
            part._alnumSecond.Add(_alnumSecond[u]);
            part._kanji.Add(_kanji[u]);
            part._kanjiChar.Add(_kanjiChar[u]);
        }

        return part;
    }

    /// <summary>Builds units from text in a single-byte or UTF-8 character set.</summary>
    /// <param name="text">The text (surrogates already validated).</param>
    /// <param name="utf8">True for UTF-8; false for ISO-8859-1 (caller guarantees every character ≤ U+00FF).</param>
    /// <param name="gs1">True when U+001D marks GS1 separators.</param>
    public static DataUnits FromText(string text, bool utf8, bool gs1)
    {
        DataUnits units = new();
        Span<byte> buffer = stackalloc byte[4];
        for (int i = 0; i < text.Length; i++)
        {
            int codePoint = text[i];
            int charLength = 1;
            if (char.IsHighSurrogate(text[i]))
            {
                codePoint = char.ConvertToUtf32(text[i], text[i + 1]);
                charLength = 2;
            }

            int written;
            if (utf8)
            {
                written = new System.Text.Rune(codePoint).EncodeToUtf8(buffer);
            }
            else
            {
                buffer[0] = (byte)codePoint;
                written = 1;
            }

            units.Add(buffer[..written], codePoint, gs1, -1, '\0');
            i += charLength - 1;
        }

        return units;
    }

    /// <summary>Builds units from text in Shift JIS (code page 932).</summary>
    /// <exception cref="BarcodeEncodingException">A character has no Shift JIS mapping.</exception>
    public static DataUnits FromShiftJisText(string text, bool gs1)
    {
        DataUnits units = new();
        Span<byte> buffer = stackalloc byte[4];
        for (int i = 0; i < text.Length; i++)
        {
            if (!ShiftJisText.TryEncode(text[i], buffer, out int written))
            {
                throw new BarcodeEncodingException(BarcodeEncodingFailure.UnencodableCharacter, i, $"The character at index {i} has no Shift JIS mapping.");
            }

            int kanji = written == 2 ? ShiftJisText.KanjiValueOfCode((buffer[0] << 8) | buffer[1]) : -1;
            int asciiLike = written == 1 ? buffer[0] : -1;
            units.Add(buffer[..written], asciiLike, gs1, kanji, text[i]);
        }

        return units;
    }

    /// <summary>Builds one unit per byte.</summary>
    public static DataUnits FromBytes(ReadOnlySpan<byte> data, bool gs1)
    {
        DataUnits units = new();
        for (int i = 0; i < data.Length; i++)
        {
            units.Add(data.Slice(i, 1), data[i], gs1, -1, '\0');
        }

        return units;
    }

    private void Add(ReadOnlySpan<byte> bytes, int character, bool gs1, int kanji, char kanjiChar)
    {
        foreach (byte b in bytes)
        {
            _bytes.Add(b);
        }

        _byteStart.Add(_bytes.Count);
        _digit.Add(bytes.Length == 1 && QrCharacters.IsDigit(character));
        int percent = QrCharacters.AlphanumericValue('%');
        int first = -1;
        int second = -1;
        if (bytes.Length == 1)
        {
            if (gs1 && character == 0x1D)
            {
                first = percent;
            }
            else if (gs1 && character == '%')
            {
                first = percent;
                second = percent;
            }
            else
            {
                first = QrCharacters.AlphanumericValue(character);
            }
        }

        _alnumFirst.Add(first);
        _alnumSecond.Add(second);
        _kanji.Add(kanji);
        _kanjiChar.Add(kanjiChar);
    }
}
