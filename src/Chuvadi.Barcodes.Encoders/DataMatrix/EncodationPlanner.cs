using System;
using System.Collections.Generic;
using System.Threading;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>The encodations, in the order that breaks ties (API shape, S-9).</summary>
internal enum Encodation
{
    /// <summary>One codeword for a character or a digit pair; every other encodation starts from here and returns here.</summary>
    Ascii,

    /// <summary>Three values in two codewords, upper case first.</summary>
    C40,

    /// <summary>Three values in two codewords, lower case first.</summary>
    Text,

    /// <summary>Three characters in two codewords, 40 characters only.</summary>
    X12,

    /// <summary>Four characters in three codewords.</summary>
    Edifact,

    /// <summary>Any bytes, one codeword each.</summary>
    Base256,
}

/// <summary>Bytes written in one encodation.</summary>
internal readonly record struct EncodationRun(Encodation Encodation, int Start, int End);

/// <summary>The runs of a plan, and the codewords they take.</summary>
internal sealed record EncodationPlan(IReadOnlyList<EncodationRun> Runs, int Codewords, PlanEnding Ending);

/// <summary>How a plan meets the end of the symbol.</summary>
internal enum PlanEnding
{
    /// <summary>Every run is closed. Fits any symbol that is large enough.</summary>
    Closed,

    /// <summary>A C40, Text, X12 or long Base 256 run stays open. Fits only a symbol that it fills exactly.</summary>
    Exact,

    /// <summary>The last EDIFACT group ends the data. Needs at most two codewords after it.</summary>
    EdifactOnly,

    /// <summary>As <see cref="EdifactOnly"/>, with one codeword of ASCII after the group.</summary>
    EdifactAndOne,

    /// <summary>As <see cref="EdifactOnly"/>, with two codewords of ASCII after the group.</summary>
    EdifactAndTwo,
}

/// <summary>Splits data into encodation runs with the fewest codewords.</summary>
/// <remarks>
/// Derived here: every byte moves the writer from one state to another at a known cost. A state is
/// the encodation plus how far its current group is filled (or, in Base 256, how long the field is,
/// up to where its length needs a second codeword). Working from the last byte to the first gives
/// the exact cost still to come from every state. Walking forward again, all the states that can
/// still reach the minimum are kept together, and each byte takes the earliest encodation any of
/// them allows; that is the API shape's tie rule, compared byte by byte.
/// Costs match <see cref="DataMatrixCodewordWriter"/>. The shorter endings are planned separately,
/// one <see cref="PlanEnding"/> at a time, because each fits only some symbol sizes
/// (<see cref="SymbolLayout"/>). They end in states of their own, the tail: ASCII codewords after a
/// run that was not closed.
/// </remarks>
internal static class EncodationPlanner
{
    private const int AsciiIdle = 0;
    private const int AsciiHalfPair = 1;
    private const int FirstTriplet = 2;
    private const int FirstEdifact = FirstTriplet + 9;
    private const int FirstBase256 = FirstEdifact + 4;
    private const int LongestShortField = 249;
    private const int LongBase256 = FirstBase256 + LongestShortField;

    // Tail states: one or two codewords of ASCII, each also as "first digit of a pair written".
    private const int TailOne = LongBase256 + 1;
    private const int TailOneHalfPair = TailOne + 1;
    private const int TailTwo = TailOne + 2;
    private const int TailTwoHalfPair = TailOne + 3;
    private const int StateCount = TailOne + 4;
    private const int Unreachable = int.MaxValue / 4;

    /// <summary>Plans the runs.</summary>
    /// <param name="data">The bytes. The caller has already limited their number.</param>
    /// <param name="ending">How the plan must end.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The runs in order and the codewords they take, or <see langword="null"/> when the data can't end that way.</returns>
    public static EncodationPlan? Plan(ReadOnlySpan<byte> data, PlanEnding ending, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int[] toCome = CostsToCome(data, ending, cancellationToken);
        return toCome[AsciiIdle] >= Unreachable / 2
            ? null
            : new EncodationPlan(Trace(data, ending, toCome, cancellationToken), toCome[AsciiIdle], ending);
    }

