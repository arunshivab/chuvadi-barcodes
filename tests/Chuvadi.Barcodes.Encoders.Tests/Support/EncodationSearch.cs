using System;
using Chuvadi.Barcodes.Encoders.DataMatrix;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>
/// Finds the best split into encodation runs without the planner: it asks the real codeword writer
/// what every stretch of the data costs in every encodation, and tries the splits.
/// </summary>
internal sealed class EncodationSearch
{
    private const int Impossible = int.MaxValue;
    private static readonly Encodation[] Encodations = Enum.GetValues<Encodation>();

    private readonly byte[] _data;
    private readonly int[,,] _cost;
    private readonly Encodation[] _current;
    private Encodation[]? _best;

    public EncodationSearch(byte[] data)
    {
        _data = data;
        _current = new Encodation[data.Length];
        _cost = new int[Encodations.Length, data.Length + 1, data.Length + 1];
        foreach (Encodation encodation in Encodations)
        {
            for (int start = 0; start < data.Length; start++)
            {
                for (int end = start + 1; end <= data.Length; end++)
                {
                    _cost[(int)encodation, start, end] = CostOf(encodation, data.AsSpan(start, end - start));
                }
            }
        }
    }

    /// <summary>Gets the fewest codewords found by <see cref="TrySplits"/>.</summary>
    public int Fewest { get; private set; } = Impossible;

    /// <summary>Tries every split, giving one up only once it already costs more than the best. Returns the encodation of every byte; ties go to the sequence that comes first.</summary>
    public Encodation[] TrySplits()
    {
        Try(0, 0);
        return _best!;
    }

    /// <summary>The fewest codewords for longer data: the best first run plus the best rest, shortest rest first.</summary>
    public int FewestByRuns()
    {
        int[] rest = new int[_data.Length + 1];
        for (int start = _data.Length - 1; start >= 0; start--)
        {
            rest[start] = Impossible;
            foreach (Encodation encodation in Encodations)
            {
                for (int end = start + 1; end <= _data.Length; end++)
                {
                    int cost = _cost[(int)encodation, start, end];
                    if (cost != Impossible)
                    {
                        rest[start] = Math.Min(rest[start], cost + rest[end]);
                    }
                }
            }
        }

        return rest[0];
    }

    private static int CostOf(Encodation encodation, ReadOnlySpan<byte> data)
    {
        DataMatrixCodewordWriter writer = new();
        try
        {
            writer.WriteRun(encodation, data);
            return writer.Count;
        }
        catch (ArgumentException)
        {
            return Impossible;
        }
    }

    private static bool ComesFirst(Encodation[] candidate, Encodation[] other)
    {
        for (int i = 0; i < candidate.Length; i++)
        {
            if (candidate[i] != other[i])
            {
                return candidate[i] < other[i];
            }
        }

        return false;
    }

    private void Try(int start, int spent)
    {
        if (start == _data.Length)
        {
            if (spent < Fewest || (spent == Fewest && ComesFirst(_current, _best!)))
            {
                Fewest = spent;
                _best = [.. _current];
            }

            return;
        }

        foreach (Encodation encodation in Encodations)
        {
            for (int end = start + 1; end <= _data.Length; end++)
            {
                _current[end - 1] = encodation;
                int cost = _cost[(int)encodation, start, end];
                if (cost != Impossible && spent + cost <= Fewest)
                {
                    Try(end, spent + cost);
                }
            }
        }
    }
}
