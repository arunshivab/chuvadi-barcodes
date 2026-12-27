using System;
using System.Collections.Generic;
using System.Threading;

namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>Finds finder patterns as nested components (Rule 5 B-42).</summary>
/// <remarks>
/// <para>
/// A finder pattern is a 7 × 7 dark ring (24 modules) around a light ring around a 3 × 3 dark
/// core (9 modules), surrounded by a light separator. So the ring and the core are two separate
/// dark components whose centroids coincide, with core area / ring area = 9 / 24. Area ratios
/// survive rotation, scaling and shear, which keeps this test geometry-independent.
/// </para>
/// <para>
/// Each such pair is confirmed with run lengths along the row and the column through the
/// centre: ring, light, core, light, ring in proportions 1 : 1 : 3 : 1 : 1 (the same
/// geometry, cut by a line). The derivation is in TRACE §10.
/// </para>
/// <para>
/// Working memory (L-11, D-038): the components kept, their spatial grid, the candidates found
/// and the caller's copy of them are planned with <see cref="PlannedBytes"/> from the number of
/// components (every candidate comes from a different component) and checked against
/// MaxWorkingBytes before the grid is built.
/// </para>
/// </remarks>
internal static class FinderDetector
{
    /// <summary>
    /// Planned bytes per component: the component kept (72), its grid cell (208, as in grouping),
    /// one candidate and its list slot (80) and the caller's copy of that candidate (80).
    /// </summary>
    internal const long BytesPerComponent = 440;

    private const double IdealRatio = 9.0 / 24.0;

    /// <summary>An upper bound on the bytes this stage keeps for this many components.</summary>
    internal static long PlannedBytes(long components) => BytesPerComponent * components;

    public static List<FinderCandidate> Find(GreyImage image, BlockThreshold threshold, bool inverted, ReadLimits limits, CancellationToken cancellationToken) =>
        Find(image, threshold, inverted, limits, cancellationToken, out _);

