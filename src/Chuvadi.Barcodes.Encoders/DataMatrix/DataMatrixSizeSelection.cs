using System.Collections.Generic;
using System.Linq;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>Chooses the symbol size.</summary>
internal static class DataMatrixSizeSelection
{
    /// <summary>
    /// Puts the candidates in the order they are tried: smallest area first; a tie goes to the
    /// square, then to fewer rows (API shape revision 2, section 3.1).
    /// </summary>
    public static IEnumerable<DataMatrixSize> SmallestFirst(IEnumerable<DataMatrixSize> candidates) => candidates.OrderBy(Rank);

    private static (int Area, int NotSquare, int Rows) Rank(DataMatrixSize size) =>
        (size.Rows * size.Columns, size.Rows == size.Columns ? 0 : 1, size.Rows);
}
