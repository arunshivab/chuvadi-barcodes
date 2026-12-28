using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>Turns bytes or segments into a finished symbol: headers, data codewords, size, padding, drawing.</summary>
/// <remarks>
/// Header codewords: DM-1 and DM-6 Table A-1. Their order (FNC1, macro or reader programming
/// first; the AIM indicator before its FNC1; then the ECI): CLEANROOM.md, G-9 to G-13.
/// </remarks>
internal static class SymbolComposer
{
    private const byte Separator = 0x1D;
    private const byte ReaderProgramming = 234;
    private const byte Macro05 = 236;
    private const byte Macro06 = 237;

    // Until a source settles where its check codewords start (CLEANROOM.md, G-3), 144 x 144 is refused.
    private const int UnsettledSide = 144;

    private static readonly int LargestCapacity = DataMatrixSize.All[^1].DataCodewords;

    /// <summary>Encodes bytes with the fewest codewords.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="eci">The ECI to write first, or -1.</param>
    /// <param name="options">Options, already validated.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public static DataMatrixSymbol FromBytes(ReadOnlySpan<byte> data, int eci, DataMatrixEncodeOptions options, CancellationToken cancellationToken)
    {
        List<DataMatrixSegment> segments = [];
        if (eci >= 0)
        {
            segments.Add(DataMatrixSegment.Eci(eci));
        }

        // A GS1 separator is a codeword of its own between runs (N-4), so each stretch is planned alone.
        int start = 0;
        while (options.Fnc1 == DataMatrixFnc1Mode.Gs1 && data[start..].IndexOf(Separator) is int length and >= 0)
        {
            AddPlanned(data.Slice(start, length), segments, cancellationToken);
            segments.Add(DataMatrixSegment.Fnc1());
            start += length + 1;
        }

        // Only the last stretch reaches the end of the symbol, so only it has other endings. They save
        // one codeword at most, so they are planned only when that could give a smaller symbol.
        ReadOnlySpan<byte> last = data[start..];
        List<IReadOnlyList<DataMatrixSegment>> layouts = [];
        AddLayout(PlanEnding.Closed, last);
        if (OtherEndingsMayHelp(layouts[0], options))
        {
            foreach (PlanEnding ending in Enum.GetValues<PlanEnding>()[1..])
            {
                AddLayout(ending, last);
            }
        }

        return Compose(layouts, preferFirst: false, options, cancellationToken);

        void AddLayout(PlanEnding ending, ReadOnlySpan<byte> stretch)
        {
            if (EncodationPlanner.Plan(stretch, ending, cancellationToken) is EncodationPlan plan)
            {
                layouts.Add([.. segments, .. SegmentsOf(plan, stretch)]);
            }
        }
    }

    /// <summary>Encodes explicit segments as given. Leftovers, which are characters that don't fill whole triplets or would be misread at the end of the symbol, are refused or go in ASCII, as the options say.</summary>
    public static DataMatrixSymbol FromSegments(IReadOnlyList<DataMatrixSegment> given, DataMatrixEncodeOptions options, CancellationToken cancellationToken)
    {
        bool refuse = options.LeftoverHandling == DataMatrixLeftoverHandling.Throw;
        List<DataMatrixSegment> segments = new(given.Count);
        List<IReadOnlyList<DataMatrixSegment>> layouts = [];
        int lastLeftover = 0;
        for (int i = 0; i < given.Count; i++)
        {
            DataMatrixSegment segment = given[i] ?? throw new ArgumentException($"Segment {i} is null.", "segments");
            Check(segment, i, options);
            bool isLast = i == given.Count - 1;
            int leftover = Leftover(segment, isLast);
            if (leftover == 0)
            {
                segments.Add(segment);
                continue;
            }

            if (isLast)
            {
                // As given, first: at the exact end of a symbol the last segment may need no change.
                layouts.Add([.. segments, segment]);
                lastLeftover = leftover;
            }
            else if (refuse)
            {
                throw LeftoverRefused(segment, i, leftover);
            }

            ReadOnlySpan<byte> bytes = segment.Bytes;
            if (leftover < bytes.Length)
            {
                segments.Add(DataMatrixSegment.FromBytes(segment.Mode, bytes[..^leftover]));
            }

            segments.Add(DataMatrixSegment.FromBytes(DataMatrixSegmentMode.Ascii, bytes[^leftover..]));
        }

        if (!refuse || lastLeftover == 0)
        {
            layouts.Add(segments);
        }
        else if (!AnySizeFits(layouts[0], options) && AnySizeFits(segments, options))
        {
            // Only the leftovers are in the way: in ASCII they would fit.
            throw LeftoverRefused(given[^1], given.Count - 1, lastLeftover);
        }

        return Compose(layouts, preferFirst: true, options, cancellationToken);
    }

