using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Header bits (mode indicator + count field) for opening a run in each mode; -1 = mode not allowed.</summary>
/// <param name="Numeric">Header bits to open a numeric run, or -1.</param>
/// <param name="Alphanumeric">Header bits to open an alphanumeric run, or -1.</param>
/// <param name="Byte">Header bits to open a byte run, or -1.</param>
/// <param name="Kanji">Header bits to open a Kanji run, or -1.</param>
internal readonly record struct SegmentCosts(int Numeric, int Alphanumeric, int Byte, int Kanji);

/// <summary>A run of units in one mode, chosen by <see cref="Segmenter"/>.</summary>
internal readonly record struct UnitRun(QrSegmentMode Mode, int Start, int End);

/// <summary>
/// Shortest-bit-length segmentation of <see cref="DataUnits"/> into numeric, alphanumeric,
/// byte and Kanji runs.
/// </summary>
/// <remarks>
/// Derived here (TRACE: "segmentation"): a dynamic programme over unit positions whose state is
/// the current mode plus the position inside that mode's packing group (numeric packs 3 digits
/// in 10 bits, so its states cost 4, 3 and 3 bits; alphanumeric packs 2 characters in 11 bits,
/// costing 6 then 5). Starting a run costs the mode indicator plus the character-count field.
/// Every state carries the exact bit count, so the minimum is exact, not an estimate.
/// </remarks>
internal static class Segmenter
{
    // States: 0..2 numeric phase, 3..4 alphanumeric phase, 5 byte, 6 Kanji.
    private const int StateCount = 7;
    private const int Unreachable = int.MaxValue / 2;

    /// <summary>Bits per mode indicator in QR Code Model 2.</summary>
    public const int ModeIndicatorBits = 4;

    /// <summary>Returns the character-count field width for a mode in a version band (0: v1–9, 1: v10–26, 2: v27–40).</summary>
    public static int CountBits(QrSegmentMode mode, int band) => mode switch
    {
        QrSegmentMode.Numeric => 10 + (2 * band),
        QrSegmentMode.Alphanumeric => 9 + (2 * band),
        QrSegmentMode.Byte => band == 0 ? 8 : 16,
        _ => 8 + (2 * band),
    };

    /// <summary>Returns the version band of a QR version.</summary>
    public static int BandOf(int version) => version <= 9 ? 0 : (version <= 26 ? 1 : 2);

    /// <summary>Finds the shortest QR Code Model 2 segmentation for a version band.</summary>
    public static (List<UnitRun> Runs, int Bits) Plan(DataUnits units, int band, bool allowKanji) =>
        Plan(units, new SegmentCosts(
            ModeIndicatorBits + CountBits(QrSegmentMode.Numeric, band),
            ModeIndicatorBits + CountBits(QrSegmentMode.Alphanumeric, band),
            ModeIndicatorBits + CountBits(QrSegmentMode.Byte, band),
            allowKanji ? ModeIndicatorBits + CountBits(QrSegmentMode.Kanji, band) : -1));

    /// <summary>Finds the shortest segmentation and its length in bits (run headers included, other headers not). A negative header cost means the mode is not allowed.</summary>
    /// <remarks>
    /// Ties (several segmentations of the same length) are broken from the end backwards:
    /// the last unit's mode is preferred in the order numeric, alphanumeric, byte, Kanji; then,
    /// walking back, staying in the same mode is preferred to starting a run, and a run's
    /// predecessor mode again follows that order. This reproduces Zint's choice on every tied
    /// case seen (TRACE U-1, inferred from oracle output).
    /// </remarks>
    public static (List<UnitRun> Runs, int Bits) Plan(DataUnits units, SegmentCosts costs)
    {
        int n = units.Count;
        List<UnitRun> runs = [];
        if (n == 0)
        {
            return (runs, 0);
        }

        long[] cost = new long[(n + 1) * StateCount];
        Array.Fill(cost, LongUnreachable);
        Span<Transition> moves = stackalloc Transition[MaxTransitions];
        for (int i = 0; i < n; i++)
        {
            for (int p = i == 0 ? Start : 0; p < StateCount; p++)
            {
                long here = p == Start ? 0 : cost[(i * StateCount) + p];
                if (here >= LongUnreachable)
                {
                    continue;
                }

                int count = Transitions(units, costs, i, p, moves);
                for (int k = 0; k < count; k++)
                {
                    int target = ((i + 1) * StateCount) + moves[k].State;
                    cost[target] = Math.Min(cost[target], here + Key(moves[k]));
                }
            }
        }

        long best = LongUnreachable;
        for (int s = 0; s < StateCount; s++)
        {
            best = Math.Min(best, cost[(n * StateCount) + s]);
        }

        if (best >= LongUnreachable)
        {
            return (runs, Unreachable);
        }

        // Current set of candidate states (bit mask over the 7 states), all of one mode.
        int current = 0;
        for (int s = 0; s < StateCount; s++)
        {
            if (cost[(n * StateCount) + s] == best)
            {
                current |= 1 << s;
            }
        }

        current = KeepFirstMode(current);
        int end = n;
        for (int i = n - 1; i >= 0; i--)
        {
            int continuing = 0;
            int opening = 0;
            bool fromStart = false;
            for (int p = i == 0 ? Start : 0; p < StateCount; p++)
            {
                long here = p == Start ? 0 : cost[(i * StateCount) + p];
                if (here >= LongUnreachable)
                {
                    continue;
                }

                int count = Transitions(units, costs, i, p, moves);
                for (int k = 0; k < count; k++)
                {
                    Transition move = moves[k];
                    if ((current & (1 << move.State)) == 0 || here + Key(move) != cost[((i + 1) * StateCount) + move.State])
                    {
                        continue;
                    }

                    if (p == Start)
                    {
                        fromStart = true;
                    }
                    else if (move.Opens)
                    {
                        opening |= 1 << p;
                    }
                    else
                    {
                        continuing |= 1 << p;
                    }
                }
            }

            if (continuing != 0)
            {
                current = continuing;
                continue;
            }

            runs.Add(new UnitRun(ModeOf(LowestState(current)), i, end));
            end = i;
            if (fromStart)
            {
                break;
            }

            current = KeepFirstMode(opening);
        }

        runs.Reverse();
        return (runs, (int)best);
    }

