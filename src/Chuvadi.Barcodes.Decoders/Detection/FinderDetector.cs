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
/// Core-led confirmation (0.2.0 T2-1): blur can close the light separator, so the ring joins
/// neighbouring dark modules and the ring–core pair fails its area and shape tests. The run test
/// stays inside the finder, so a solid, square-ish component that no ring claimed as its core
/// becomes a candidate when the run test passes on both axes through its centre. Its score
/// carries <see cref="CoreLedPenalty"/>, so ring-confirmed candidates rank first.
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
    /// one candidate and its list slot (80), the caller's copy of that candidate (80), its
    /// claimed flag for core-led confirmation (1, T2-1). (The T2-3 retries are bounded by L-4 and
    /// the rejection cap, not by the number of components; D-045.)
    /// </summary>
    internal const long BytesPerComponent = 441;

    private const double IdealRatio = 9.0 / 24.0;

    /// <summary>Added to a core-led or leniently confirmed candidate's score, so strictly ring-confirmed candidates rank first within L-3 (T2-1, D-055).</summary>
    private const double CoreLedPenalty = 0.5;

    /// <summary>A core-led component must fill at least this share of its bounding box (a solid square fills 1; a ring about 0.5).</summary>
    private const double MinCoreFill = 0.6;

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
        List<FinderCandidate> deferred = [];
        bool[] claimed = new bool[blobs.Count];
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
            int bestCore = -1;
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

                        FinderCandidate? candidate = Check(image, threshold, inverted, ring, blobs[c], tolerance, false);
                        if (candidate is not null && (best is null || candidate.Score < best.Score))
                        {
                            best = candidate;
                            bestCore = c;
                        }
                    }
                }
            }

            if (best is not null)
            {
                found.Add(best);
                claimed[r] = true;
                claimed[bestCore] = true;
            }
            else if (Lenient(image, threshold, inverted, ring, blobs, grid, tolerance, cx0, cx1, cy0, cy1, r) is FinderCandidate lenient)
            {
                deferred.Add(lenient);
            }
        }

        // T2-1: cores whose ring joined its neighbours.
        int ringConfirmed = found.Count;
        for (int c = 0; c < blobs.Count; c++)
        {
            if ((c & 255) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (claimed[c])
            {
                continue;
            }

            FinderCandidate? candidate = CoreLed(image, threshold, inverted, blobs[c]);
            if (candidate is not null && !Near(found, ringConfirmed, candidate))
            {
                found.Add(candidate);
            }
        }

        // D-055: rings that passed only the lenient run test, where nothing else was found.
        int confirmed = found.Count;
        foreach (FinderCandidate candidate in deferred)
        {
            if (!Near(found, confirmed, candidate))
            {
                found.Add(candidate);
            }
        }

        found.Sort((a, b) => a.Score != b.Score ? a.Score.CompareTo(b.Score) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        return found;
    }

    /// <summary>
    /// The best ring–core pair for <paramref name="ring"/> under the lenient run test (D-055), or
    /// null. Only asked when the strict test confirmed none, and kept only where no strictly
    /// confirmed or core-led candidate lies nearby, so every finder the strict tests found is
    /// unchanged.
    /// </summary>
    private static FinderCandidate? Lenient(GreyImage image, BlockThreshold threshold, bool inverted, Blob ring, List<Blob> blobs, Dictionary<(int, int), List<int>> grid, double tolerance, int cx0, int cx1, int cy0, int cy1, int r)
    {
        FinderCandidate? best = null;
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

                    FinderCandidate? candidate = Check(image, threshold, inverted, ring, blobs[c], tolerance, true);
                    if (candidate is not null && (best is null || candidate.Score < best.Score))
                    {
                        best = candidate;
                    }
                }
            }
        }

        return best;
    }

    private static FinderCandidate? Check(GreyImage image, BlockThreshold threshold, bool inverted, Blob ring, Blob core, double tolerance, bool lenient)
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
        double module = Math.Sqrt((ring.Area + core.Area) / 33.0);
        double horizontal = lenient ? RunErrorNear(image, threshold, inverted, x, y, 1, 0, module, out _) : RunError(image, threshold, inverted, (int)x, (int)y, 1, 0, out _);
        double vertical = lenient ? RunErrorNear(image, threshold, inverted, x, y, 0, 1, module, out _) : RunError(image, threshold, inverted, (int)x, (int)y, 0, 1, out _);
        if (horizontal < 0 || vertical < 0)
        {
            return null;
        }

        double score = (Math.Abs(ratio - IdealRatio) / IdealRatio) + horizontal + vertical + (lenient ? CoreLedPenalty : 0);
        return new FinderCandidate(x, y, module, score);
    }

    /// <summary>A candidate from a core alone: solid, square-ish, and the run test passes on both axes (T2-1).</summary>
    private static FinderCandidate? CoreLed(GreyImage image, BlockThreshold threshold, bool inverted, Blob core)
    {
        if (core.Area < 9 || core.Width < 3 || core.Height < 3)
        {
            return null;
        }

        double aspect = (double)Math.Max(core.Width, core.Height) / Math.Min(core.Width, core.Height);
        if (aspect > 2 || (double)core.Area / ((long)core.Width * core.Height) < MinCoreFill)
        {
            return null;
        }

        double x = core.CentreX;
        double y = core.CentreY;
        double horizontal = RunError(image, threshold, inverted, (int)x, (int)y, 1, 0, out double unitX);
        double vertical = RunError(image, threshold, inverted, (int)x, (int)y, 0, 1, out double unitY);
        if (horizontal < 0 || vertical < 0)
        {
            return null;
        }

        return new FinderCandidate(x, y, (unitX + unitY) / 2, horizontal + vertical + CoreLedPenalty);
    }

    /// <summary>Whether a ring-confirmed candidate already lies within two modules of <paramref name="candidate"/>.</summary>
    private static bool Near(List<FinderCandidate> found, int count, FinderCandidate candidate)
    {
        for (int i = 0; i < count; i++)
        {
            double dx = found[i].X - candidate.X;
            double dy = found[i].Y - candidate.Y;
            double reach = 2 * Math.Max(found[i].ModuleSize, candidate.ModuleSize);
            if ((dx * dx) + (dy * dy) < reach * reach)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The run test through the centre; if it fails, again with one-pixel specks ignored, then on
    /// the two parallel lines 0.6 module to either side, which still cross the core (D-055). Blur
    /// and glare can break the outer ring on one line, or leave a fleck in the core, while the
    /// finder stays whole a little to the side. Returns the first line that passes.
    /// </summary>
    private static double RunErrorNear(GreyImage image, BlockThreshold threshold, bool inverted, double x, double y, int stepX, int stepY, double module, out double unit)
    {
        double error = RunError(image, threshold, inverted, (int)x, (int)y, stepX, stepY, out unit, false);
        if (error >= 0)
        {
            return error;
        }

        int near = Math.Max(1, (int)Math.Round(0.6 * module));
        int far = Math.Max(near + 1, (int)Math.Round(1.0 * module));
        foreach ((int offset, bool specks) in new[] { (0, true), (near, false), (-near, false), (far, false), (-far, false), (near, true), (-near, true), (far, true), (-far, true) })
        {
            int dx = stepY * offset;
            int dy = stepX * offset;
            int px = (int)x + dx;
            int py = (int)y + dy;
            if (!InImage(image, px, py))
            {
                continue;
            }

            error = RunError(image, threshold, inverted, px, py, stepX, stepY, out unit, specks);
            if (error >= 0)
            {
                return error;
            }
        }

        unit = 0;
        return -1;
    }

    /// <summary>
    /// Walks from the centre in both directions and measures core, light and ring runs.
    /// Returns −1 if the 1:1:3:1:1 pattern isn't there, else the mean relative deviation;
    /// <paramref name="unit"/> is the measured module size along the line.
    /// </summary>
    private static double RunError(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y, int stepX, int stepY, out double unit) =>
        RunError(image, threshold, inverted, x, y, stepX, stepY, out unit, false);

    /// <summary>As above; with <paramref name="ignoreSpecks"/>, a one-pixel run inside a run of at least two doesn't end it (D-055).</summary>
    private static double RunError(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y, int stepX, int stepY, out double unit, bool ignoreSpecks)
    {
        unit = 0;
        if (!Dark(image, threshold, inverted, x, y))
        {
            return -1;
        }

        Span<int> forward = stackalloc int[3];
        Span<int> backward = stackalloc int[3];
        if (!Runs(image, threshold, inverted, x, y, stepX, stepY, forward, ignoreSpecks) || !Runs(image, threshold, inverted, x, y, -stepX, -stepY, backward, ignoreSpecks))
        {
            return -1;
        }

        // forward[0] and backward[0] both include the centre pixel.
        double core = forward[0] + backward[0] - 1;
        double total = core + forward[1] + forward[2] + backward[1] + backward[2];
        unit = total / 7.0;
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

    private static bool Runs(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y, int stepX, int stepY, Span<int> runs, bool ignoreSpecks)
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
            if (ignoreSpecks && dark != expectDark && run >= 2 && InImage(image, x + stepX, y + stepY) && Dark(image, threshold, inverted, x + stepX, y + stepY) == expectDark)
            {
                // A one-pixel speck inside a run of at least two (D-055).
                dark = expectDark;
            }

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

    private static bool InImage(GreyImage image, int x, int y) => x >= 0 && y >= 0 && x < image.Width && y < image.Height;

    private static bool Dark(GreyImage image, BlockThreshold threshold, bool inverted, int x, int y) =>
        RunLabeller.Foreground(image[x, y], threshold.Threshold(x, y), inverted);
}
