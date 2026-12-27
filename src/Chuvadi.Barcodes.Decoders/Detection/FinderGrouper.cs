using System;
using System.Collections.Generic;
using System.Threading;

namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>Groups finder candidates into probable QR symbols (Rule 5 B-43, bounded by L-3, L-10 and L-11).</summary>
/// <remarks>
/// <para>
/// The three finder centres of a QR symbol form a right isosceles triangle whose legs are
/// 4V + 10 modules (finder centres sit 3.5 modules in from the edges of a 4V + 17 grid), so 14
/// to 170 modules. A pair is kept only if the two module sizes agree within MaxModuleSizeRatio (2×, T5-17) and its length
/// in modules is in that range (±25 % for estimation error). For a kept pair, the third finder
/// must lie near one of six points: the pair as a leg (either end, either side) or as the
/// hypotenuse (either side). Those are looked up in a spatial grid. Every pair test and every
/// triple scored counts against MaxGroupingEvaluations; grouping stops when it's reached.
/// </para>
/// <para>
/// Working memory (L-11, D-038): the grid, the set of triples already scored and the list of
/// triples kept are planned with <see cref="PlannedBytes"/>, an upper bound on what they allocate.
/// The plan is checked against MaxWorkingBytes before the grid is built and again each time
/// another 65,536 triples have been scored, whatever MaxFinderCandidates and
/// MaxGroupingEvaluations are set to.
/// </para>
/// </remarks>
internal static class FinderGrouper
{
    /// <summary>
    /// Planned bytes per candidate: one grid cell. A dictionary slot is 28 bytes; prime-table growth
    /// can leave capacity at 2.4 times the count and every size on the way is allocated, so 5 × 28;
    /// plus the cell's list object and first array (64).
    /// </summary>
    internal const long CandidateBytes = 208;

    /// <summary>Planned bytes per triple scored: one 24-byte slot of the set of triples already seen, times 5 for prime-table growth.</summary>
    internal const long ScoredBytes = 120;

    /// <summary>Planned bytes per triple kept: the object (40) and its list slot (8, times 4 for doubling).</summary>
    internal const long KeptBytes = 72;

    /// <summary>The number of scored triples between two checks of the memory plan.</summary>
    private const int CheckEvery = 65_536;

    public static List<FinderTriple> Group(IReadOnlyList<FinderCandidate> candidates, ReadLimits limits, CancellationToken cancellationToken) =>
        Group(candidates, limits, cancellationToken, out _);

    public static List<FinderTriple> Group(IReadOnlyList<FinderCandidate> candidates, ReadLimits limits, CancellationToken cancellationToken, out GroupingStats stats)
    {
        int count = Math.Min(candidates.Count, limits.MaxFinderCandidates);
        limits.RequireWorkingBytes(PlannedBytes(count, CheckEvery, CheckEvery));
        double cell = 32;
        for (int i = 0; i < count; i++)
        {
            cell = Math.Max(cell, candidates[i].ModuleSize * 8);
        }

        Dictionary<(int, int), List<int>> grid = [];
        for (int i = 0; i < count; i++)
        {
            (int, int) key = ((int)Math.Floor(candidates[i].X / cell), (int)Math.Floor(candidates[i].Y / cell));
            if (!grid.TryGetValue(key, out List<int>? list))
            {
                list = [];
                grid[key] = list;
            }

            list.Add(i);
        }

        long evaluations = 0;
        long budget = limits.MaxGroupingEvaluations;
        HashSet<(int, int, int)> seen = [];
        List<FinderTriple> triples = [];
        for (int a = 0; a < count; a++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (int b = a + 1; b < count; b++)
            {
                if (evaluations == budget)
                {
                    return Done(count, evaluations, seen, triples, out stats);
                }

                evaluations++;
                FinderCandidate p = candidates[a];
                FinderCandidate q = candidates[b];
                if (!SizesAgree(p, q))
                {
                    continue;
                }

                double dx = q.X - p.X;
                double dy = q.Y - p.Y;
                double length = Math.Sqrt((dx * dx) + (dy * dy));
                double modules = length / ((p.ModuleSize + q.ModuleSize) / 2);
                if (modules < 14 * 0.75 || modules > 170 * 1.25 * Math.Sqrt(2))
                {
                    continue;
                }

                // Perpendicular of the same length.
                double px = -dy;
                double py = dx;
                Span<(double X, double Y)> targets =
                [
                    (p.X + px, p.Y + py), (p.X - px, p.Y - py),
                    (q.X + px, q.Y + py), (q.X - px, q.Y - py),
                    (((p.X + q.X) / 2) + (px / 2), ((p.Y + q.Y) / 2) + (py / 2)),
                    (((p.X + q.X) / 2) - (px / 2), ((p.Y + q.Y) / 2) - (py / 2)),
                ];
                double radius = 0.3 * length;
                foreach ((double tx, double ty) in targets)
                {
                    int gx0 = (int)Math.Floor((tx - radius) / cell);
                    int gx1 = (int)Math.Floor((tx + radius) / cell);
                    int gy0 = (int)Math.Floor((ty - radius) / cell);
                    int gy1 = (int)Math.Floor((ty + radius) / cell);
                    for (int gy = gy0; gy <= gy1; gy++)
                    {
                        for (int gx = gx0; gx <= gx1; gx++)
                        {
                            if (!grid.TryGetValue((gx, gy), out List<int>? list))
                            {
                                continue;
                            }

                            foreach (int c in list)
                            {
                                if (c == a || c == b)
                                {
                                    continue;
                                }

                                FinderCandidate r = candidates[c];
                                double ex = r.X - tx;
                                double ey = r.Y - ty;
                                if ((ex * ex) + (ey * ey) > radius * radius || !SizesAgree(p, r) || !SizesAgree(q, r))
                                {
                                    continue;
                                }

                                (int k0, int k1, int k2) = Ordered(a, b, c);
                                if (!seen.Add((k0, k1, k2)))
                                {
                                    continue;
                                }

                                if (seen.Count % CheckEvery == 0)
                                {
                                    limits.RequireWorkingBytes(PlannedBytes(count, seen.Count + CheckEvery, triples.Count + CheckEvery));
                                }

                                if (evaluations == budget)
                                {
                                    return Done(count, evaluations, seen, triples, out stats);
                                }

                                evaluations++;
                                FinderTriple? triple = Score(candidates, k0, k1, k2);
                                if (triple is not null)
                                {
                                    triples.Add(triple);
                                }
                            }
                        }
                    }
                }
            }
        }

        return Done(count, evaluations, seen, triples, out stats);
    }

