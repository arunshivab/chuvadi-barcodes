using System;

namespace Chuvadi.Barcodes.QrFamily;

/// <summary>Draws the function patterns of a QR Code Model 2 symbol and places data bits.</summary>
/// <remarks>
/// Structure from public descriptions (Wikipedia "QR code"; Thonky tutorial pages "Module
/// Placement in Matrix" and "Format and Version Information"): three 7×7 finders with
/// one-module separators, timing patterns on row 6 and column 6, 5×5 alignment patterns at
/// every pair of published centres except where they would overlap a finder, the dark module
/// at row 4V+9, column 8, and reserved format (and, from version 7, version) areas.
/// </remarks>
internal static class QrLayout
{
    public static int SizeOf(int version) => (4 * version) + 17;

    /// <summary>Builds the grid of a version with every function pattern drawn and format/version areas reserved.</summary>
    public static ModuleGrid CreateGrid(int version)
    {
        int n = SizeOf(version);
        ModuleGrid grid = new(n);
        PaintFinder(grid, 0, 0);
        PaintFinder(grid, 0, n - 7);
        PaintFinder(grid, n - 7, 0);

        for (int i = 8; i < n - 8; i++)
        {
            bool dark = i % 2 == 0;
            grid.SetFunction(6, i, dark);
            grid.SetFunction(i, 6, dark);
        }

        ReadOnlySpan<int> centres = QrVersionFacts.GetAlignmentCentres(version);
        int last = centres.Length - 1;
        for (int a = 0; a < centres.Length; a++)
        {
            for (int b = 0; b < centres.Length; b++)
            {
                bool nearFinder = (a == 0 && b == 0) || (a == 0 && b == last) || (a == last && b == 0);
                if (!nearFinder)
                {
                    PaintAlignment(grid, centres[a], centres[b]);
                }
            }
        }

        // Format information areas (two copies) and the dark module.
        for (int i = 0; i <= 8; i++)
        {
            if (!grid.IsReserved(8, i))
            {
                grid.Reserve(8, i);
            }

            if (!grid.IsReserved(i, 8))
            {
                grid.Reserve(i, 8);
            }
        }

        for (int i = 0; i < 8; i++)
        {
            grid.Reserve(8, n - 1 - i);
            grid.Reserve(n - 1 - i, 8);
        }

        grid.SetFunction(n - 8, 8, true);

        if (version >= 7)
        {
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    grid.Reserve(n - 11 + j, i);
                    grid.Reserve(i, n - 11 + j);
                }
            }
        }

        return grid;
    }

    /// <summary>Places codeword bits (most significant bit first) in the free modules, in the two-column zigzag from the bottom-right corner; leftover modules (remainder bits) stay light.</summary>
    public static void PlaceCodewords(ModuleGrid grid, ReadOnlySpan<byte> codewords) =>
        PlaceBits(grid, codewords, codewords.Length * 8, 6);

    /// <summary>Writes a bit stream into the free modules in placement order; unused modules are light.</summary>
    public static void PlaceBits(ModuleGrid grid, ReadOnlySpan<byte> bits, int bitCount, int skipColumn)
    {
        int n = grid.Size;
        int[] order = PlacementOrder(grid, skipColumn);
        for (int next = 0; next < order.Length; next++)
        {
            bool dark = next < bitCount && ((bits[next >> 3] >> (7 - (next & 7))) & 1) != 0;
            grid.SetColour(order[next] / n, order[next] % n, dark);
        }
    }

    /// <summary>
    /// The free modules (row × size + column) in the order data bits fill them (TRACE §14, R-1).
    /// </summary>
    /// <remarks>
    /// The published placement rule (S-QR-1; Thonky "Module Placement in Matrix") reads: start at
    /// the bottom-right corner; fill a column two modules wide, the right module of each row
    /// before the left; go up the first such column, down the next, and keep alternating; each
    /// new two-wide column is the next two columns to the left; the vertical timing column is
    /// never part of one, so the column after it starts one further left; modules already used
    /// by function patterns are passed over. Taking those sentences literally: drop
    /// <paramref name="skipColumn"/> from the list of columns right to left, and cut what is left
    /// into consecutive pairs. Pair k runs upwards when k is even. (A trailing single column, as
    /// in Micro QR's column 0, holds only function modules.)
    /// </remarks>
    public static int[] PlacementOrder(ModuleGrid grid, int skipColumn)
    {
        int n = grid.Size;
        int[] columns = new int[skipColumn >= 0 && skipColumn < n ? n - 1 : n];
        int count = 0;
        for (int column = n - 1; column >= 0; column--)
        {
            if (column != skipColumn)
            {
                columns[count++] = column;
            }
        }

        int[] order = new int[grid.CountFree()];
        int filled = 0;
        for (int pair = 0; 2 * pair < count; pair++)
        {
            ReadOnlySpan<int> twoWide = columns.AsSpan(2 * pair, Math.Min(2, count - (2 * pair)));
            bool goingUp = pair % 2 == 0;
            for (int visit = 0; visit < n; visit++)
            {
                int row = goingUp ? n - 1 - visit : visit;
                foreach (int column in twoWide)
                {
                    if (!grid.IsReserved(row, column))
                    {
                        order[filled++] = (row * n) + column;
                    }
                }
            }
        }

        return order;
    }

    /// <summary>
    /// Paints a finder pattern whose top-left module is (<paramref name="top"/>,
    /// <paramref name="left"/>), with its separator (TRACE §14, M-1).
    /// </summary>
    /// <remarks>
    /// The published description (S-QR-1; Thonky "Module Placement in Matrix") gives the finder
    /// as three concentric squares: a dark 7 × 7 square, a light 5 × 5 square inside it, and a
    /// dark 3 × 3 square in the middle, surrounded by a light separator one module wide, so the
    /// whole occupies 9 × 9 with the finder at its centre. Painting those squares from the
    /// outside in, each over the last, gives exactly that picture; parts outside the symbol are
    /// cut off.
    /// </remarks>
    internal static void PaintFinder(ModuleGrid grid, int top, int left)
    {
        PaintSquare(grid, top - 1, left - 1, 9, dark: false);
        PaintSquare(grid, top, left, 7, dark: true);
        PaintSquare(grid, top + 1, left + 1, 5, dark: false);
        PaintSquare(grid, top + 2, left + 2, 3, dark: true);
    }

    /// <summary>
    /// Paints an alignment pattern centred on (<paramref name="centreRow"/>,
    /// <paramref name="centreCol"/>) (TRACE §14, M-1).
    /// </summary>
    /// <remarks>
    /// The published description: a dark 5 × 5 square, a light 3 × 3 square inside it, and one
    /// dark module at the centre. Painted from the outside in, as for the finder.
    /// </remarks>
    private static void PaintAlignment(ModuleGrid grid, int centreRow, int centreCol)
    {
        PaintSquare(grid, centreRow - 2, centreCol - 2, 5, dark: true);
        PaintSquare(grid, centreRow - 1, centreCol - 1, 3, dark: false);
        grid.SetFunction(centreRow, centreCol, dark: true);
    }

    /// <summary>Sets every module of a side × side square, clipped to the symbol, as a function module of one colour.</summary>
    private static void PaintSquare(ModuleGrid grid, int top, int left, int side, bool dark)
    {
        int firstRow = Math.Max(top, 0);
        int lastRow = Math.Min(top + side, grid.Size) - 1;
        int firstCol = Math.Max(left, 0);
        int lastCol = Math.Min(left + side, grid.Size) - 1;
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int col = firstCol; col <= lastCol; col++)
            {
                grid.SetFunction(row, col, dark);
            }
        }
    }
}