    /// <summary>Finds candidates and reports the planned working bytes of labelling plus this stage.</summary>
    public static List<FinderCandidate> Find(GreyImage image, BlockThreshold threshold, bool inverted, ReadLimits limits, CancellationToken cancellationToken, out long plannedBytes)
    {
        List<Blob> blobs = RunLabeller.Label(image, threshold, inverted, 4, limits, cancellationToken, out long labelling);
        limits.RequireWorkingBytes(PlannedBytes(blobs.Count));
        plannedBytes = labelling + PlannedBytes(blobs.Count);
        Dictionary<(int, int), List<int>> grid = [];
        const int Cell = 16;
        for (int i = 0; i < blobs.Count; i++)
        {
            (int, int) key = ((int)(blobs[i].CentreX / Cell), (int)(blobs[i].CentreY / Cell));
            if (!grid.TryGetValue(key, out List<int>? list))
            {
                list = [];
                grid[key] = list;
            }

            list.Add(i);
        }

        List<FinderCandidate> found = [];
        for (int r = 0; r < blobs.Count; r++)
        {
            if ((r & 255) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            Blob ring = blobs[r];
            if (ring.Area < 24 || ring.Width < 5 || ring.Height < 5)
            {
                continue;
            }

            double aspect = (double)Math.Max(ring.Width, ring.Height) / Math.Min(ring.Width, ring.Height);
            if (aspect > 3)
            {
                continue;
            }

            double module = Math.Sqrt(ring.Area / 24.0);
            double tolerance = (0.6 * module) + 1;
            FinderCandidate? best = null;
            int cx0 = (int)((ring.CentreX - tolerance) / Cell);
            int cx1 = (int)((ring.CentreX + tolerance) / Cell);
            int cy0 = (int)((ring.CentreY - tolerance) / Cell);
            int cy1 = (int)((ring.CentreY + tolerance) / Cell);
            for (int gy = cy0; gy <= cy1; gy++)
            {
                for (int gx = cx0; gx <= cx1; gx++)
                {
                    if (!grid.TryGetValue((gx, gy), out List<int>? list))
                    {
                        continue;
                    }

                    foreach (int c in list)
                    {
                        if (c == r)
                        {
                            continue;
                        }

                        FinderCandidate? candidate = Check(image, threshold, inverted, ring, blobs[c], tolerance);
                        if (candidate is not null && (best is null || candidate.Score < best.Score))
                        {
                            best = candidate;
                        }
                    }
                }
            }

            if (best is not null)
            {
                found.Add(best);
            }
        }

        found.Sort((a, b) => a.Score != b.Score ? a.Score.CompareTo(b.Score) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        return found;
    }

    private static FinderCandidate? Check(GreyImage image, BlockThreshold threshold, bool inverted, Blob ring, Blob core, double tolerance)
    {
        double dx = core.CentreX - ring.CentreX;
        double dy = core.CentreY - ring.CentreY;
        if ((dx * dx) + (dy * dy) > tolerance * tolerance)
        {
            return null;
        }

        if (core.MinX <= ring.MinX || core.MaxX >= ring.MaxX || core.MinY <= ring.MinY || core.MaxY >= ring.MaxY)
        {
            return null;
        }

        double ratio = (double)core.Area / ring.Area;
        if (ratio < 0.18 || ratio > 0.8)
        {
            return null;
        }

        double x = ((ring.SumX + core.SumX) / (ring.Area + core.Area));
        double y = ((ring.SumY + core.SumY) / (ring.Area + core.Area));
        double horizontal = RunError(image, threshold, inverted, (int)x, (int)y, 1, 0);
        double vertical = RunError(image, threshold, inverted, (int)x, (int)y, 0, 1);
        if (horizontal < 0 || vertical < 0)
        {
            return null;
        }

        double module = Math.Sqrt((ring.Area + core.Area) / 33.0);
        double score = (Math.Abs(ratio - IdealRatio) / IdealRatio) + horizontal + vertical;
        return new FinderCandidate(x, y, module, score);
    }

    /// <summary>
    /// Walks from the centre in both directions and measures core, light and ring runs.
    /// Returns −1 if the 1:1:3:1:1 pattern isn't there, else the mean relative deviation.
    /// </summary>
    private static double RunError(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y, int stepX, int stepY)
    {
        if (!Dark(image, threshold, inverted, x, y))
        {
            return -1;
        }

        Span<int> forward = stackalloc int[3];
        Span<int> backward = stackalloc int[3];
        if (!Runs(image, threshold, inverted, x, y, stepX, stepY, forward) || !Runs(image, threshold, inverted, x, y, -stepX, -stepY, backward))
        {
            return -1;
        }

        // forward[0] and backward[0] both include the centre pixel.
        double core = forward[0] + backward[0] - 1;
        double total = core + forward[1] + forward[2] + backward[1] + backward[2];
        double unit = total / 7.0;
        if (unit < 0.7)
        {
            return -1;
        }

        double error = Math.Abs((core / unit) - 3) / 3;
        foreach (int run in new[] { forward[1], forward[2], backward[1], backward[2] })
        {
            double e = Math.Abs((run / unit) - 1);
            if (e > 0.75)
            {
                return -1;
            }

            error += e;
        }

        return Math.Abs((core / unit) - 3) > 1.5 ? -1 : error / 5;
    }

    private static bool Runs(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y, int stepX, int stepY, Span<int> runs)
    {
        bool expectDark = true;
        int run = 0;
        int k = 0;
        int limit = Math.Max(image.Width, image.Height);
        for (int i = 0; i < limit; i++)
        {
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                break;
            }

            bool dark = Dark(image, threshold, inverted, x, y);
            if (dark == expectDark)
            {
                run++;
            }
            else
            {
                runs[k++] = run;
                if (k == 3)
                {
                    return true;
                }

                expectDark = !expectDark;
                run = 1;
            }

            x += stepX;
            y += stepY;
        }

        return false;
    }

    private static bool Dark(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y) =>
        RunLabeller.Foreground(image[x, y], threshold.Threshold(x, y), inverted);
}