    private static int[] CostsToCome(ReadOnlySpan<byte> data, PlanEnding ending, CancellationToken cancellationToken)
    {
        int[] toCome = new int[(data.Length + 1) * StateCount];
        for (int state = 0; state < StateCount; state++)
        {
            toCome[(data.Length * StateCount) + state] = CostToEnd(state, ending);
        }

        List<Move> moves = [];
        for (int i = data.Length - 1; i >= 0; i--)
        {
            if (i % 64 == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            Span<int> now = toCome.AsSpan(i * StateCount, StateCount);
            ReadOnlySpan<int> next = toCome.AsSpan((i + 1) * StateCount, StateCount);
            for (int state = 0; state < StateCount; state++)
            {
                moves.Clear();
                Continue(state, data[i], ending, moves);
                int best = Unreachable;
                foreach (Move move in moves)
                {
                    best = Math.Min(best, move.Cost + next[move.State]);
                }

                // Idle comes first in the state order, so its own cost is ready for the others.
                now[state] = state == AsciiIdle ? best : Math.Min(best, CostToClose(state) + now[AsciiIdle]);
            }
        }

        return toCome;
    }

    private static List<EncodationRun> Trace(ReadOnlySpan<byte> data, PlanEnding ending, int[] toCome, CancellationToken cancellationToken)
    {
        // For every byte and state reached: the state before it, and whether a run starts at this byte.
        int[] before = new int[(data.Length + 1) * StateCount];
        bool[] starts = new bool[before.Length];
        Array.Fill(before, -1);
        List<int> reached = [AsciiIdle];
        List<Move> moves = [];
        for (int i = 0; i < data.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int row = (i + 1) * StateCount;
            List<int> next = [];
            Encodation earliest = Encodation.Base256;
            foreach (int state in reached)
            {
                int target = toCome[(i * StateCount) + state];
                moves.Clear();
                Continue(state, data[i], ending, moves);
                int continuing = moves.Count;
                int close = CostToClose(state);
                if (state != AsciiIdle && close < Unreachable)
                {
                    Continue(AsciiIdle, data[i], ending, moves);
                }

                for (int m = 0; m < moves.Count; m++)
                {
                    Move move = moves[m];
                    int cost = move.Cost + (m < continuing ? 0 : close);
                    Encodation encodation = EncodationOf(move.State);
                    if (cost + toCome[row + move.State] != target || encodation > earliest)
                    {
                        continue;
                    }

                    if (encodation < earliest)
                    {
                        foreach (int dropped in next)
                        {
                            before[row + dropped] = -1;
                        }

                        next.Clear();
                        earliest = encodation;
                    }

                    // A run that goes on is preferred to one that ends and starts again.
                    bool startsRun = m >= continuing || EncodationOf(state) != encodation;
                    int slot = row + move.State;
                    if (before[slot] < 0)
                    {
                        next.Add(move.State);
                    }
                    else if (startsRun || !starts[slot])
                    {
                        continue;
                    }

                    before[slot] = state;
                    starts[slot] = startsRun;
                }
            }

            reached = next;
        }

        return Runs(data.Length, reached, before, starts);
    }

    private static List<EncodationRun> Runs(int length, List<int> reached, int[] before, bool[] starts)
    {
        List<EncodationRun> runs = [];
        if (length == 0)
        {
            return runs;
        }

        int state = reached[0];
        int end = length;
        for (int i = length; i > 0; i--)
        {
            int slot = (i * StateCount) + state;
            Encodation encodation = EncodationOf(state);
            state = before[slot];

            // Neighbouring ASCII runs are one run.
            if (i == 1 || (starts[slot] && (encodation != Encodation.Ascii || EncodationOf(state) != Encodation.Ascii)))
            {
                runs.Add(new EncodationRun(encodation, i - 1, end));
                end = i - 1;
            }
        }

        runs.Reverse();
        return runs;
    }

    // The moves one byte allows without leaving the current run; from idle, also every start of a run.
    private static void Continue(int state, byte value, PlanEnding ending, List<Move> moves)
    {
        AddTail(state, value, ending, moves);
        if (state is AsciiIdle or AsciiHalfPair)
        {
            bool digit = value is >= (byte)'0' and <= (byte)'9';
            if (state == AsciiHalfPair)
            {
                if (digit)
                {
                    moves.Add(new Move(AsciiIdle, 0));
                }

                return;
            }

            moves.Add(new Move(AsciiIdle, value < 0x80 ? 1 : 2));
            if (digit)
            {
                moves.Add(new Move(AsciiHalfPair, 1));
            }

            for (int set = 0; set < 3; set++)
            {
                AddTriplet(set, 0, value, 1, moves);
            }

            AddEdifact(0, value, 1, moves);
            moves.Add(new Move(FirstBase256, 3));
        }
        else if (state < FirstEdifact)
        {
            (int set, int phase) = Math.DivRem(state - FirstTriplet, 3);
            AddTriplet(set, phase, value, 0, moves);
        }
        else if (state >= TailOne)
        {
            return; // Tails go on only through AddTail.
        }
        else if (state < FirstBase256)
        {
            AddEdifact(state - FirstEdifact, value, 0, moves);
        }
        else
        {
            int length = state - FirstBase256 + 1;
            bool alreadyLong = length > LongestShortField;
            moves.Add(new Move(alreadyLong ? state : state + 1, length == LongestShortField ? 2 : 1));
        }
    }

    private static void AddTriplet(int set, int phase, byte value, int latch, List<Move> moves)
    {
        int count = TripletValues.Count((TripletSet)set, value);
        if (count > 0)
        {
            (int full, int left) = Math.DivRem(phase + count, 3);
            moves.Add(new Move(FirstTriplet + (set * 3) + left, latch + (2 * full)));
        }
    }

    private static void AddEdifact(int phase, byte value, int latch, List<Move> moves)
    {
        if (value is >= (byte)' ' and <= (byte)'^')
        {
            int next = (phase + 1) % 4;
            moves.Add(new Move(FirstEdifact + next, latch + (next == 0 ? 3 : 0)));
        }
    }

    // ASCII codewords after an open run. C40 and Text allow one character of a single value (DM-2,
    // 7.2.5.3 d); X12 allows whatever one codeword holds (DM-3, 5.2.7.2); EDIFACT up to two codewords (G-17).
    private static void AddTail(int state, byte value, PlanEnding ending, List<Move> moves)
    {
        bool digit = value is >= (byte)'0' and <= (byte)'9';
        if (state is TailOneHalfPair or TailTwoHalfPair)
        {
            if (digit)
            {
                moves.Add(new Move(state - 1, 0));
            }

            return;
        }

        bool afterTriplet = state is >= FirstTriplet and < FirstEdifact && (state - FirstTriplet) % 3 == 0;
        if (ending == PlanEnding.Exact && afterTriplet)
        {
            TripletSet set = (TripletSet)((state - FirstTriplet) / 3);
            if (value < 0x80 && (set == TripletSet.X12 || TripletValues.Count(set, value) == 1))
            {
                moves.Add(new Move(TailOne, 1));
            }

            if (digit && set == TripletSet.X12)
            {
                moves.Add(new Move(TailOneHalfPair, 1));
            }
        }
        else if (ending >= PlanEnding.EdifactAndOne && state is FirstEdifact or TailOne)
        {
            if (state == TailOne && ending != PlanEnding.EdifactAndTwo)
            {
                return;
            }

            int one = state == TailOne ? TailTwo : TailOne;
            if (value < 0x80)
            {
                moves.Add(new Move(one, 1));
            }
            else if (state == FirstEdifact && ending == PlanEnding.EdifactAndTwo)
            {
                moves.Add(new Move(TailTwo, 2));
            }

            if (digit)
            {
                moves.Add(new Move(one + 1, 1));
            }
        }
    }

    // What the end of the data costs in a state, for the ending asked for.
    private static int CostToEnd(int state, PlanEnding ending)
    {
        switch (ending)
        {
            case PlanEnding.Closed:
                return CostToClose(state);
            case PlanEnding.Exact:
                if (state is >= FirstTriplet and < FirstEdifact)
                {
                    (int set, int phase) = Math.DivRem(state - FirstTriplet, 3);
                    return phase == 0 ? 0 : phase == 2 && set != (int)TripletSet.X12 ? 2 : Unreachable;
                }

                // A long field's length shrinks from two codewords to one.
                return state == LongBase256 ? -1 : state == TailOne ? 0 : Unreachable;
            case PlanEnding.EdifactOnly:
                return state == FirstEdifact ? 0 : Unreachable;
            case PlanEnding.EdifactAndOne:
                return state == TailOne ? 0 : Unreachable;
            default:
                return state == TailTwo ? 0 : Unreachable;
        }
    }

    // What it costs to go back to idle, or Unreachable in the middle of a group.
    private static int CostToClose(int state)
    {
        if (state == AsciiIdle || state is >= FirstBase256 and <= LongBase256)
        {
            return 0;
        }

        if (state == AsciiHalfPair || state >= TailOne)
        {
            return Unreachable;
        }

        if (state < FirstEdifact)
        {
            return (state - FirstTriplet) % 3 == 0 ? 1 : Unreachable;
        }

        // The return code follows the characters already in the group: 1, 2, 3 or 3 codewords.
        return Math.Min(state - FirstEdifact + 1, 3);
    }

    private static Encodation EncodationOf(int state) => state switch
    {
        < FirstTriplet => Encodation.Ascii,
        < FirstTriplet + 3 => Encodation.C40,
        < FirstTriplet + 6 => Encodation.Text,
        < FirstEdifact => Encodation.X12,
        < FirstBase256 => Encodation.Edifact,
        < TailOne => Encodation.Base256,
        _ => Encodation.Ascii,
    };

    private readonly record struct Move(int State, int Cost);
}
