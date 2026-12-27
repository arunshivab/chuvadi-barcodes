using System;
using System.Text;

namespace Chuvadi.Barcodes;

/// <summary>
/// An immutable rectangular grid of modules. <see langword="true"/> means dark.
/// </summary>
/// <remarks>Instances are created by the encoders and the reader only. Equality compares
/// size and every module.</remarks>
public sealed class BitMatrix : IEquatable<BitMatrix>
{
    private readonly ulong[] _words;
    private readonly int _wordsPerRow;

    /// <summary>Creates a matrix that takes ownership of <paramref name="cells"/> (row-major, one byte per module, non-zero = dark).</summary>
    internal BitMatrix(int width, int height, ReadOnlySpan<byte> cells)
    {
        if (width < 1 || height < 1 || (long)width * height != cells.Length)
        {
            throw new ArgumentException("Matrix size does not match the cell count.", nameof(cells));
        }

        Width = width;
        Height = height;
        _wordsPerRow = (width + 63) / 64;
        _words = new ulong[_wordsPerRow * height];
        for (int y = 0; y < height; y++)
        {
            int rowStart = y * width;
            for (int x = 0; x < width; x++)
            {
                if (cells[rowStart + x] != 0)
                {
                    _words[(y * _wordsPerRow) + (x >> 6)] |= 1UL << (x & 63);
                }
            }
        }
    }

    /// <summary>Gets the number of modules per row.</summary>
    public int Width { get; }

    /// <summary>Gets the number of rows.</summary>
    public int Height { get; }

    /// <summary>Gets whether the module at column <paramref name="x"/>, row <paramref name="y"/> is dark.</summary>
    /// <param name="x">Column, 0 at the left.</param>
    /// <param name="y">Row, 0 at the top.</param>
    /// <exception cref="ArgumentOutOfRangeException">The position is outside the matrix.</exception>
    public bool this[int x, int y]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(x);
            ArgumentOutOfRangeException.ThrowIfNegative(y);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Width);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Height);
            return (_words[(y * _wordsPerRow) + (x >> 6)] & (1UL << (x & 63))) != 0;
        }
    }

    /// <inheritdoc/>
    public bool Equals(BitMatrix? other)
    {
        if (other is null)
        {
            return false;
        }

        return Width == other.Width && Height == other.Height && _words.AsSpan().SequenceEqual(other._words);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is BitMatrix other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        HashCode hash = default;
        hash.Add(Width);
        hash.Add(Height);
        foreach (ulong word in _words)
        {
            hash.Add(word);
        }

        return hash.ToHashCode();
    }

    /// <summary>Returns the matrix as text: one line per row, <c>1</c> for dark and <c>0</c> for light, lines separated by <c>\n</c>.</summary>
    /// <returns>The text form.</returns>
    public override string ToString()
    {
        StringBuilder text = new((Width + 1) * Height);
        for (int y = 0; y < Height; y++)
        {
            if (y > 0)
            {
                text.Append('\n');
            }

            for (int x = 0; x < Width; x++)
            {
                text.Append(this[x, y] ? '1' : '0');
            }
        }

        return text.ToString();
    }
}
