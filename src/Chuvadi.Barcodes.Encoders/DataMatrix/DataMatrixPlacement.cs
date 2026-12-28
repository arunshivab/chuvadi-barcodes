using System;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>Which bit of which codeword every module of the data area shows.</summary>
/// <remarks>
/// From DM-1's figures (CLEANROOM.md, T-8 to T-11): a codeword is an L-shaped tile of eight
/// modules named by its lower-right module, the anchor; the first anchor is the fifth row of the
/// first column; anchors follow a zig-zag; a tile that falls off an edge continues on the opposite
/// side; one codeword may have one of four special corner shapes.
/// Derived here: the anchors are the points with row + column = 4, 8, 12, … whose row and column
/// are even on the sums 4, 12, 20, … (walked upwards) and odd on the sums 8, 16, … (walked
/// downwards). Such tiles repeat under the steps (−2, +2) and (+1, +3), so a tile that leaves the
/// area by one side of length n must also move along the other axis by −n modulo 8. Which corner
/// shape a size needs is not listed anywhere we read: it is found as the only one that lets every
/// module be used exactly once.
/// </remarks>
internal static class DataMatrixPlacement
{
    /// <summary>Map value of an unused module that is dark.</summary>
    public const int AlwaysDark = -1;

    /// <summary>Map value of an unused module that is light.</summary>
    public const int AlwaysLight = -2;

    private const int Free = -3;

    private const int CornerShapes = 4;

    // The tile's modules, most significant bit first, as (row, column) steps from the anchor (DM-1; bit order also DM-6 Figure A-1).
    private static readonly (int Row, int Column)[] Tile = [(-2, -2), (-2, -1), (-1, -2), (-1, -1), (-1, 0), (0, -2), (0, -1), (0, 0)];

    /// <summary>Maps a data area.</summary>
    /// <param name="rows">Rows of the data area (frames left out).</param>
    /// <param name="columns">Columns of the data area.</param>
    /// <returns>Row by row, codeword index × 8 + bit index (0 = most significant), <see cref="AlwaysDark"/> or <see cref="AlwaysLight"/>.</returns>
    /// <exception cref="ArgumentException">No arrangement of tiles covers the area.</exception>
    public static int[] Create(int rows, int columns)
    {
        for (int shape = 0; shape <= CornerShapes; shape++)
        {
            if (TryCover(rows, columns, shape) is int[] map)
            {
                return map;
            }
        }

        throw new ArgumentException($"A data area of {rows} x {columns} modules cannot be covered.", nameof(rows));
    }

    private static int[]? TryCover(int rows, int columns, int shape)
    {
        int[] map = new int[rows * columns];
        Array.Fill(map, Free);

        // Reserve the corner shape first: ordinary tiles anchored inside it are left out.
        int[] corner = shape == 0 ? [] : CornerCells(rows, columns, shape);
        bool cornerPending = shape != 0;
        if (!Claim(map, corner, 0))
        {
            return null;
        }

        int codeword = 0;
        for (int sum = 4; sum <= rows + columns + 6; sum += 4)
        {
            bool upwards = sum % 8 == 4;

            // The corner codeword takes the turn of the first upward walk with no ordinary tile at its
            // left-edge start (candidate G-2, confirmed by decoders with error correction off).
            if (upwards && cornerPending && (sum >= rows || Array.IndexOf(corner, sum * columns) >= 0))
            {
                Renumber(map, corner, codeword++);
                cornerPending = false;
            }

            for (int step = 0; step <= sum; step++)
            {
                int row = upwards ? sum - step : step;
                int column = sum - row;
                bool isAnchor = row % 2 == (upwards ? 0 : 1);
                if (!isAnchor || row >= rows || column >= columns || Array.IndexOf(corner, (row * columns) + column) >= 0)
                {
                    continue;
                }

                if (!Claim(map, TileCells(rows, columns, row, column), codeword * 8))
                {
                    return null;
                }

                codeword++;
            }
        }

        return !cornerPending && FillUnused(map, rows, columns) ? map : null;
    }

    private static int[] TileCells(int rows, int columns, int anchorRow, int anchorColumn)
    {
        int[] cells = new int[Tile.Length];
        for (int bit = 0; bit < Tile.Length; bit++)
        {
            int row = anchorRow + Tile[bit].Row;
            int column = anchorColumn + Tile[bit].Column;
            if (row < 0)
            {
                row += rows;
                column += SideStep(rows);
            }

            if (column < 0)
            {
                column += columns;
                row += SideStep(columns);
            }

            cells[bit] = row >= 0 && row < rows && column >= 0 && column < columns ? (row * columns) + column : -1;
        }

        return cells;
    }

    // −length modulo 8, taken from −3 to 4.
    private static int SideStep(int length)
    {
        int step = 7 - ((length + 7) % 8);
        return step > 4 ? step - 8 : step;
    }

    // DM-1, "A corner tile might need to be a different shape: there are four cases", most significant bit first.
    private static int[] CornerCells(int rows, int columns, int shape)
    {
        int bottom = (rows - 1) * columns;
        int right = columns - 1;
        int[] lowerLeftRow = [bottom, bottom + 1, bottom + 2];
        int[] lowerLeftColumn = [bottom - (2 * columns), bottom - columns, bottom];
        int[] rightEdge = [right - 1, right, right + columns, right + (2 * columns), right + (3 * columns)];
        return shape switch
        {
            1 => [.. lowerLeftRow, .. rightEdge],
            2 => [.. lowerLeftColumn, right - 3, right - 2, right - 1, right, right + columns],
            3 => [bottom, bottom + right, right - 2, right - 1, right, right - 2 + columns, right - 1 + columns, right + columns],
            _ => [.. lowerLeftColumn, .. rightEdge],
        };
    }

    private static bool Claim(int[] map, int[] cells, int firstValue)
    {
        for (int bit = 0; bit < cells.Length; bit++)
        {
            if (cells[bit] < 0 || map[cells[bit]] != Free)
            {
                return false;
            }

            map[cells[bit]] = firstValue + bit;
        }

        return true;
    }

    private static void Renumber(int[] map, int[] cells, int codeword)
    {
        for (int bit = 0; bit < cells.Length; bit++)
        {
            map[cells[bit]] = (codeword * 8) + bit;
        }
    }

    // DM-1's 16 x 16 figure: four unused modules in the lower-right corner, dark on the falling diagonal.
    private static bool FillUnused(int[] map, int rows, int columns)
    {
        int free = 0;
        foreach (int value in map)
        {
            free += value == Free ? 1 : 0;
        }

        if (free == 0)
        {
            return true;
        }

        int last = (rows * columns) - 1;
        int[] corner = [last - columns - 1, last - columns, last - 1, last];
        if (free != corner.Length || !Array.TrueForAll(corner, cell => map[cell] == Free))
        {
            return false;
        }

        map[corner[0]] = AlwaysDark;
        map[corner[1]] = AlwaysLight;
        map[corner[2]] = AlwaysLight;
        map[corner[3]] = AlwaysDark;
        return true;
    }
}
