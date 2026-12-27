using System;

namespace Chuvadi.Barcodes.Decoders.Geometry;

/// <summary>
/// A homography plus a displacement field measured at the alignment patterns (Rule 5 B-44,
/// versions ≥ 7). TRACE §10.
/// </summary>
/// <remarks>
/// The alignment patterns sit on a lattice of module coordinates c₀ … c_k (both axes). At each
/// lattice node the measured image position minus the homography's prediction is a
/// displacement; nodes without a pattern (the three finder corners) or where no pattern was
/// found take displacement 0 or the mean of the found neighbours. A point between nodes gets
/// the bilinear blend of its cell's four displacements (constant beyond the outer nodes).
/// This corrects the gradual drift that one homography leaves on large or slightly bent
/// symbols, without changing the map at the finder centres.
/// </remarks>
internal sealed class LatticeCorrectedMap : IModuleMap
{
    private readonly Homography _base;
    private readonly double[] _nodes;
    private readonly (double X, double Y)[,] _shift;

    public LatticeCorrectedMap(Homography basis, double[] nodes, (double X, double Y)[,] shift)
    {
        _base = basis;
        _nodes = nodes;
        _shift = shift;
    }

    public (double X, double Y) Map(double u, double v)
    {
        (double x, double y) = _base.Map(u, v);
        (int i, double fu) = Cell(u);
        (int j, double fv) = Cell(v);
        (double X, double Y) a = _shift[j, i];
        (double X, double Y) b = _shift[j, i + 1];
        (double X, double Y) c = _shift[j + 1, i];
        (double X, double Y) d = _shift[j + 1, i + 1];
        double dx = (((a.X * (1 - fu)) + (b.X * fu)) * (1 - fv)) + (((c.X * (1 - fu)) + (d.X * fu)) * fv);
        double dy = (((a.Y * (1 - fu)) + (b.Y * fu)) * (1 - fv)) + (((c.Y * (1 - fu)) + (d.Y * fu)) * fv);
        return (x + dx, y + dy);
    }

    private (int Index, double Fraction) Cell(double t)
    {
        if (t <= _nodes[0])
        {
            return (0, 0);
        }

        for (int i = 0; i < _nodes.Length - 1; i++)
        {
            if (t <= _nodes[i + 1])
            {
                return (i, (t - _nodes[i]) / (_nodes[i + 1] - _nodes[i]));
            }
        }

        return (_nodes.Length - 2, 1);
    }

    /// <summary>
    /// Measures every alignment pattern near its predicted place (±2 modules) and builds the
    /// corrected map; null when fewer than half the patterns are found.
    /// </summary>
    public static LatticeCorrectedMap? Measure(Homography basis, ReadOnlySpan<int> centres, Func<(double X, double Y), (double X, double Y), (double X, double Y), (double X, double Y)?> find)
    {
        int k = centres.Length;
        double[] nodes = new double[k];
        for (int i = 0; i < k; i++)
        {
            nodes[i] = centres[i] + 0.5;
        }

        (double X, double Y)[,] shift = new (double, double)[k, k];
        bool[,] known = new bool[k, k];
        int expected = 0;
        int found = 0;
        for (int j = 0; j < k; j++)
        {
            for (int i = 0; i < k; i++)
            {
                bool finderCorner = (i == 0 && j == 0) || (i == k - 1 && j == 0) || (i == 0 && j == k - 1);
                if (finderCorner)
                {
                    known[j, i] = true;
                    continue;
                }

                expected++;
                (double X, double Y) predicted = basis.Map(nodes[i], nodes[j]);
                (double X, double Y) au = Subtract(basis.Map(nodes[i] + 1, nodes[j]), predicted);
                (double X, double Y) av = Subtract(basis.Map(nodes[i], nodes[j] + 1), predicted);
                if (find(predicted, au, av) is (double, double) actual)
                {
                    shift[j, i] = (actual.X - predicted.X, actual.Y - predicted.Y);
                    known[j, i] = true;
                    found++;
                }
            }
        }

        if (found * 2 < expected)
        {
            return null;
        }

        // Unknown nodes: mean of known 4-neighbours, repeated until filled.
        for (int pass = 0; pass < 2 * k; pass++)
        {
            bool changed = false;
            for (int j = 0; j < k; j++)
            {
                for (int i = 0; i < k; i++)
                {
                    if (known[j, i])
                    {
                        continue;
                    }

                    double sx = 0;
                    double sy = 0;
                    int n = 0;
                    foreach ((int di, int dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int ii = i + di;
                        int jj = j + dj;
                        if (ii >= 0 && jj >= 0 && ii < k && jj < k && known[jj, ii])
                        {
                            sx += shift[jj, ii].X;
                            sy += shift[jj, ii].Y;
                            n++;
                        }
                    }

                    if (n > 0)
                    {
                        shift[j, i] = (sx / n, sy / n);
                        known[j, i] = true;
                        changed = true;
                    }
                }
            }

            if (!changed)
            {
                break;
            }
        }

        return new LatticeCorrectedMap(basis, nodes, shift);
    }

    private static (double X, double Y) Subtract((double X, double Y) a, (double X, double Y) b) => (a.X - b.X, a.Y - b.Y);
}
