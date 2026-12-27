using System;
using Chuvadi.Barcodes.Decoders.Detection;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>
/// Measures the direction of a finder pattern's outer edge, to place the fourth corner under
/// perspective (TRACE §10).
/// </summary>
/// <remarks>
/// A projective map sends lines to lines. In module space the symbol's right edge column
/// u = n − 3.5 passes through the top-right finder's centre and runs parallel to that
/// finder's left and right outer edges; the row v = n − 3.5 passes through the bottom-left
/// finder's centre, parallel to its top and bottom edges. So the image of the point
/// (n − 3.5, n − 3.5) is where the two image lines meet. Each edge direction comes from a
/// least-squares line through five edge crossings (luminance crossing the threshold, linearly
/// interpolated) found by walking outwards from the finder centre.
/// </remarks>
internal static class FinderEdges
{
    /// <summary>
    /// Returns the unit direction of the outer edge met when walking from <paramref name="centre"/>
    /// along <paramref name="walk"/> (one module per unit), sampling at five offsets along
    /// <paramref name="across"/>; null if the edge isn't found clearly.
    /// </summary>
    public static (double X, double Y)? EdgeDirection(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, (double X, double Y) walk, (double X, double Y) across)
    {
        Span<double> xs = stackalloc double[5];
        Span<double> ys = stackalloc double[5];
        int count = 0;
        for (int k = -2; k <= 2; k++)
        {
            double sx = centre.X + (0.8 * k * across.X);
            double sy = centre.Y + (0.8 * k * across.Y);
            (double X, double Y)? edge = Crossing(image, threshold, inverted, sx, sy, walk);
            if (edge is (double, double) e)
            {
                xs[count] = e.X;
                ys[count] = e.Y;
                count++;
            }
        }

        if (count < 3)
        {
            return null;
        }

        // Principal direction of the points (covariance eigenvector).
        double mx = 0;
        double my = 0;
        for (int i = 0; i < count; i++)
        {
            mx += xs[i] / count;
            my += ys[i] / count;
        }

        double sxx = 0;
        double syy = 0;
        double sxy = 0;
        for (int i = 0; i < count; i++)
        {
            double dx = xs[i] - mx;
            double dy = ys[i] - my;
            sxx += dx * dx;
            syy += dy * dy;
            sxy += dx * dy;
        }

        double angle = 0.5 * Math.Atan2(2 * sxy, sxx - syy);
        (double X, double Y) direction = (Math.Cos(angle), Math.Sin(angle));

        // Orient it like `across`.
        if ((direction.X * across.X) + (direction.Y * across.Y) < 0)
        {
            direction = (-direction.X, -direction.Y);
        }

        return direction;
    }

    /// <summary>Intersection of the lines p + s·d and q + t·e, or null when nearly parallel.</summary>
    public static (double X, double Y)? Intersect((double X, double Y) p, (double X, double Y) d, (double X, double Y) q, (double X, double Y) e)
    {
        double det = (d.X * e.Y) - (d.Y * e.X);
        if (Math.Abs(det) < 1e-6)
        {
            return null;
        }

        double s = (((q.X - p.X) * e.Y) - ((q.Y - p.Y) * e.X)) / det;
        return (p.X + (s * d.X), p.Y + (s * d.Y));
    }

    /// <summary>Walks from 2.75 to 5 modules out and returns the first dark-to-light crossing (the ring's outer edge, 3.5 modules out).</summary>
    private static (double X, double Y)? Crossing(GreyImage image, BlockThreshold threshold, bool inverted, double sx, double sy, (double X, double Y) walk)
    {
        double length = Math.Sqrt((walk.X * walk.X) + (walk.Y * walk.Y));
        double step = 0.25 / Math.Max(1, length);
        double previous = double.NaN;
        double previousT = 0;
        for (double t = 2.75; t <= 5.0; t += step)
        {
            double x = sx + (t * walk.X);
            double y = sy + (t * walk.Y);
            if (x < 0 || y < 0 || x >= image.Width - 1 || y >= image.Height - 1)
            {
                return null;
            }

            int thr = threshold.Threshold((int)x, (int)y);
            double v = Value(image, x, y) - thr;
            if (inverted)
            {
                v = -v;
            }

            // Dark (v < 0) to light (v ≥ 0).
            if (!double.IsNaN(previous) && previous < 0 && v >= 0)
            {
                double f = previous / (previous - v);
                double at = previousT + (f * (t - previousT));
                return (sx + (at * walk.X), sy + (at * walk.Y));
            }

            previous = v;
            previousT = t;
        }

        return null;
    }

    private static double Value(GreyImage image, double x, double y)
    {
        int x0 = (int)(x - 0.5);
        int y0 = (int)(y - 0.5);
        x0 = Math.Clamp(x0, 0, image.Width - 2);
        y0 = Math.Clamp(y0, 0, image.Height - 2);
        double fx = Math.Clamp(x - 0.5 - x0, 0, 1);
        double fy = Math.Clamp(y - 0.5 - y0, 0, 1);
        return (((image[x0, y0] * (1 - fx)) + (image[x0 + 1, y0] * fx)) * (1 - fy)) + (((image[x0, y0 + 1] * (1 - fx)) + (image[x0 + 1, y0 + 1] * fx)) * fy);
    }
}