    /// <summary>An upper bound on the bytes grouping allocates for this many candidates, scored triples and kept triples.</summary>
    internal static long PlannedBytes(long candidates, long scored, long kept) =>
        (CandidateBytes * candidates) + (ScoredBytes * scored) + (KeptBytes * kept);

    private static List<FinderTriple> Done(int count, long evaluations, HashSet<(int, int, int)> seen, List<FinderTriple> triples, out GroupingStats stats)
    {
        stats = new GroupingStats(evaluations, count, PlannedBytes(count, seen.Count, triples.Count));
        return Sorted(triples);
    }

    private static (int, int, int) Ordered(int a, int b, int c)
    {
        if (a > b)
        {
            (a, b) = (b, a);
        }

        if (b > c)
        {
            (b, c) = (c, b);
        }

        if (a > b)
        {
            (a, b) = (b, a);
        }

        return (a, b, c);
    }

    private static List<FinderTriple> Sorted(List<FinderTriple> triples)
    {
        triples.Sort((x, y) => x.Score != y.Score ? x.Score.CompareTo(y.Score)
            : x.TopLeft != y.TopLeft ? x.TopLeft.CompareTo(y.TopLeft)
            : x.TopRight != y.TopRight ? x.TopRight.CompareTo(y.TopRight)
            : x.BottomLeft.CompareTo(y.BottomLeft));
        return triples;
    }

    /// <summary>
    /// Two finders of one symbol may differ in measured module size by up to this factor (T5-17,
    /// D-933). It was 1.5; under 30–45° tilt at close range the near finder of a photographed
    /// code measured 1.53–1.54 times the far one, and its triple was rejected. 2.0 read 41 more
    /// tilted QR codes of 4,480 on the camera corpus, with no wrong reads and no measurable time;
    /// 2.5 read only 2 more.
    /// </summary>
    private const double MaxModuleSizeRatio = 2.0;

    private static bool SizesAgree(FinderCandidate p, FinderCandidate q) =>
        Math.Max(p.ModuleSize, q.ModuleSize) <= MaxModuleSizeRatio * Math.Min(p.ModuleSize, q.ModuleSize);

    /// <summary>The corner is opposite the longest side; it must be near 90° with legs of similar length.</summary>
    private static FinderTriple? Score(IReadOnlyList<FinderCandidate> c, int i, int j, int k)
    {
        int corner = -1;
        double longest = -1;
        for (int t = 0; t < 3; t++)
        {
            FinderCandidate u = c[Pick(t + 1, i, j, k)];
            FinderCandidate v = c[Pick(t + 2, i, j, k)];
            double d = Distance(u, v);
            if (d > longest)
            {
                longest = d;
                corner = t;
            }
        }

        int centre = Pick(corner, i, j, k);
        FinderCandidate o = c[centre];
        int first = Pick(corner + 1, i, j, k);
        int second = Pick(corner + 2, i, j, k);
        double ax = c[first].X - o.X;
        double ay = c[first].Y - o.Y;
        double bx = c[second].X - o.X;
        double by = c[second].Y - o.Y;
        double la = Math.Sqrt((ax * ax) + (ay * ay));
        double lb = Math.Sqrt((bx * bx) + (by * by));
        double cos = ((ax * bx) + (ay * by)) / (la * lb);
        double legs = Math.Max(la, lb) / Math.Min(la, lb);
        if (Math.Abs(cos) > 0.45 || legs > 1.7)
        {
            return null;
        }

        double mean = (o.ModuleSize + c[first].ModuleSize + c[second].ModuleSize) / 3;
        double spread = (Math.Max(o.ModuleSize, Math.Max(c[first].ModuleSize, c[second].ModuleSize)) - Math.Min(o.ModuleSize, Math.Min(c[first].ModuleSize, c[second].ModuleSize))) / mean;
        // Geometry first; among equal fits the more compact triple first (symbols nest finders
        // closer together than finders of neighbouring symbols do).
        double score = (4 * Math.Abs(cos)) + (4 * (legs - 1)) + (2 * spread) + ((o.Score + c[first].Score + c[second].Score) / 3) + (Math.Max(la, lb) / mean / 1000);

        // With y pointing down, top-right → bottom-left turns clockwise when the cross product is positive.
        double cross = (ax * by) - (ay * bx);
        return cross > 0 ? new FinderTriple(centre, first, second, score) : new FinderTriple(centre, second, first, score);
    }

    /// <summary>The <paramref name="slot"/>-th (mod 3) of the three indices, in the order given.</summary>
    private static int Pick(int slot, int i, int j, int k) => (slot % 3) switch
    {
        0 => i,
        1 => j,
        _ => k,
    };

    private static double Distance(FinderCandidate u, FinderCandidate v)
    {
        double dx = u.X - v.X;
        double dy = u.Y - v.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }
}
