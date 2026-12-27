using System;

namespace Chuvadi.Barcodes.Decoders.Geometry;

/// <summary>A projective map from module space (u, v) to image space (x, y).</summary>
/// <remarks>
/// x = (h0·u + h1·v + h2) / (h6·u + h7·v + 1), y = (h3·u + h4·v + h5) / (h6·u + h7·v + 1),
/// the definition of a plane projective transform with the last entry normalised to 1.
/// Four correspondences give eight linear equations (each multiplied out by the
/// denominator), solved by Gaussian elimination with partial pivoting. Derived in TRACE §10.
/// </remarks>
internal sealed class Homography : IModuleMap
{
    private readonly double[] _h;

    private Homography(double[] h)
    {
        _h = h;
    }

    /// <summary>Builds the map taking each <paramref name="from"/> point to the matching <paramref name="to"/> point; null when degenerate.</summary>
    public static Homography? FromPoints(ReadOnlySpan<(double U, double V)> from, ReadOnlySpan<(double X, double Y)> to)
    {
        double[,] a = new double[8, 9];
        for (int k = 0; k < 4; k++)
        {
            (double u, double v) = from[k];
            (double x, double y) = to[k];
            int r = 2 * k;
            a[r, 0] = u;
            a[r, 1] = v;
            a[r, 2] = 1;
            a[r, 6] = -u * x;
            a[r, 7] = -v * x;
            a[r, 8] = x;
            a[r + 1, 3] = u;
            a[r + 1, 4] = v;
            a[r + 1, 5] = 1;
            a[r + 1, 6] = -u * y;
            a[r + 1, 7] = -v * y;
            a[r + 1, 8] = y;
        }

        return Solve(a);
    }

    /// <summary>
    /// The least-squares map through five or more correspondences (TRACE §15, B-48 (2)): the same
    /// eight linear equations per point as <see cref="FromPoints"/>, summed into the 8 × 8 normal
    /// equations AᵀA·h = Aᵀb. The image points are taken relative to their centroid for
    /// conditioning, and the shift is put back into the coefficients. Null when degenerate.
    /// </summary>
    public static Homography? FitLeastSquares(ReadOnlySpan<(double U, double V)> from, ReadOnlySpan<(double X, double Y)> to)
    {
        if (from.Length != to.Length || from.Length < 4)
        {
            return null;
        }

        double cx = 0;
        double cy = 0;
        foreach ((double x, double y) in to)
        {
            cx += x;
            cy += y;
        }

        cx /= to.Length;
        cy /= to.Length;
        double[,] a = new double[8, 9];
        Span<double> row = stackalloc double[9];
        for (int k = 0; k < from.Length; k++)
        {
            (double u, double v) = from[k];
            double x = to[k].X - cx;
            double y = to[k].Y - cy;
            for (int eq = 0; eq < 2; eq++)
            {
                row.Clear();
                if (eq == 0)
                {
                    row[0] = u;
                    row[1] = v;
                    row[2] = 1;
                    row[6] = -u * x;
                    row[7] = -v * x;
                    row[8] = x;
                }
                else
                {
                    row[3] = u;
                    row[4] = v;
                    row[5] = 1;
                    row[6] = -u * y;
                    row[7] = -v * y;
                    row[8] = y;
                }

                for (int i = 0; i < 8; i++)
                {
                    for (int j = 0; j < 9; j++)
                    {
                        a[i, j] += row[i] * row[j];
                    }
                }
            }
        }

        if (Solve(a) is not Homography centred)
        {
            return null;
        }

        // x' = x + cx: (h0 + cx·h6)u + (h1 + cx·h7)v + (h2 + cx) over the same denominator; likewise y.
        double[] h = centred._h;
        return new Homography([h[0] + (cx * h[6]), h[1] + (cx * h[7]), h[2] + cx, h[3] + (cy * h[6]), h[4] + (cy * h[7]), h[5] + cy, h[6], h[7]]);
    }

    /// <summary>Gaussian elimination with partial pivoting on an 8 × 9 augmented system; null when singular.</summary>
    private static Homography? Solve(double[,] a)
    {
        for (int col = 0; col < 8; col++)
        {
            int pivot = col;
            for (int r = col + 1; r < 8; r++)
            {
                if (Math.Abs(a[r, col]) > Math.Abs(a[pivot, col]))
                {
                    pivot = r;
                }
            }

            if (Math.Abs(a[pivot, col]) < 1e-12)
            {
                return null;
            }

            if (pivot != col)
            {
                for (int c = 0; c < 9; c++)
                {
                    (a[col, c], a[pivot, c]) = (a[pivot, c], a[col, c]);
                }
            }

            for (int r = 0; r < 8; r++)
            {
                if (r == col)
                {
                    continue;
                }

                double f = a[r, col] / a[col, col];
                if (f == 0)
                {
                    continue;
                }

                for (int c = col; c < 9; c++)
                {
                    a[r, c] -= f * a[col, c];
                }
            }
        }

        double[] h = new double[8];
        for (int i = 0; i < 8; i++)
        {
            h[i] = a[i, 8] / a[i, i];
        }

        return new Homography(h);
    }

    /// <summary>The affine map sending module points p0, p1, p2 to image points q0, q1, q2.</summary>
    public static Homography? Affine((double U, double V) p0, (double U, double V) p1, (double U, double V) p2, (double X, double Y) q0, (double X, double Y) q1, (double X, double Y) q2)
    {
        // A fourth correspondence that keeps the map affine: p1 + p2 − p0 ↦ q1 + q2 − q0.
        return FromPoints(
            [p0, p1, p2, (p1.U + p2.U - p0.U, p1.V + p2.V - p0.V)],
            [q0, q1, q2, (q1.X + q2.X - q0.X, q1.Y + q2.Y - q0.Y)]);
    }

    public (double X, double Y) Map(double u, double v)
    {
        double w = (_h[6] * u) + (_h[7] * v) + 1;
        return (((_h[0] * u) + (_h[1] * v) + _h[2]) / w, ((_h[3] * u) + (_h[4] * v) + _h[5]) / w);
    }
}
