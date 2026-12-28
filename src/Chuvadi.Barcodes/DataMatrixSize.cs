using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Chuvadi.Barcodes;

/// <summary>A Data Matrix ECC 200 symbol size. Every instance is a real size: take one from <see cref="All"/>, or name one with <see cref="Find"/> or <see cref="TryFind"/>.</summary>
public sealed class DataMatrixSize : IEquatable<DataMatrixSize>
{
    // Sources (CLEANROOM.md, T-3, T-4 and T-6).
    // Squares: DM-6 (GS1 DataMatrix Guideline 2.4.0), Table 1-1: size, regions, data and check
    // codewords. Block counts are derived from the same table: it lists fewer correctable erasures
    // than check codewords, 3 fewer for every block.
    // Rectangles: settled by decoders (G-14). Every size in the ranges DM-6 section 1.2.2.1 gives,
    // with every division into regions and into data and check codewords, was tried; exactly these
    // six are read.
    // DM-6 also says there are six, and its capacity for the largest is the 49 codewords here.
    // Columns: rows, columns, regions down, regions across, data, check, blocks.
    private static readonly DataMatrixSize[] Sizes =
    [
        new(10, 10, 1, 1, 3, 5, 1),
        new(8, 18, 1, 1, 5, 7, 1),
        new(12, 12, 1, 1, 5, 7, 1),
        new(14, 14, 1, 1, 8, 10, 1),
        new(8, 32, 1, 2, 10, 11, 1),
        new(16, 16, 1, 1, 12, 12, 1),
        new(12, 26, 1, 1, 16, 14, 1),
        new(18, 18, 1, 1, 18, 14, 1),
        new(12, 36, 1, 2, 22, 18, 1),
        new(20, 20, 1, 1, 22, 18, 1),
        new(22, 22, 1, 1, 30, 20, 1),
        new(16, 36, 1, 2, 32, 24, 1),
        new(24, 24, 1, 1, 36, 24, 1),
        new(26, 26, 1, 1, 44, 28, 1),
        new(16, 48, 1, 2, 49, 28, 1),
        new(32, 32, 2, 2, 62, 36, 1),
        new(36, 36, 2, 2, 86, 42, 1),
        new(40, 40, 2, 2, 114, 48, 1),
        new(44, 44, 2, 2, 144, 56, 1),
        new(48, 48, 2, 2, 174, 68, 1),
        new(52, 52, 2, 2, 204, 84, 2),
        new(64, 64, 4, 4, 280, 112, 2),
        new(72, 72, 4, 4, 368, 144, 4),
        new(80, 80, 4, 4, 456, 192, 4),
        new(88, 88, 4, 4, 576, 224, 4),
        new(96, 96, 4, 4, 696, 272, 4),
        new(104, 104, 4, 4, 816, 336, 6),
        new(120, 120, 6, 6, 1050, 408, 6),
        new(132, 132, 6, 6, 1304, 496, 8),
        new(144, 144, 6, 6, 1558, 620, 10),
    ];

