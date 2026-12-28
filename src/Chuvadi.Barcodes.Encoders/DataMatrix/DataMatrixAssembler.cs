using System;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>Turns data codewords into the module grid.</summary>
/// <remarks>
/// The frame of every region: DM-1 (16 x 16 figure) and DM-6 (A.7, the finished 10 x 10 symbol):
/// left and bottom sides dark; top and right sides alternating, with the upper-right corner light.
/// One frame per region: DM-6 Table 1-1, where the regions and their frames fill the symbol
/// (CLEANROOM.md, T-12).
/// </remarks>
internal static class DataMatrixAssembler
{
    /// <summary>Builds the symbol for a full set of data codewords.</summary>
    /// <exception cref="ArgumentException"><paramref name="data"/> does not fill the size exactly.</exception>
    public static BitMatrix Build(ReadOnlySpan<byte> data, DataMatrixSize size) =>
        Draw(DataMatrixErrorCorrection.Append(data, size), size);

    /// <summary>Draws data and check codewords that are already in placement order.</summary>
    public static BitMatrix Draw(ReadOnlySpan<byte> codewords, DataMatrixSize size)
    {
        int[] map = DataMatrixPlacement.Create(size.DataRows, size.DataColumns);
        int regionHeight = size.Rows / size.RegionsDown;
        int regionWidth = size.Columns / size.RegionsAcross;
        byte[] cells = new byte[size.Rows * size.Columns];
        for (int y = 0; y < size.Rows; y++)
        {
            (int regionRow, int inRow) = Math.DivRem(y, regionHeight);
            for (int x = 0; x < size.Columns; x++)
            {
                (int regionColumn, int inColumn) = Math.DivRem(x, regionWidth);
                bool dark;
                if (inColumn == 0 || inRow == regionHeight - 1)
                {
                    dark = true;
                }
                else if (inRow == 0)
                {
                    dark = inColumn % 2 == 0;
                }
                else if (inColumn == regionWidth - 1)
                {
                    dark = inRow % 2 == 1;
                }
                else
                {
                    // Frames left out: two modules for each region already passed, one for this region's own.
                    int dataRow = y - (2 * regionRow) - 1;
                    int dataColumn = x - (2 * regionColumn) - 1;
                    int source = map[(dataRow * size.DataColumns) + dataColumn];
                    dark = source >= 0 ? (codewords[source / 8] & (0x80 >> (source % 8))) != 0 : source == DataMatrixPlacement.AlwaysDark;
                }

                cells[(y * size.Columns) + x] = dark ? (byte)1 : (byte)0;
            }
        }

        return new BitMatrix(size.Columns, size.Rows, cells);
    }
}
