using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>A list of segments, and how it can meet the end of a symbol.</summary>
/// <remarks>
/// Rules: DM-2 7.2.5.3 a) to d) for C40 and Text, DM-3 5.2.7.2 for X12, and the decoder-settled
/// G-17 and G-18 for EDIFACT and Base 256 (CLEANROOM.md). A run left open saves codewords, but only
/// at the end of the symbol; and an EDIFACT return code must not stand where a reader is already
/// back in ASCII, because it would be read as data.
/// </remarks>
internal sealed class SymbolLayout
{
    /// <summary>The index that stands for "every segment is closed".</summary>
    public const int NoneOpen = -1;

    // After an EDIFACT group with this many codewords left or fewer, the reader is in ASCII.
    private const int EdifactRemainder = 2;

    private readonly int[] _ends;
    private readonly bool[] _whole;

    /// <summary>Creates the layout.</summary>
    /// <param name="segments">The segments.</param>
    /// <param name="header">The codewords before the first segment.</param>
    public SymbolLayout(IReadOnlyList<DataMatrixSegment> segments, int header)
    {
        Segments = segments;
        _ends = new int[segments.Count + 1];
        _whole = new bool[segments.Count];
        _ends[0] = header;
        for (int i = 0; i < segments.Count; i++)
        {
            _whole[i] = ValuesLeft(segments[i]) == 0;

            // Only the last segment may hold part of a triplet; it is then never written closed.
            _ends[i + 1] = _ends[i] + (_whole[i] ? Cost(segments[i], false) : 0);
        }
    }

    /// <summary>Gets the segments.</summary>
    public IReadOnlyList<DataMatrixSegment> Segments { get; }

    /// <summary>Gets the codewords up to the end of the data with every segment closed.</summary>
    public int ClosedCodewords => _ends[^1];

    /// <summary>Finds the shortest way to write the segments into a symbol; a tie goes to closing them all.</summary>
    /// <param name="capacity">The data codewords of the symbol.</param>
    /// <returns>The segment to leave open, or <see cref="NoneOpen"/>, and the codewords used; <see langword="null"/> when they don't fit.</returns>
    public (int Open, int Codewords)? Fit(int capacity)
    {
        int count = Segments.Count;
        int partial = Array.IndexOf(_whole, false);
        (int Open, int Codewords)? best = partial < 0 && _ends[count] <= capacity && !IsMisread(count, capacity)
            ? (NoneOpen, _ends[count])
            : null;

        // An open run is followed by two codewords of ASCII at most, so by two segments at most.
        // The last check is a guard that can't fire today: an open run takes three codewords or more, and
        // a return code before it one, so that return code is never among the last two (D-1157, N-1).
        for (int open = count - 1; open >= Math.Max(0, count - 1 - EdifactRemainder); open--)
        {
            if ((partial < 0 || partial == open)
                && OpenEnd(open, capacity) is int end
                && (best is null || end < best.Value.Codewords)
                && !IsMisread(open, capacity))
            {
                best = (open, end);
            }
        }

        return best;
    }

    /// <summary>Writes the segments.</summary>
    /// <param name="writer">The writer, which already holds the header.</param>
    /// <param name="open">The segment to leave open, from <see cref="Fit"/>.</param>
    public void Write(DataMatrixCodewordWriter writer, int open)
    {
        for (int i = 0; i < Segments.Count; i++)
        {
            Write(writer, Segments[i], i == open);
        }
    }

    /// <summary>Returns the values past the last whole triplet of a C40, Text or X12 segment; 0 for other segments.</summary>
    public static int ValuesLeft(DataMatrixSegment segment)
    {
        int values = 0;
        if (SetOf(segment.Mode) is TripletSet set)
        {
            foreach (byte value in segment.Bytes)
            {
                values += TripletValues.Count(set, value);
            }
        }

        return values % 3;
    }

    /// <summary>Returns the triplet set of a mode, or <see langword="null"/> for a mode without triplets.</summary>
    public static TripletSet? SetOf(DataMatrixSegmentMode mode) => mode switch
    {
        DataMatrixSegmentMode.C40 => TripletSet.C40,
        DataMatrixSegmentMode.Text => TripletSet.Text,
        DataMatrixSegmentMode.X12 => TripletSet.X12,
        _ => null,
    };

    // Where the data ends when a segment is left open, or null when it can't be.
    private int? OpenEnd(int open, int capacity)
    {
        DataMatrixSegment segment = Segments[open];
        int tail = _ends[^1] - _ends[open + 1];
        for (int i = open + 1; i < Segments.Count; i++)
        {
            if (Segments[i].Mode is not (DataMatrixSegmentMode.Ascii or DataMatrixSegmentMode.Fnc1))
            {
                return null;
            }
        }

        if (segment.Mode == DataMatrixSegmentMode.Edifact)
        {
            int group = _ends[open] + 1 + (segment.Bytes.Length / 4 * 3);
            bool fits = segment.Bytes.Length % 4 == 0 && group + tail <= capacity && capacity - group <= EdifactRemainder;
            return fits ? group + tail : null;
        }

        bool canStayOpen = SetOf(segment.Mode) is TripletSet set
            ? TripletsCanStayOpen(set, open, tail)
            : segment.Mode == DataMatrixSegmentMode.Base256 && tail == 0;
        if (!canStayOpen)
        {
            return null;
        }

        int end = _ends[open] + Cost(segment, true) + tail;
        return end == capacity ? end : null;
    }

    private bool TripletsCanStayOpen(TripletSet set, int open, int tail)
    {
        int left = ValuesLeft(Segments[open]);
        if (tail == 0)
        {
            return left == 0 || (left == 2 && set != TripletSet.X12);
        }

        // One codeword of ASCII: a character of one value in C40 and Text, anything in X12.
        DataMatrixSegment last = Segments[^1];
        return left == 0 && tail == 1 && last.Mode == DataMatrixSegmentMode.Ascii
            && (set == TripletSet.X12 || (last.Bytes.Length == 1 && TripletValues.Count(set, last.Bytes[0]) == 1));
    }

    // Whether the return code of one of the first segments would stand in the last two codewords.
    private bool IsMisread(int count, int capacity)
    {
        for (int i = 0; i < count; i++)
        {
            if (Segments[i].Mode == DataMatrixSegmentMode.Edifact)
            {
                int group = _ends[i] + 1 + (Segments[i].Bytes.Length / 4 * 3);
                if (capacity - group <= EdifactRemainder)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int Cost(DataMatrixSegment segment, bool open)
    {
        DataMatrixCodewordWriter writer = new();
        Write(writer, segment, open);
        return writer.Count;
    }

    private static void Write(DataMatrixCodewordWriter writer, DataMatrixSegment segment, bool open)
    {
        switch (segment.Mode)
        {
            case DataMatrixSegmentMode.Eci:
                writer.WriteEci(segment.EciAssignment);
                break;
            case DataMatrixSegmentMode.Fnc1:
                writer.WriteFnc1();
                break;
            default:
                writer.WriteRun((Encodation)segment.Mode, segment.Bytes, open);
                break;
        }
    }
}