    /// <summary>The error for data no allowed size can hold.</summary>
    public static BarcodeEncodingException TooLong() =>
        new(BarcodeEncodingFailure.DataTooLong, -1, "The data does not fit in the largest symbol the options allow.");

    /// <summary>The error for an ECI where the options leave no room for one.</summary>
    public static BarcodeEncodingException EciNotAllowed(int position) =>
        new(BarcodeEncodingFailure.FeatureNotAllowed, position, "An ECI can't be combined with Macro or ReaderProgramming.");

    private static BarcodeEncodingException LeftoverRefused(DataMatrixSegment segment, int index, int count) =>
        new(BarcodeEncodingFailure.InvalidSegmentContent, index, $"The last {count} character(s) of segment {index} can't be finished in {segment.Mode} encodation. Put them in a segment of their own, or set LeftoverHandling to WriteInAscii.");

    private static bool AnySizeFits(IReadOnlyList<DataMatrixSegment> segments, DataMatrixEncodeOptions options)
    {
        ThrowIfFarTooLong(segments);
        DataMatrixCodewordWriter header = new();
        WriteHeader(header, options);
        SymbolLayout layout = new(segments, header.Count);
        return Candidates(options).Any(size => layout.Fit(size.DataCodewords) is not null);
    }

    // Whether a size one codeword too small, or one where a return code would be misread, is tried before the first that fits.
    private static bool OtherEndingsMayHelp(IReadOnlyList<DataMatrixSegment> closed, DataMatrixEncodeOptions options)
    {
        ThrowIfFarTooLong(closed);
        DataMatrixCodewordWriter header = new();
        WriteHeader(header, options);
        SymbolLayout layout = new(closed, header.Count);
        foreach (DataMatrixSize size in DataMatrixSizeSelection.SmallestFirst(Candidates(options)))
        {
            if (layout.Fit(size.DataCodewords) is not null)
            {
                return false;
            }

            if (size.DataCodewords >= layout.ClosedCodewords - 1)
            {
                return true;
            }
        }

        return false;
    }

    private static void AddPlanned(ReadOnlySpan<byte> data, List<DataMatrixSegment> segments, CancellationToken cancellationToken) =>
        segments.AddRange(SegmentsOf(EncodationPlanner.Plan(data, PlanEnding.Closed, cancellationToken)!, data));

    private static List<DataMatrixSegment> SegmentsOf(EncodationPlan plan, ReadOnlySpan<byte> data)
    {
        List<DataMatrixSegment> segments = new(plan.Runs.Count);
        foreach (EncodationRun run in plan.Runs)
        {
            segments.Add(DataMatrixSegment.FromBytes((DataMatrixSegmentMode)run.Encodation, data[run.Start..run.End]));
        }

        return segments;
    }

    private static void Check(DataMatrixSegment segment, int index, DataMatrixEncodeOptions options)
    {
        if (segment.Mode == DataMatrixSegmentMode.Fnc1 && options.Fnc1 != DataMatrixFnc1Mode.Gs1)
        {
            throw new ArgumentException($"Segment {index} is a GS1 separator, which needs Fnc1 = Gs1.", nameof(options));
        }

        if (segment.Mode == DataMatrixSegmentMode.Eci && (options.Macro != DataMatrixMacro.None || options.ReaderProgramming))
        {
            throw EciNotAllowed(index);
        }

        if (options.Fnc1 == DataMatrixFnc1Mode.Gs1 && segment.Bytes.Contains(Separator))
        {
            throw new BarcodeEncodingException(BarcodeEncodingFailure.InvalidSegmentContent, index, $"Segment {index} holds U+001D. With Fnc1 = Gs1, write separators as DataMatrixSegment.Fnc1().");
        }
    }

