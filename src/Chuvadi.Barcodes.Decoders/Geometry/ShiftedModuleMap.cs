using System;
using Chuvadi.Barcodes.Decoders.Detection;

namespace Chuvadi.Barcodes.Decoders.Geometry;

/// <summary>
/// A map plus a smooth field of small local shifts measured from the image itself (T5-20,
/// crumpled and creased paper). TRACE T5h.
/// </summary>
/// <remarks>
/// <para>
/// A crease moves the modules near it by a fraction of a module, which one homography can't
/// follow: the samples there land on module edges, where the grey value is near the threshold
/// and the decision is a coin toss. In a window of 5 × 5 modules, every 3 modules across the
/// symbol, the shift (in module units, at most 0.4 each way) that puts the sample points on
/// module centres is the one where centres sit farthest from the local threshold and the
/// boundaries between modules nearest it (<see cref="Contrast"/>): a coarse search in steps of
/// 0.2, then a fine one in steps of 0.07 around the best.
/// </para>
/// <para>
/// A window keeps its shift only if it raises that score by at least
/// <see cref="MinimumGain"/> over no shift, so clean areas stay where the base map puts them.
/// A point gets the bilinear blend of the four nearest window shifts (constant beyond the outer
/// windows). The field is measured on first use, so it costs nothing when an earlier grid decodes.
/// </para>
/// </remarks>
internal sealed class ShiftedModuleMap : IModuleMap
{
    /// <summary>The window, in modules.</summary>
    private const int Window = 5;

    /// <summary>The spacing of window centres, in modules.</summary>
    private const int Step = 3;

    /// <summary>The largest shift either way, in modules.</summary>
    private const double MaxShift = 0.4;

    /// <summary>The coarse search step, in modules.</summary>
    private const double CoarseStep = 0.2;

    /// <summary>The fine search step around the best coarse shift, in modules.</summary>
    private const double FineStep = 0.07;

    /// <summary>The smallest rise in <see cref="Contrast"/> (grey levels) that moves a window.</summary>
    private const double MinimumGain = 2.0;

    private readonly GreyImage _image;
    private readonly BlockThreshold _threshold;
    private readonly IModuleMap _base;
    private readonly int _n;
    private (double U, double V)[,]? _shift;
    private int _nodes;

    public ShiftedModuleMap(GreyImage image, BlockThreshold threshold, IModuleMap basis, int n)
    {
        _image = image;
        _threshold = threshold;
        _base = basis;
        _n = n;
    }

    /// <inheritdoc />
    public (double X, double Y) Map(double u, double v)
    {
        _shift ??= Measure();
        (double du, double dv) = Blend(u, v);
        return _base.Map(u + du, v + dv);
    }

    private (double U, double V)[,] Measure()
    {
        _nodes = ((_n - 1) / Step) + 1;
        var shift = new (double U, double V)[_nodes, _nodes];
        for (int j = 0; j < _nodes; j++)
        {
            for (int i = 0; i < _nodes; i++)
            {
                int u0 = Math.Clamp((i * Step) - (Window / 2), 0, _n - Window);
                int v0 = Math.Clamp((j * Step) - (Window / 2), 0, _n - Window);
                double still = Contrast(u0, v0, 0, 0);
                (double U, double V) best = (0, 0);
                double bestScore = still;
                for (double du = -MaxShift; du <= MaxShift + 1e-9; du += CoarseStep)
                {
                    for (double dv = -MaxShift; dv <= MaxShift + 1e-9; dv += CoarseStep)
                    {
                        double score = Contrast(u0, v0, du, dv);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = (du, dv);
                        }
                    }
                }

                (double U, double V) coarse = best;
                for (double du = coarse.U - FineStep; du <= coarse.U + FineStep + 1e-9; du += FineStep)
                {
                    for (double dv = coarse.V - FineStep; dv <= coarse.V + FineStep + 1e-9; dv += FineStep)
                    {
                        if (Math.Abs(du) > MaxShift + 1e-9 || Math.Abs(dv) > MaxShift + 1e-9)
                        {
                            continue;
                        }

                        double score = Contrast(u0, v0, du, dv);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = (du, dv);
                        }
                    }
                }

                shift[i, j] = bestScore - still >= MinimumGain ? best : (0, 0);
            }
        }

        return shift;
    }

    /// <summary>
    /// How well the shifted grid sits on the window's modules: the mean distance from the local
    /// threshold at the module centres, less the mean distance at the boundaries between
    /// neighbouring modules. On the right grid, centres are far from the threshold and boundaries
    /// between unlike modules cross it; a plain area (the quiet zone) scores the same at every
    /// shift, so it can't pull the grid off the symbol.
    /// </summary>
    private double Contrast(int u0, int v0, double du, double dv)
    {
        double centres = 0;
        double edges = 0;
        int edgeCount = 0;
        for (int v = v0; v < v0 + Window; v++)
        {
            for (int u = u0; u < u0 + Window; u++)
            {
                centres += Distance(u + 0.5 + du, v + 0.5 + dv);
                if (u + 1 < u0 + Window)
                {
                    edges += Distance(u + 1 + du, v + 0.5 + dv);
                    edgeCount++;
                }

                if (v + 1 < v0 + Window)
                {
                    edges += Distance(u + 0.5 + du, v + 1 + dv);
                    edgeCount++;
                }
            }
        }

        return (centres / (Window * Window)) - (edges / edgeCount);
    }

    private double Distance(double u, double v)
    {
        (double x, double y) = _base.Map(u, v);
        int xi = Math.Clamp((int)x, 0, _image.Width - 1);
        int yi = Math.Clamp((int)y, 0, _image.Height - 1);
        return Math.Abs(Bilinear(x, y) - _threshold.Threshold(xi, yi));
    }

    private (double U, double V) Blend(double u, double v)
    {
        double gx = Math.Clamp((u - 0.5) / Step, 0, _nodes - 1);
        double gy = Math.Clamp((v - 0.5) / Step, 0, _nodes - 1);
        int i0 = Math.Min((int)gx, _nodes - 1);
        int j0 = Math.Min((int)gy, _nodes - 1);
        int i1 = Math.Min(i0 + 1, _nodes - 1);
        int j1 = Math.Min(j0 + 1, _nodes - 1);
        double fx = gx - i0;
        double fy = gy - j0;
        (double U, double V)[,] s = _shift!;
        double du = (((s[i0, j0].U * (1 - fx)) + (s[i1, j0].U * fx)) * (1 - fy)) + (((s[i0, j1].U * (1 - fx)) + (s[i1, j1].U * fx)) * fy);
        double dv = (((s[i0, j0].V * (1 - fx)) + (s[i1, j0].V * fx)) * (1 - fy)) + (((s[i0, j1].V * (1 - fx)) + (s[i1, j1].V * fx)) * fy);
        return (du, dv);
    }

    private double Bilinear(double x, double y)
    {
        int x0 = Math.Clamp((int)Math.Floor(x), 0, _image.Width - 1);
        int y0 = Math.Clamp((int)Math.Floor(y), 0, _image.Height - 1);
        int x1 = Math.Min(x0 + 1, _image.Width - 1);
        int y1 = Math.Min(y0 + 1, _image.Height - 1);
        double fx = Math.Clamp(x - x0, 0, 1);
        double fy = Math.Clamp(y - y0, 0, 1);
        double top = (_image[x0, y0] * (1 - fx)) + (_image[x1, y0] * fx);
        double bottom = (_image[x0, y1] * (1 - fx)) + (_image[x1, y1] * fx);
        return (top * (1 - fy)) + (bottom * fy);
    }
}
