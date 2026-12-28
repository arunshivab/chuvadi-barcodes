using System;
using System.Collections.Generic;
using Chuvadi.Barcodes.Encoders.DataMatrix;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>
/// Decides, without the planner or <see cref="SymbolLayout"/>, whether data can go into a given
/// number of codewords: it writes candidate streams, pads them, and keeps those that
/// <see cref="DataMatrixStreamReader"/> reads back to the same bytes.
/// </summary>
internal static class EndingSearch
{
    private static readonly Encodation[] Encodations = Enum.GetValues<Encodation>();

    /// <summary>Tries every split into runs, with the last run, or the last before ASCII, closed or open.</summary>
    public static bool Fits(byte[] data, int header, int capacity) => TryFrom(data, 0, [], header, header, capacity);

    private static bool TryFrom(byte[] data, int start, List<(Encodation Encodation, int Start, int End)> runs, int spent, int header, int capacity)
    {
        if (start == data.Length)
        {
            return Works(data, runs, -1, header, capacity)
                || (runs.Count > 0 && Works(data, runs, runs.Count - 1, header, capacity))
                || (runs.Count > 1 && runs[^1].Encodation == Encodation.Ascii && Works(data, runs, runs.Count - 2, header, capacity));
        }

        // A run that can't be closed, or not within the capacity, is followed by ASCII to the end or by nothing.
        bool onlyAscii = spent > capacity;
        foreach (Encodation encodation in Encodations)
        {
            if (onlyAscii && (encodation != Encodation.Ascii || runs[^1].Encodation == Encodation.Ascii))
            {
                continue;
            }

            if (runs.Count > 0 && encodation == Encodation.Ascii && runs[^1].Encodation == Encodation.Ascii)
            {
                continue;
            }

            for (int end = onlyAscii ? data.Length : start + 1; end <= data.Length; end++)
            {
                runs.Add((encodation, start, end));
                bool found = TryFrom(data, end, runs, spent + ClosedCost(encodation, data.AsSpan(start, end - start), capacity), header, capacity);
                runs.RemoveAt(runs.Count - 1);
                if (found)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int ClosedCost(Encodation encodation, ReadOnlySpan<byte> data, int capacity)
    {
        DataMatrixCodewordWriter writer = new();
        try
        {
            writer.WriteRun(encodation, data);
            return writer.Count;
        }
        catch (ArgumentException)
        {
            return capacity + 1;
        }
    }

    private static bool Works(byte[] data, List<(Encodation Encodation, int Start, int End)> runs, int open, int header, int capacity)
    {
        // The reader is more generous than DM-2 7.2.5.3 d), which allows one character of one value here.
        if (open >= 0 && open == runs.Count - 2 && runs[open].Encodation is Encodation.C40 or Encodation.Text
            && (runs[^1].End - runs[^1].Start != 1 || TripletValues.Count(runs[open].Encodation == Encodation.C40 ? TripletSet.C40 : TripletSet.Text, data[^1]) != 1))
        {
            return false;
        }

        DataMatrixCodewordWriter writer = new();
        for (int i = 0; i < header; i++)
        {
            writer.WriteAscii("!"u8);
        }

        try
        {
            for (int i = 0; i < runs.Count; i++)
            {
                writer.WriteRun(runs[i].Encodation, data.AsSpan(runs[i].Start, runs[i].End - runs[i].Start), i == open);
            }
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (writer.Count > capacity)
        {
            return false;
        }

        writer.Pad(capacity);
        return DataMatrixStreamReader.Read(writer.ToArray()) is byte[] read && read.AsSpan(header).SequenceEqual(data);
    }
}