    // How many characters at the end keep the segment from being written closed.
    private static int Leftover(DataMatrixSegment segment, bool isLast)
    {
        ReadOnlySpan<byte> bytes = segment.Bytes;
        if (segment.Mode == DataMatrixSegmentMode.Edifact)
        {
            // One character and the return code take two codewords, which a reader takes for ASCII when they are the last two.
            return isLast && bytes.Length % 4 == 1 ? 1 : 0;
        }

        if (SymbolLayout.SetOf(segment.Mode) is not TripletSet set)
        {
            return 0;
        }

        int values = 0;
        int whole = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            values += TripletValues.Count(set, bytes[i]);
            whole = values % 3 == 0 ? i + 1 : whole;
        }

        return bytes.Length - whole;
    }

    // In the smallest size that any layout fits: the first layout that fits, or the one of fewest
    // codewords, the first of equals. Explicit segments want the first, which is closest to what was given.
    private static DataMatrixSymbol Compose(List<IReadOnlyList<DataMatrixSegment>> layouts, bool preferFirst, DataMatrixEncodeOptions options, CancellationToken cancellationToken)
    {
        DataMatrixCodewordWriter writer = new();
        WriteHeader(writer, options);
        List<SymbolLayout> measured = new(layouts.Count);
        foreach (IReadOnlyList<DataMatrixSegment> segments in layouts)
        {
            ThrowIfFarTooLong(segments);
            measured.Add(new SymbolLayout(segments, writer.Count));
        }

        foreach (DataMatrixSize size in DataMatrixSizeSelection.SmallestFirst(Candidates(options)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            int chosen = -1;
            (int Open, int Codewords) best = (SymbolLayout.NoneOpen, int.MaxValue);
            for (int i = 0; i < measured.Count; i++)
            {
                if ((chosen < 0 || !preferFirst) && measured[i].Fit(size.DataCodewords) is (int, int) fit && fit.Codewords < best.Codewords)
                {
                    (chosen, best) = (i, fit);
                }
            }

            if (chosen < 0)
            {
                continue;
            }

            if (size.Rows == UnsettledSide)
            {
                throw new BarcodeEncodingException(BarcodeEncodingFailure.FeatureNotAllowed, -1, "The 144x144 size, which this data needs or the options ask for, is not offered yet.");
            }

            measured[chosen].Write(writer, best.Open);
            writer.Pad(size.DataCodewords);
            return new DataMatrixSymbol(DataMatrixAssembler.Build(writer.ToArray(), size), size, options, Array.AsReadOnly([.. measured[chosen].Segments]));
        }

        throw TooLong();
    }

    // Before anything is written: every byte costs at least half a codeword, and one in Base 256.
    private static void ThrowIfFarTooLong(IReadOnlyList<DataMatrixSegment> segments)
    {
        long halves = 0;
        foreach (DataMatrixSegment segment in segments)
        {
            halves += segment.Bytes.Length * (segment.Mode == DataMatrixSegmentMode.Base256 ? 2L : 1L);
            if (halves > 2 * LargestCapacity)
            {
                throw TooLong();
            }
        }
    }

    private static void WriteHeader(DataMatrixCodewordWriter writer, DataMatrixEncodeOptions options)
    {
        if (options.ReaderProgramming)
        {
            writer.WriteFunction(ReaderProgramming);
        }
        else if (options.Macro != DataMatrixMacro.None)
        {
            writer.WriteFunction(options.Macro == DataMatrixMacro.Macro05 ? Macro05 : Macro06);
        }
        else if (options.Fnc1 != DataMatrixFnc1Mode.None)
        {
            if (options.Fnc1 == DataMatrixFnc1Mode.Aim)
            {
                // One letter or one digit pair: one ASCII codeword.
                writer.WriteAscii(System.Text.Encoding.ASCII.GetBytes(options.AimApplicationIndicator!));
            }

            writer.WriteFnc1();
        }
    }

    private static IEnumerable<DataMatrixSize> Candidates(DataMatrixEncodeOptions options)
    {
        if (options.Size is not null)
        {
            yield return options.Size;
            yield break;
        }

        foreach (DataMatrixSize size in DataMatrixSize.All)
        {
            bool shapeAllowed = options.Shape == DataMatrixShape.Any || size.IsSquare == (options.Shape == DataMatrixShape.Square);
            if (shapeAllowed && size.DataCodewords >= (options.MinSize?.DataCodewords ?? 0) && size.DataCodewords <= (options.MaxSize?.DataCodewords ?? int.MaxValue))
            {
                yield return size;
            }
        }
    }
}