    /// <summary>Creates a size (internal: callers use the table).</summary>
    /// <exception cref="ArgumentException">The numbers cannot belong together.</exception>
    internal DataMatrixSize(int rows, int columns, int regionsDown, int regionsAcross, int dataCodewords, int errorCorrectionCodewords, int blocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(regionsDown);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(regionsAcross);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(blocks);
        if (rows % regionsDown != 0 || columns % regionsAcross != 0)
        {
            throw new ArgumentException("Regions must divide the symbol evenly.", nameof(regionsDown));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(dataCodewords, blocks);
        ArgumentOutOfRangeException.ThrowIfLessThan(errorCorrectionCodewords, blocks);
        if (errorCorrectionCodewords % blocks != 0)
        {
            throw new ArgumentException("Every block must have the same number of check codewords.", nameof(errorCorrectionCodewords));
        }

        int longestBlock = ((dataCodewords + blocks - 1) / blocks) + (errorCorrectionCodewords / blocks);
        if (longestBlock > 255)
        {
            throw new ArgumentException("A Reed–Solomon block over GF(256) holds at most 255 codewords.", nameof(blocks));
        }

        Rows = rows;
        Columns = columns;
        RegionsDown = regionsDown;
        RegionsAcross = regionsAcross;
        DataCodewords = dataCodewords;
        ErrorCorrectionCodewords = errorCorrectionCodewords;
        Blocks = blocks;
    }

    /// <summary>Gets every size, ordered by data codewords, then rows.</summary>
    public static IReadOnlyList<DataMatrixSize> All { get; } = Array.AsReadOnly(Sizes);

    /// <summary>Gets the module rows, finder and timing patterns included.</summary>
    public int Rows { get; }

    /// <summary>Gets the module columns, finder and timing patterns included.</summary>
    public int Columns { get; }

    /// <summary>Gets whether the size is square.</summary>
    public bool IsSquare => Rows == Columns;

    /// <summary>Gets the number of data codewords the size holds. In ASCII encodation a codeword holds one character or two digits.</summary>
    public int DataCodewords { get; }

    /// <summary>Gets the number of error-correction codewords. The size fixes it; there is no level to choose.</summary>
    public int ErrorCorrectionCodewords { get; }

    /// <summary>Gets the data regions from top to bottom.</summary>
    internal int RegionsDown { get; }

    /// <summary>Gets the data regions from left to right.</summary>
    internal int RegionsAcross { get; }

    /// <summary>Gets the rows of the data area: every region has a one-module frame on each side.</summary>
    internal int DataRows => Rows - (2 * RegionsDown);

    /// <summary>Gets the columns of the data area.</summary>
    internal int DataColumns => Columns - (2 * RegionsAcross);

    /// <summary>Gets the number of Reed–Solomon blocks.</summary>
    internal int Blocks { get; }

    /// <summary>Gets the check codewords in each block.</summary>
    internal int CheckPerBlock => ErrorCorrectionCodewords / Blocks;

    /// <summary>Gets the data codewords in a block that did not receive an extra one.</summary>
    internal int ShortBlockData => DataCodewords / Blocks;

    /// <summary>Gets how many blocks hold one data codeword more than <see cref="ShortBlockData"/>.</summary>
    internal int LongBlocks => DataCodewords % Blocks;

    /// <summary>Returns the size with these rows and columns.</summary>
    /// <param name="rows">The module rows.</param>
    /// <param name="columns">The module columns.</param>
    /// <returns>The size.</returns>
    /// <exception cref="ArgumentException">There is no such size.</exception>
    public static DataMatrixSize Find(int rows, int columns) =>
        TryFind(rows, columns, out DataMatrixSize? size)
            ? size
            : throw new ArgumentException($"There is no Data Matrix size of {rows} rows and {columns} columns. DataMatrixSize.All lists the sizes.", nameof(rows));

    /// <summary>Looks for the size with these rows and columns.</summary>
    /// <param name="rows">The module rows.</param>
    /// <param name="columns">The module columns.</param>
    /// <param name="size">The size, or <see langword="null"/> when there is none.</param>
    /// <returns><see langword="true"/> when the size exists.</returns>
    public static bool TryFind(int rows, int columns, [NotNullWhen(true)] out DataMatrixSize? size)
    {
        size = Array.Find(Sizes, s => s.Rows == rows && s.Columns == columns);
        return size is not null;
    }

    /// <summary>Compares rows and columns.</summary>
    /// <param name="other">The other size.</param>
    /// <returns><see langword="true"/> when both are the same size.</returns>
    public bool Equals(DataMatrixSize? other) => other is not null && Rows == other.Rows && Columns == other.Columns;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as DataMatrixSize);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Rows, Columns);

    /// <summary>Returns the size as rows, <c>x</c>, columns: <c>24x24</c>.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Rows}x{Columns}");
}