    private const int Start = -1;

    private const long LongUnreachable = long.MaxValue / 4;

    private static long Key(Transition move) => move.Bits;
    private const int MaxTransitions = 8;

    private readonly record struct Transition(int State, int Bits, bool Opens);

    /// <summary>Lists the moves from state <paramref name="from"/> (or <see cref="Start"/>) that consume unit <paramref name="i"/>.</summary>
    private static int Transitions(DataUnits units, SegmentCosts costs, int i, int from, Span<Transition> moves)
    {
        int count = 0;
        bool digit = costs.Numeric >= 0 && units.IsDigit(i);
        int alnum = costs.Alphanumeric >= 0 ? units.AlphanumericLength(i) : 0;
        bool bytes = costs.Byte >= 0;
        bool kanji = costs.Kanji >= 0 && units.KanjiValue(i) >= 0;
        int byteBits = 8 * units.ByteLength(i);

        // Continuations.
        if (from >= 0 && from <= 2 && digit)
        {
            moves[count++] = new Transition((from + 1) % 3, from == 0 ? 4 : 3, false);
        }
        else if (from >= 3 && from <= 4 && alnum > 0)
        {
            (int phase, int bits) = AlphanumericStep(from - 3, alnum);
            moves[count++] = new Transition(3 + phase, bits, false);
        }
        else if (from == 5 && bytes)
        {
            moves[count++] = new Transition(5, byteBits, false);
        }
        else if (from == 6 && kanji)
        {
            moves[count++] = new Transition(6, 13, false);
        }

        // New runs.
        if (digit)
        {
            moves[count++] = new Transition(1, costs.Numeric + 4, true);
        }

        if (alnum > 0)
        {
            (int phase, int bits) = AlphanumericStep(0, alnum);
            moves[count++] = new Transition(3 + phase, costs.Alphanumeric + bits, true);
        }

        if (bytes)
        {
            moves[count++] = new Transition(5, costs.Byte + byteBits, true);
        }

        if (kanji)
        {
            moves[count++] = new Transition(6, costs.Kanji + 13, true);
        }

        return count;
    }

    /// <summary>Keeps only the states of the first mode present, in the order numeric, alphanumeric, byte, Kanji.</summary>
    private static int KeepFirstMode(int states)
    {
        int[] modeMasks = [0b0000111, 0b0011000, 0b0100000, 0b1000000];
        foreach (int mask in modeMasks)
        {
            if ((states & mask) != 0)
            {
                return states & mask;
            }
        }

        return states;
    }

    private static int LowestState(int states) => System.Numerics.BitOperations.TrailingZeroCount(states);

    private static (int Phase, int Bits) AlphanumericStep(int phase, int characters)
    {
        int bits = 0;
        for (int k = 0; k < characters; k++)
        {
            bits += phase == 0 ? 6 : 5;
            phase ^= 1;
        }

        return (phase, bits);
    }

    private static QrSegmentMode ModeOf(int state) => state switch
    {
        <= 2 => QrSegmentMode.Numeric,
        <= 4 => QrSegmentMode.Alphanumeric,
        5 => QrSegmentMode.Byte,
        _ => QrSegmentMode.Kanji,
    };
}
