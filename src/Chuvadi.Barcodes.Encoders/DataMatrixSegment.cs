using System;
using System.Text;
using Chuvadi.Barcodes.Encoders.DataMatrix;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>One explicit data segment of a Data Matrix symbol. Immutable: content is copied when the segment is created.</summary>
/// <remarks>In a segment's text, each character U+0000 to U+00FF stands for the byte of the same value.</remarks>
public sealed class DataMatrixSegment
{
    private readonly byte[] _bytes;

    private DataMatrixSegment(DataMatrixSegmentMode mode, string? text, byte[] bytes, int eciAssignment)
    {
        Mode = mode;
        Text = text;
        _bytes = bytes;
        EciAssignment = eciAssignment;
    }

    /// <summary>Gets the segment kind.</summary>
    public DataMatrixSegmentMode Mode { get; }

    /// <summary>Gets the characters of an ASCII, C40, Text, X12 or EDIFACT segment; <see langword="null"/> for other kinds.</summary>
    public string? Text { get; }

    /// <summary>Gets the bytes of a Base 256 segment (a read-only view of the segment's own copy); empty for other kinds.</summary>
    public ReadOnlyMemory<byte> Data => Mode == DataMatrixSegmentMode.Base256 ? _bytes : ReadOnlyMemory<byte>.Empty;

    /// <summary>Gets the ECI assignment number of an ECI segment; -1 for other kinds.</summary>
    public int EciAssignment { get; }

    /// <summary>Gets the bytes the segment carries, whatever its kind (internal).</summary>
    internal ReadOnlySpan<byte> Bytes => _bytes;

    /// <summary>Creates a segment in ASCII encodation. The name is the encodation's, not a character range: 128 to 255 are allowed and take two codewords each. Two digits in a row share one codeword.</summary>
    /// <param name="text">One or more characters U+0000 to U+00FF.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static DataMatrixSegment AsciiMode(string text) => FromText(DataMatrixSegmentMode.Ascii, text);

    /// <summary>Creates a segment in C40 encodation.</summary>
    /// <param name="text">One or more characters U+0000 to U+00FF. Upper-case letters, digits and space are the shortest.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static DataMatrixSegment C40Mode(string text) => FromText(DataMatrixSegmentMode.C40, text);

    /// <summary>Creates a segment in Text encodation.</summary>
    /// <param name="text">One or more characters U+0000 to U+00FF. Lower-case letters, digits and space are the shortest.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static DataMatrixSegment TextMode(string text) => FromText(DataMatrixSegmentMode.Text, text);

    /// <summary>Creates a segment in ANSI X12 encodation.</summary>
    /// <param name="text">One or more characters from A–Z, 0–9, space, <c>*</c>, <c>&gt;</c> and carriage return.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static DataMatrixSegment X12Mode(string text) => FromText(DataMatrixSegmentMode.X12, text);

    /// <summary>Creates a segment in EDIFACT encodation.</summary>
    /// <param name="text">One or more characters U+0020 (space) to U+005E (<c>^</c>).</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or holds another character.</exception>
    public static DataMatrixSegment EdifactMode(string text) => FromText(DataMatrixSegmentMode.Edifact, text);

    /// <summary>Creates a segment in Base 256 encodation from a copy of <paramref name="data"/>.</summary>
    /// <param name="data">One or more bytes.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentException"><paramref name="data"/> is empty.</exception>
    public static DataMatrixSegment Base256Mode(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            throw new ArgumentException("A segment must not be empty.", nameof(data));
        }

        return new DataMatrixSegment(DataMatrixSegmentMode.Base256, null, data.ToArray(), -1);
    }

    /// <summary>Creates an ECI segment.</summary>
    /// <param name="assignment">The ECI assignment number, 0 to 999999.</param>
    /// <returns>The segment.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="assignment"/> is out of range.</exception>
    public static DataMatrixSegment Eci(int assignment)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(assignment);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(assignment, 999_999);
        return new DataMatrixSegment(DataMatrixSegmentMode.Eci, null, [], assignment);
    }

    /// <summary>Creates a GS1 separator, for use between element strings when <see cref="DataMatrixEncodeOptions.Fnc1"/> is <see cref="DataMatrixFnc1Mode.Gs1"/>.</summary>
    /// <returns>The segment.</returns>
    public static DataMatrixSegment Fnc1() => new(DataMatrixSegmentMode.Fnc1, null, [], -1);

    /// <summary>Creates a segment from bytes the encoder already checked.</summary>
    internal static DataMatrixSegment FromBytes(DataMatrixSegmentMode mode, ReadOnlySpan<byte> bytes) =>
        new(mode, mode == DataMatrixSegmentMode.Base256 ? null : Encoding.Latin1.GetString(bytes), bytes.ToArray(), -1);

    private static DataMatrixSegment FromText(DataMatrixSegmentMode mode, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            throw new ArgumentException("A segment must not be empty.", nameof(text));
        }

        byte[] bytes = new byte[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            if (!Holds(mode, text[i]))
            {
                throw new ArgumentException($"The character at index {i} is not in the {mode} encodation's set.", nameof(text));
            }

            bytes[i] = (byte)text[i];
        }

        return new DataMatrixSegment(mode, text, bytes, -1);
    }

    private static bool Holds(DataMatrixSegmentMode mode, char character) => mode switch
    {
        DataMatrixSegmentMode.X12 => character <= 0xFF && TripletValues.Count(TripletSet.X12, (byte)character) > 0,
        DataMatrixSegmentMode.Edifact => character is >= ' ' and <= '^',
        _ => character <= 0xFF,
    };
}
