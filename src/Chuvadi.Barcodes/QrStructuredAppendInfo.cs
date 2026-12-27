using System;

namespace Chuvadi.Barcodes;

/// <summary>The structured-append header of one symbol in a set.</summary>
/// <remarks>The constructor accepts only values a structured-append header can hold (owner review A1-5).</remarks>
public sealed record QrStructuredAppendInfo
{
    /// <summary>Initializes a new instance of the <see cref="QrStructuredAppendInfo"/> class.</summary>
    /// <param name="index">Position of this symbol in the set, 0 to <paramref name="count"/> − 1.</param>
    /// <param name="count">Number of symbols in the set, 1 to 16 (our encoder writes 2 to 16; other encoders may write 1).</param>
    /// <param name="parity">Parity byte shared by every symbol of the set, 0 to 255: the XOR of all message bytes.</param>
    /// <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>
    public QrStructuredAppendInfo(int index, int count, int parity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, 16);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
        ArgumentOutOfRangeException.ThrowIfNegative(parity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(parity, 255);
        Index = index;
        Count = count;
        Parity = parity;
    }

    /// <summary>Gets the position of this symbol in the set, starting at 0.</summary>
    public int Index { get; }

    /// <summary>Gets the number of symbols in the set.</summary>
    public int Count { get; }

    /// <summary>Gets the parity byte shared by every symbol of the set.</summary>
    public int Parity { get; }
}
