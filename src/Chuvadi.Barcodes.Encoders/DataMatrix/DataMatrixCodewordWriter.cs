using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>Writes data codewords. Every run starts in ASCII encodation and, unless it is left open at the end of the symbol, returns to it.</summary>
/// <remarks>
/// Sources: DM-1 ("Data encoding", "Text modes", "Base 256 mode"), DM-6 (Table A-1), DM-2 (7.2.3 to
/// 7.2.5) and DM-3 (5.2.5 to 5.2.7); settled by decoders: ECI numbers above 126, the EDIFACT return
/// code and the open Base 256 field (CLEANROOM.md, G-15, G-17, G-18).
/// </remarks>
internal sealed class DataMatrixCodewordWriter
{
    private const byte PadCodeword = 129;
    private const byte FirstDigitPair = 130;
    private const byte LatchBase256 = 231;
    private const byte Fnc1 = 232;
    private const byte HighBitNext = 235;
    private const byte LatchEdifact = 240;
    private const byte EciMarker = 241;
    private const byte Unlatch = 254;
    private const int EciBase = 254;
    private const int FirstTwoCodewordEci = 127;
    private const int FirstThreeCodewordEci = 16_383;
    private const int ReturnFromEdifact = 31;
    private const int LongestShortField = 249;

    // The largest two-codeword length whose first codeword, before masking, is at most 255.
    private const int LongestField = 1749;

    private readonly List<byte> _codewords = [];

    /// <summary>Gets the number of codewords written.</summary>
    public int Count => _codewords.Count;

    /// <summary>Returns a copy of the codewords.</summary>
    public byte[] ToArray() => [.. _codewords];

    /// <summary>Writes bytes in ASCII encodation; two digits in a row share a codeword.</summary>
    public void WriteAscii(ReadOnlySpan<byte> data)
    {
        for (int i = 0; i < data.Length; i++)
        {
            byte value = data[i];
            if (IsDigit(value) && i + 1 < data.Length && IsDigit(data[i + 1]))
            {
                i++;
                _codewords.Add((byte)(FirstDigitPair + ((value - '0') * 10) + (data[i] - '0')));
                continue;
            }

            if (value >= 0x80)
            {
                _codewords.Add(HighBitNext);
                value -= 0x80;
            }

            _codewords.Add((byte)(value + 1));
        }
    }

    /// <summary>Writes a C40, Text or X12 run: latch, triplets, unlatch.</summary>
    /// <param name="set">The set.</param>
    /// <param name="data">The bytes. Their values must fill whole triplets.</param>
    /// <param name="open"><see langword="true"/> for a run that reaches the end of the symbol: no unlatch, and in C40 and Text two values left over are filled up with a shift.</param>
    /// <exception cref="ArgumentException">The set can't hold a byte, or the values don't fill the triplets.</exception>
    public void WriteTriplets(TripletSet set, ReadOnlySpan<byte> data, bool open = false)
    {
        List<byte> values = new(data.Length * 2);
        for (int i = 0; i < data.Length; i++)
        {
            if (!TripletValues.TryAppend(set, data[i], values))
            {
                throw new ArgumentException($"The byte at index {i} is not in the {set} set.", nameof(data));
            }
        }

        if (open && set != TripletSet.X12 && values.Count % 3 == 2)
        {
            values.Add(0);
        }

        if (values.Count == 0 || values.Count % 3 != 0)
        {
            throw new ArgumentException("The values must fill one or more whole triplets.", nameof(data));
        }

        _codewords.Add(set switch
        {
            TripletSet.C40 => (byte)230,
            TripletSet.Text => (byte)239,
            _ => (byte)238,
        });
        for (int i = 0; i < values.Count; i += 3)
        {
            int packed = (values[i] * 1600) + (values[i + 1] * 40) + values[i + 2] + 1;
            _codewords.Add((byte)(packed >> 8));
            _codewords.Add((byte)packed);
        }

        if (!open)
        {
            _codewords.Add(Unlatch);
        }
    }

    /// <summary>Writes an EDIFACT run: latch, groups of four 6-bit values in three codewords, and the return to ASCII, which takes only the codewords it needs.</summary>
    /// <param name="data">The characters.</param>
    /// <param name="open"><see langword="true"/> when at most two codewords of the symbol are left after the last group: the reader is then back in ASCII by itself. Needs whole groups.</param>
    /// <exception cref="ArgumentException">There are no characters, one is outside 32 to 94, or an open run has part of a group.</exception>
    public void WriteEdifact(ReadOnlySpan<byte> data, bool open = false)
    {
        int outside = data.IndexOfAnyExceptInRange((byte)' ', (byte)'^');
        if (data.IsEmpty || outside >= 0 || (open && data.Length % 4 != 0))
        {
            throw new ArgumentException("An EDIFACT run needs characters 32 to 94, and whole groups when it stays open.", nameof(data));
        }

        _codewords.Add(LatchEdifact);
        int count = open ? data.Length : data.Length + 1;
        for (int i = 0; i < count; i += 4)
        {
            // 32–63 keep their value and 64–94 become 0–30: the low six bits in both cases.
            int group = 0;
            for (int place = i; place < i + 4; place++)
            {
                int value = place < data.Length ? data[place] & 0x3F : place == data.Length ? ReturnFromEdifact : 0;
                group = (group << 6) | value;
            }

            int needed = Math.Min(count - i, 3);
            for (int part = 0; part < needed; part++)
            {
                _codewords.Add((byte)(group >> (16 - (8 * part))));
            }
        }
    }

