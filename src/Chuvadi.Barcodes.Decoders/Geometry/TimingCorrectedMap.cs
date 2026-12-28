using System;

namespace Chuvadi.Barcodes.Decoders.Geometry;

/// <summary>
/// An alignment-anchored homography corrected along the two timing patterns (0.2.0 T2-8, D-058).
/// </summary>
/// <remarks>
/// <para>
/// On a page that isn't flat, no single homography fits the whole symbol: the one through the
/// three finder centres and the alignment pattern is right at those four points but can drift
/// half a module or more along the timing patterns, while one fitted to the timing patterns
/// drifts towards the far corner. This map starts from the anchored homography and adds the
/// residual measured at each walked timing module: the residual found at column u of row 6
/// applies to column u, fading linearly to nothing at the alignment pattern's row; likewise
/// for column 6 and rows. Between measured modules the residual is interpolated linearly, and it
/// is zero from the finders' outer rings outwards, so the map is exact at the finder centres and
/// the alignment pattern (where the anchored map is) and passes through every walked module.
/// </para>
/// </remarks>
internal sealed class TimingCorrectedMap : IModuleMap
{
    private readonly Homography _anchored;
    private readonly int _n;
    private readonly double _fade;
    private readonly (double X, double Y)[] _rowResidual;
    private readonly (double X, double Y)[] _columnResidual;

    private TimingCorrectedMap(Homography anchored, int n, double alignmentIndex, (double X, double Y)[] row, (double X, double Y)[] column)
    {
        _anchored = anchored;
        _n = n;
        _fade = alignmentIndex;
        _rowResidual = row;
        _columnResidual = column;
    }

    /// <summary>
    /// Builds the map from the anchored homography, the alignment pattern's module index (its
    /// centre is at <paramref name="alignmentIndex"/> + 0.5 on both axes) and the walked centres of
    /// modules 7 to n − 8 on row 6 and column 6. Null when the walks don't have n − 14 centres.
    /// </summary>
    public static TimingCorrectedMap? Create(Homography anchored, int n, double alignmentIndex, (double X, double Y)[] rowCentres, (double X, double Y)[] columnCentres)
    {
        if (rowCentres.Length != n - 14 || columnCentres.Length != n - 14 || alignmentIndex <= 7)
        {
            return null;
        }

        (double X, double Y)[] row = new (double X, double Y)[n - 14];
        (double X, double Y)[] column = new (double X, double Y)[n - 14];
        for (int k = 0; k < n - 14; k++)
        {
            (double X, double Y) r = anchored.Map(k + 7.5, 6.5);
            row[k] = (rowCentres[k].X - r.X, rowCentres[k].Y - r.Y);
            (double X, double Y) c = anchored.Map(6.5, k + 7.5);
            column[k] = (columnCentres[k].X - c.X, columnCentres[k].Y - c.Y);
        }

        return new TimingCorrectedMap(anchored, n, alignmentIndex + 0.5, row, column);
    }

    /// <inheritdoc/>
    public (double X, double Y) Map(double u, double v)
    {
        (double X, double Y) p = _anchored.Map(u, v);
        (double X, double Y) along = Residual(_rowResidual, u);
        (double X, double Y) down = Residual(_columnResidual, v);
        double rowWeight = Weight(v);
        double columnWeight = Weight(u);
        return (p.X + (along.X * rowWeight) + (down.X * columnWeight), p.Y + (along.Y * rowWeight) + (down.Y * columnWeight));
    }

    // 1 on the timing pattern (index 6.5), falling linearly to 0 at the alignment pattern's index.
    private double Weight(double t) => Math.Clamp((_fade - t) / (_fade - 6.5), 0, 1);

    // The residual at position t along a timing pattern: measured at 7.5 .. n − 7.5, zero from
    // the finders' outer rings outwards (t ≤ 6.5 and t ≥ n − 6.5), linear in between. Being zero
    // at 6.5 keeps the two corrections apart: on row 6 the column correction is zero, and on
    // column 6 the row correction is, so the map passes through every walked module.
    private (double X, double Y) Residual((double X, double Y)[] residuals, double t)
    {
        double first = 7.5;
        double last = _n - 7.5;
        if (t <= 6.5 || t >= _n - 6.5)
        {
            return (0, 0);
        }

        if (t < first)
        {
            double w = t - 6.5;
            return (residuals[0].X * w, residuals[0].Y * w);
        }

        if (t > last)
        {
            double w = _n - 6.5 - t;
            return (residuals[^1].X * w, residuals[^1].Y * w);
        }

        double index = t - first;
        int i = Math.Min((int)index, residuals.Length - 2);
        double f = index - i;
        return ((residuals[i].X * (1 - f)) + (residuals[i + 1].X * f), (residuals[i].Y * (1 - f)) + (residuals[i + 1].Y * f));
    }
}