    /// <summary>Writes bytes in one encodation.</summary>
    /// <param name="encodation">The encodation.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="open">Leaves out what marks the end of the run. <see cref="SymbolLayout"/> decides when that is allowed.</param>
    /// <exception cref="ArgumentException">The encodation can't hold these bytes as one run.</exception>
    public void WriteRun(Encodation encodation, ReadOnlySpan<byte> data, bool open = false)
    {
        switch (encodation)
        {
            case Encodation.C40:
                WriteTriplets(TripletSet.C40, data, open);
                break;
            case Encodation.Text:
                WriteTriplets(TripletSet.Text, data, open);
                break;
            case Encodation.X12:
                WriteTriplets(TripletSet.X12, data, open);
                break;
            case Encodation.Edifact:
                WriteEdifact(data, open);
                break;
            case Encodation.Base256:
                WriteBase256(data, open);
                break;
            default:
                WriteAscii(data);
                break;
        }
    }

    /// <summary>Writes a codeword that has a meaning of its own.</summary>
    public void WriteFunction(byte codeword) => _codewords.Add(codeword);

    /// <summary>Writes FNC1.</summary>
    public void WriteFnc1() => _codewords.Add(Fnc1);

    /// <summary>Writes a Base 256 field with its length.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="open"><see langword="true"/> for a field that fills the symbol to its end: its length is then written as 0.</param>
    /// <exception cref="ArgumentException">The field is empty or too long.</exception>
    public void WriteBase256(ReadOnlySpan<byte> data, bool open = false)
    {
        if (data.IsEmpty || data.Length > LongestField)
        {
            throw new ArgumentException($"A Base 256 field holds 1 to {LongestField} bytes.", nameof(data));
        }

        _codewords.Add(LatchBase256);
        if (open)
        {
            AddMasked(0);
        }
        else if (data.Length <= LongestShortField)
        {
            AddMasked((byte)data.Length);
        }
        else
        {
            AddMasked((byte)((data.Length / 250) + 249));
            AddMasked((byte)(data.Length % 250));
        }

        foreach (byte value in data)
        {
            AddMasked(value);
        }
    }

    /// <summary>Writes an ECI marker and its number in one, two or three codewords (CLEANROOM.md, G-15).</summary>
    /// <param name="assignment">The number, 0 to 999999.</param>
    public void WriteEci(int assignment)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(assignment);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(assignment, 999_999);
        _codewords.Add(EciMarker);
        if (assignment < FirstTwoCodewordEci)
        {
            _codewords.Add((byte)(assignment + 1));
        }
        else if (assignment < FirstThreeCodewordEci)
        {
            (int high, int low) = Math.DivRem(assignment - FirstTwoCodewordEci, EciBase);
            _codewords.Add((byte)(128 + high));
            _codewords.Add((byte)(1 + low));
        }
        else
        {
            (int rest, int low) = Math.DivRem(assignment - FirstThreeCodewordEci, EciBase);
            (int high, int middle) = Math.DivRem(rest, EciBase);
            _codewords.Add((byte)(192 + high));
            _codewords.Add((byte)(1 + middle));
            _codewords.Add((byte)(1 + low));
        }
    }

    /// <summary>Fills up to <paramref name="capacity"/> codewords: a plain pad, then pads masked by position.</summary>
    /// <remarks>The masking is derived from DM-1's worked example (CLEANROOM.md, T-14).</remarks>
    public void Pad(int capacity)
    {
        if (_codewords.Count < capacity)
        {
            _codewords.Add(PadCodeword);
        }

        while (_codewords.Count < capacity)
        {
            int masked = PadCodeword + PositionMask(253);
            _codewords.Add((byte)(masked > 254 ? masked - 254 : masked));
        }
    }

    private void AddMasked(byte value) => _codewords.Add((byte)(value + PositionMask(255)));

    // DM-1's R(n) for the codeword about to be written, whose position counts from 1.
    private int PositionMask(int modulus) => (149 * (_codewords.Count + 1) % modulus) + 1;

    private static bool IsDigit(byte value) => value is >= (byte)'0' and <= (byte)'9';
}
