using System;
using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.Geometry;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>Finds the orientation, size and module grid of a Micro QR symbol around one finder (Rule 5 B-52). TRACE §13.</summary>
/// <remarks>
/// <para>
/// Orientation: the distance from the finder centre to its outer edge, measured along rays
/// all round, is smallest across the edges and largest towards the corners. The axis angle θ
/// minimises r(θ) + r(θ + 90°) + r(θ + 180°) + r(θ + 270°); the module size along each axis is
/// the edge-to-edge width ÷ 7.
/// </para>
/// <para>
/// Which way the symbol extends, and its size: the timing patterns run from module 8 to the
/// edge along row 0 and column 0, dark on even modules, with light quiet zone beyond. Each of
/// the 8 axis choices (4 rotations, mirrored or not) and each size 11, 13, 15, 17 is scored by
/// how many timing and quiet-zone modules match; the best few are sampled and decoded.
/// </para>
/// <para>
/// Second look (0.2.0 T2-4, D-053): the first look searches for the ring's outer edge from 2.75 to
/// 5.5 of the finder's average module size, which assumes the modules are about square. Seen at a
/// steep angle they aren't: on one axis the edge can sit nearer than 2.75 average modules, and blur
/// joins the ring to the core there. A finder whose first attempt failed can be looked at again with the ring edge walked from inside the core (<see cref="RingEdge"/>) and the ray
/// lengths smoothed by a circular median, after every first attempt of the read.
/// </para>
/// </remarks>
internal static class MicroQrLocator
{
    /// <summary>The timing-pattern share a placement, and each keystone variant of it, must reach (Rule 5 T4-2).</summary>
    public const double TimingGate = 0.85;

    /// <summary>The most placements one finder yields (Rule 5 F-4: part of the stated worst case per image).</summary>
    public const int MaxPlacements = 4;

    private const int Rays = 120;

    /// <summary>
    /// A candidate placement: the map (affine from the finder's axes, or timing-tracked when
    /// <paramref name="Tracked"/>), the symbol size, whether the axes are mirrored, and the timing score.
    /// </summary>
    public readonly record struct Placement(Homography Map, int Size, bool Mirrored, double Score, bool Tracked);

    public static List<Placement> Locate(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, double module, bool allowMirrored, bool secondLook = false)
    {
        List<Placement> placements = [];
        double[] r = new double[Rays];
        for (int i = 0; i < Rays; i++)
        {
            double angle = 2 * Math.PI * i / Rays;
            (double X, double Y) direction = (Math.Cos(angle), Math.Sin(angle));
            r[i] = secondLook ? RingEdge(image, threshold, inverted, centre, direction, module) : OuterEdge(image, threshold, inverted, centre, direction, module);
        }

        if (secondLook)
        {
            SmoothRays(r);
        }

        // θ (0 to 90°, one ray step) minimising the four-way sum; missing rays count as far.
        int quarter = Rays / 4;
        int best = -1;
        double bestSum = double.MaxValue;
        for (int i = 0; i < quarter; i++)
        {
            double sum = 0;
            for (int k = 0; k < 4; k++)
            {
                double v = r[i + (k * quarter)];
                sum += double.IsNaN(v) ? 10 * module : v;
            }

            if (sum < bestSum)
            {
                bestSum = sum;
                best = i;
            }
        }

        // Second look: the four-way sum assumes the finder looks square. Squashed to about half,
        // with blur rounding its corners, the 45° rays can sum shorter than the true axes. So the
        // first axis is the shortest pair of opposite rays (one pair of edges' normal), and the
        // second the shortest pair 60° to 120° from it, which also allows a skewed finder.
        int second = best + quarter;
        if (secondLook && Axes(r) is (int first, int other))
        {
            best = first;
            second = other;
        }

        double r0 = r[best];
        double r1 = r[second % Rays];
        double r2 = r[(best + (2 * quarter)) % Rays];
        double r3 = r[(second + (2 * quarter)) % Rays];
        if (double.IsNaN(r0) || double.IsNaN(r1) || double.IsNaN(r2) || double.IsNaN(r3))
        {
            return placements;
        }

        double theta = 2 * Math.PI * best / Rays;
        double theta2 = 2 * Math.PI * second / Rays;
        double mu = (r0 + r2) / 7;
        double mv = (r1 + r3) / 7;
        (double X, double Y) e1 = (Math.Cos(theta) * mu, Math.Sin(theta) * mu);
        (double X, double Y) e2 = (Math.Cos(theta2) * mv, Math.Sin(theta2) * mv);

        // The ray grid fixes θ only to 3°, which drifts half a module across an M4. Refine each
        // axis from the finder's own edges: walking along e1 meets edges that run along e2, and
        // the reverse (FinderEdges: least-squares lines through edge crossings).
        (double X, double Y)? alongE2 = Average(
            FinderEdges.EdgeDirection(image, threshold, inverted, centre, e1, e2),
            FinderEdges.EdgeDirection(image, threshold, inverted, centre, Negate(e1), e2));
        (double X, double Y)? alongE1 = Average(
            FinderEdges.EdgeDirection(image, threshold, inverted, centre, e2, e1),
            FinderEdges.EdgeDirection(image, threshold, inverted, centre, Negate(e2), e1));
        if (alongE1 is (double, double) d1 && alongE2 is (double, double) d2)
        {
            e1 = (d1.X * mu, d1.Y * mu);
            e2 = (d2.X * mv, d2.Y * mv);
        }

        (double X, double Y) c = centre;
        foreach ((double X, double Y) a in new[] { e1, Negate(e1), e2, Negate(e2) })
        {
            foreach ((double X, double Y) b in new[] { e1, Negate(e1), e2, Negate(e2) })
            {
                double cross = (a.X * b.Y) - (a.Y * b.X);
                if (Math.Abs(cross) < 1e-9 || (cross < 0 && !allowMirrored))
                {
                    continue;
                }

                foreach (int size in new[] { 11, 13, 15, 17 })
                {
                    double sa = BestScale(image, c, a, b, size, inverted);
                    double sb = BestScale(image, c, b, a, size, inverted);
                    Homography? map = Homography.Affine(
                        (3.5, 3.5),
                        (4.5, 3.5),
                        (3.5, 4.5),
                        c,
                        (c.X + (sa * a.X), c.Y + (sa * a.Y)),
                        (c.X + (sb * b.X), c.Y + (sb * b.Y)));
                    if (map is null)
                    {
                        continue;
                    }

                    double score = TimingScore(image, threshold, inverted, map, size);
                    if (score >= TimingGate)
                    {
                        placements.Add(new Placement(map, size, cross < 0, score, Tracked: false));
                        continue;
                    }

                    // Under strong perspective the affine map drifts off the timing patterns before
                    // their far ends; the tracked map follows them (B-48 (2)) and faces the same gate.
                    if (TrackTiming(image, threshold, inverted, map, size) is Homography tracked)
                    {
                        double trackedScore = TimingScore(image, threshold, inverted, tracked, size);
                        if (trackedScore >= TimingGate)
                        {
                            placements.Add(new Placement(tracked, size, cross < 0, trackedScore, Tracked: true));
                        }
                    }
                }
            }
        }

        placements.Sort((p, q) => q.Score != p.Score ? q.Score.CompareTo(p.Score) : p.Size.CompareTo(q.Size));
        return placements.Count > MaxPlacements ? placements.GetRange(0, MaxPlacements) : placements;
    }

    /// <summary>
    /// Timing-pattern tracking (Rule 5 B-48 (2), TRACE §15): measures where each module of the
    /// top timing row and the left timing column really is, and fits a projective map through
    /// those centres. The placement's map is affine (the finder's axes and a scale), so it can't
    /// follow perspective; the measured spacing along both timing patterns can.
    /// </summary>
    /// <remarks>
    /// Row 0 and column 0 hold the finder's edge (modules 0–6, dark), the separator (module 7,
    /// light), then alternate one module at a time from module 8 (dark on even) to n − 1, with the
    /// quiet zone outside. Under perspective these rows converge, so they aren't parallel to the
    /// finder's centre lines and a walk along the placement's axes drifts across them. The walk
    /// therefore starts from two points on the finder's outer edge (modules 1 and 5), each moved
    /// across to half a module inside the step into the quiet zone, which gives the start and the
    /// direction. Each later module's centre is predicted from the last centre and step, taken as
    /// the middle of the run of the expected colour nearest the prediction (null when that run is
    /// shorter than half or longer than 1.6 modules), and, on dark modules, moved across the same
    /// way. The fit uses every measured centre plus the finder's inner 3 × 3 from the placement's
    /// map, where the affine map is reliable.
    /// </remarks>
    public static Homography? TrackTiming(GreyImage image, BlockThreshold threshold, bool inverted, Homography map, int size)
    {
        List<(double U, double V)> from = [(3.5, 3.5), (2.5, 2.5), (4.5, 2.5), (2.5, 4.5), (4.5, 4.5)];
        List<(double X, double Y)> to = [.. from.Select(p => map.Map(p.U, p.V))];
        foreach (bool alongRow in new[] { true, false })
        {
            (double U, double V) Module(int k) => alongRow ? (k + 0.5, 0.5) : (0.5, k + 0.5);
            (double X, double Y) At(int k) => map.Map(Module(k).U, Module(k).V);

            // Outward: from row 0 towards the quiet zone (v decreasing), or from column 0 (u decreasing).
            (double X, double Y) inner = alongRow ? map.Map(0.5, 1.5) : map.Map(1.5, 0.5);
            (double X, double Y) outward0 = (At(0).X - inner.X, At(0).Y - inner.Y);

            // The finder's outer edge (modules 0–6, dark) gives the start and the direction.
            (double X, double Y) first = ToEdge(image, threshold, inverted, At(1), outward0);
            (double X, double Y) fifth = ToEdge(image, threshold, inverted, At(5), outward0);

            // T5-15 (a): the module size is measured, not taken from the affine scale. Along the
            // pattern, the finder's outer edge is one dark run exactly 7 modules long, from the
            // corner (quiet zone before it) to the separator (light after it).
            double affineModule = Length(((fifth.X - first.X) / 4, (fifth.Y - first.Y) / 4));
            (double X, double Y) outward = outward0;
            if (affineModule > 0 && FinderRun(image, threshold, inverted, first, Unit((fifth.X - first.X, fifth.Y - first.Y)), affineModule) is ((double X, double Y) corner, double module))
            {
                (double X, double Y) d = Unit((fifth.X - first.X, fifth.Y - first.Y));
                outward = Scale(Unit(outward0), module);
                first = ToEdge(image, threshold, inverted, (corner.X + (d.X * 1.5 * module), corner.Y + (d.Y * 1.5 * module)), outward);
                fifth = ToEdge(image, threshold, inverted, (corner.X + (d.X * 5.5 * module), corner.Y + (d.Y * 5.5 * module)), outward);
            }

            (double X, double Y) step = ((fifth.X - first.X) / 4, (fifth.Y - first.Y) / 4);
            (double X, double Y) last = (fifth.X + step.X, fifth.Y + step.Y);
            double step0 = Length(step);
            from.Add(Module(1));
            to.Add(first);
            from.Add(Module(5));
            to.Add(fifth);
            for (int k = 7; k < size; k++)
            {
                bool dark = k >= 8 && k % 2 == 0;
                (double X, double Y) predicted = (last.X + step.X, last.Y + step.Y);
                if (RunCentre(image, threshold, inverted, predicted, step, dark) is not (double, double) measured)
                {
                    return null;
                }

                if (dark)
                {
                    double scale = Length(step) / step0;
                    measured = ToEdge(image, threshold, inverted, measured, (outward.X * scale, outward.Y * scale));
                }

                (double X, double Y) moved = (measured.X - last.X, measured.Y - last.Y);
                step = ((step.X + moved.X) / 2, (step.Y + moved.Y) / 2);
                last = measured;
                from.Add(Module(k));
                to.Add(measured);
            }
        }

        return Homography.FitLeastSquares([.. from], [.. to]);
    }

    /// <summary>
    /// Moves a point on a dark module of row 0 or column 0 across the pattern, so that it sits half a
    /// module (<paramref name="outward"/>, one module long) inside the module's outer edge: the last
    /// dark-to-light step, with only light beyond it, on the line from one module inside to 1.5
    /// modules outside the point, sampled every twentieth of a module. The quiet zone is at least
    /// two modules wide, so the step it finds is the symbol's own edge even when the point starts a
    /// little outside the module or on the next row in. The point is kept when there's no such step.
    /// </summary>
    private static (double X, double Y) ToEdge(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) point, (double X, double Y) outward)
    {
        const int Inside = 20;
        const int Outside = 30;
        int edge = int.MinValue;
        bool sawLight = false;
        for (int i = Outside; i >= -Inside; i--)
        {
            double x = point.X + (outward.X * i / 20.0);
            double y = point.Y + (outward.Y * i / 20.0);
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return point;
            }

            bool dark = IsDark(image, threshold, inverted, x, y);
            if (!dark)
            {
                sawLight = true;
                continue;
            }

            if (sawLight)
            {
                edge = i;
            }

            break;
        }

        if (edge == int.MinValue)
        {
            return point;
        }

        double shift = ((edge + 0.5) / 20.0) - 0.5;
        return (point.X + (outward.X * shift), point.Y + (outward.Y * shift));
    }

    private static double Length((double X, double Y) v) => Math.Sqrt((v.X * v.X) + (v.Y * v.Y));

    private static (double X, double Y) Unit((double X, double Y) v)
    {
        double length = Length(v);
        return length > 0 ? (v.X / length, v.Y / length) : (0, 0);
    }

    private static (double X, double Y) Scale((double X, double Y) v, double k) => (v.X * k, v.Y * k);

    /// <summary>
    /// T5-15 (a): whether the image is dark at a sub-pixel point. The grey value is interpolated
    /// bilinearly from the four nearest pixel centres (pixel x covers [x, x + 1), its centre at
    /// x + 0.5) and compared with the threshold of the pixel the point falls in. At 4 px modules
    /// this lets a run's length and an edge's position be measured to a fraction of a pixel,
    /// where nearest-pixel sampling rounds them to whole pixels.
    /// </summary>
    private static bool IsDark(GreyImage image, BlockThreshold threshold, bool inverted, double x, double y)
    {
        double fx = Math.Clamp(x - 0.5, 0, image.Width - 1);
        double fy = Math.Clamp(y - 0.5, 0, image.Height - 1);
        int x0 = (int)fx;
        int y0 = (int)fy;
        int x1 = Math.Min(x0 + 1, image.Width - 1);
        int y1 = Math.Min(y0 + 1, image.Height - 1);
        double ax = fx - x0;
        double ay = fy - y0;
        double top = (image[x0, y0] * (1 - ax)) + (image[x1, y0] * ax);
        double bottom = (image[x0, y1] * (1 - ax)) + (image[x1, y1] * ax);
        byte value = (byte)Math.Round((top * (1 - ay)) + (bottom * ay));
        return RunLabeller.Foreground(value, threshold.Threshold((int)x, (int)y), inverted);
    }

    /// <summary>
    /// T5-15 (a): the finder's outer edge along row 0 (or column 0), measured from a point on it.
    /// From <paramref name="point"/> (on module 1), steps back along <paramref name="direction"/>
    /// to the last dark sample before the quiet zone (the corner) and forward to the last dark
    /// sample before the separator, every twentieth of the affine module, sub-pixel. That run is
    /// 7 modules long, so its length / 7 is the module size along the pattern. Null when either
    /// end isn't found, or the size is outside 0.5–1.6 times the affine estimate.
    /// </summary>
    private static ((double X, double Y) Corner, double Module)? FinderRun(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) point, (double X, double Y) direction, double affineModule)
    {
        double stepLength = affineModule / 20;
        double? Walk(int sign, double maxModules)
        {
            int steps = (int)(maxModules * 20);
            for (int i = 1; i <= steps; i++)
            {
                double x = point.X + (sign * direction.X * stepLength * i);
                double y = point.Y + (sign * direction.Y * stepLength * i);
                if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
                {
                    return null;
                }

                if (!IsDark(image, threshold, inverted, x, y))
                {
                    return stepLength * (i - 0.5);
                }
            }

            return null;
        }

        if (Walk(-1, 3) is not double back || Walk(1, 10) is not double forward)
        {
            return null;
        }

        double module = (back + forward) / 7;
        if (module < 0.5 * affineModule || module > 1.6 * affineModule)
        {
            return null;
        }

        return ((point.X - (direction.X * back), point.Y - (direction.Y * back)), module);
    }

    /// <summary>
    /// The middle of the run of <paramref name="dark"/> (or light) nearest <paramref name="predicted"/>
    /// along <paramref name="step"/> (one module long), sampled every tenth of a module over ±1 module;
    /// null when there's no such run or it isn't 0.5–1.6 modules long.
    /// </summary>
    private static (double X, double Y)? RunCentre(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) predicted, (double X, double Y) step, bool dark)
    {
        const int Half = 10;
        Span<bool> match = stackalloc bool[(2 * Half) + 1];
        for (int i = -Half; i <= Half; i++)
        {
            double x = predicted.X + (step.X * i / Half);
            double y = predicted.Y + (step.Y * i / Half);
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return null;
            }

            bool isDark = IsDark(image, threshold, inverted, x, y);
            match[i + Half] = isDark == dark;
        }

        // The matching sample nearest the prediction, then the run around it.
        int seed = -1;
        for (int d = 0; d <= Half && seed < 0; d++)
        {
            seed = match[Half + d] ? Half + d : match[Half - d] ? Half - d : -1;
        }

        if (seed < 0)
        {
            return null;
        }

        int from = seed;
        int to = seed;
        while (from > 0 && match[from - 1])
        {
            from--;
        }

        while (to < match.Length - 1 && match[to + 1])
        {
            to++;
        }

        // A run that reaches the end of the window can't be measured.
        double length = (to - from + 1) / (double)Half;
        if (from == 0 || to == match.Length - 1 || length < 0.5 || length > 1.6)
        {
            return null;
        }

        double middle = (((from + to) / 2.0) - Half) / Half;
        return (predicted.X + (step.X * middle), predicted.Y + (step.Y * middle));
    }

    /// <summary>
    /// The module-size factor (0.85 to 1.15, 1 % steps) along <paramref name="along"/> that gives
    /// the timing pattern of that axis the most contrast, for a symbol of <paramref name="size"/>:
    /// each timing module should be darker (even) or lighter (odd) than the mean of its two
    /// neighbours, and the two quiet-zone modules beyond the end are light. Measured with
    /// bilinear samples, so the score varies smoothly. Ties keep the factor nearest 1.
    /// </summary>
    private static double BestScale(GreyImage image, (double X, double Y) c, (double X, double Y) along, (double X, double Y) across, int size, bool inverted)
    {
        double best = 1;
        double bestScore = double.MinValue;
        Span<double> values = stackalloc double[size + 3];
        for (int i = 0; i <= 30; i++)
        {
            int step = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2);
            double scale = 1 + (step * 0.01);
            bool inside = true;
            for (int k = 7; k <= size + 1; k++)
            {
                double x = c.X + ((k - 3) * scale * along.X) - (3 * across.X);
                double y = c.Y + ((k - 3) * scale * along.Y) - (3 * across.Y);
                if (x < 1 || y < 1 || x >= image.Width - 1 || y >= image.Height - 1)
                {
                    inside = false;
                    break;
                }

                values[k - 7] = Bilinear(image, x, y) * (inverted ? -1 : 1);
            }

            if (!inside)
            {
                continue;
            }

            double score = 0;
            for (int k = 8; k <= size; k++)
            {
                double neighbours = (values[k - 8] + values[k - 6]) / 2;
                bool dark = k < size && k % 2 == 0;
                score += dark ? neighbours - values[k - 7] : values[k - 7] - neighbours;
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = scale;
            }
        }

        return best;
    }

    private static double Bilinear(GreyImage image, double x, double y)
    {
        int x0 = Math.Clamp((int)Math.Floor(x - 0.5), 0, image.Width - 2);
        int y0 = Math.Clamp((int)Math.Floor(y - 0.5), 0, image.Height - 2);
        double fx = Math.Clamp(x - 0.5 - x0, 0, 1);
        double fy = Math.Clamp(y - 0.5 - y0, 0, 1);
        return (((image[x0, y0] * (1 - fx)) + (image[x0 + 1, y0] * fx)) * (1 - fy)) + (((image[x0, y0 + 1] * (1 - fx)) + (image[x0 + 1, y0 + 1] * fx)) * fy);
    }

    /// <summary>The share of timing modules (row 0 and column 0, modules 8 … n − 1, dark on even) and the two quiet-zone modules beyond each that match. Placements need at least <see cref="TimingGate"/>.</summary>
    internal static double TimingScore(GreyImage image, BlockThreshold threshold, bool inverted, Homography map, int size)
    {
        int match = 0;
        int total = 0;
        for (int k = 8; k < size + 2; k++)
        {
            bool expected = k < size && k % 2 == 0;
            foreach ((double u, double v) in new[] { (k + 0.5, 0.5), (0.5, k + 0.5) })
            {
                total++;
                (double x, double y) = map.Map(u, v);
                if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
                {
                    match += expected ? 0 : 1; // outside the image counts as light
                    continue;
                }

                bool dark = RunLabeller.Foreground(image[(int)x, (int)y], threshold.Threshold((int)x, (int)y), inverted);
                match += dark == expected ? 1 : 0;
            }
        }

        return (double)match / total;
    }

    /// <summary>Distance from the centre to the ring's outer edge (first dark-to-light crossing from 2.75 to 5.5 modules); NaN if none.</summary>
    private static double OuterEdge(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, (double X, double Y) direction, double module)
    {
        double step = 0.25;
        double previous = double.NaN;
        double previousT = 0;
        for (double t = 2.75 * module; t <= 5.5 * module; t += step)
        {
            double x = centre.X + (t * direction.X);
            double y = centre.Y + (t * direction.Y);
            if (x < 1 || y < 1 || x >= image.Width - 1 || y >= image.Height - 1)
            {
                return double.NaN;
            }

            double v = image[(int)x, (int)y] - threshold.Threshold((int)x, (int)y);
            if (inverted)
            {
                v = -v;
            }

            if (!double.IsNaN(previous) && previous < 0 && v >= 0)
            {
                return previousT + (previous / (previous - v) * (t - previousT));
            }

            previous = v;
            previousT = t;
        }

        return double.NaN;
    }

    /// <summary>
    /// Second look (T2-4): distance from the centre to the ring's outer edge, walked from inside the
    /// core (0.5 modules) to 5.5 modules. Crossings undone within 0.3 modules are threshold flicker
    /// and dropped in pairs. When the ring is resolved, the walk meets the core's edge, the ring's
    /// inner edge and its outer edge, the first at about 1.5/3.5 of the last (0.25 to 0.6 accepted):
    /// the last is the answer. Otherwise blur has joined the ring to the core and the first
    /// dark-to-light edge is the outer one. NaN if there is none.
    /// </summary>
    internal static double RingEdge(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, (double X, double Y) direction, double module)
    {
        List<(double T, bool DarkToLight)> crossings = [];
        double step = 0.25;
        double previous = double.NaN;
        double previousT = 0;
        for (double t = 0.5 * module; t <= 5.5 * module; t += step)
        {
            double x = centre.X + (t * direction.X);
            double y = centre.Y + (t * direction.Y);
            if (x < 1 || y < 1 || x >= image.Width - 1 || y >= image.Height - 1)
            {
                break;
            }

            double v = image[(int)x, (int)y] - threshold.Threshold((int)x, (int)y);
            if (inverted)
            {
                v = -v;
            }

            if (!double.IsNaN(previous) && (previous < 0) != (v < 0))
            {
                crossings.Add((previousT + (previous / (previous - v) * (t - previousT)), previous < 0));
            }

            previous = v;
            previousT = t;
        }

        for (int i = 0; i + 1 < crossings.Count;)
        {
            if (crossings[i + 1].T - crossings[i].T < 0.3 * module)
            {
                crossings.RemoveRange(i, 2);
                i = Math.Max(0, i - 1);
            }
            else
            {
                i++;
            }
        }

        int first = crossings.FindIndex(c => c.DarkToLight);
        if (first < 0)
        {
            return double.NaN;
        }

        if (first + 2 < crossings.Count && !crossings[first + 1].DarkToLight && crossings[first + 2].DarkToLight)
        {
            double ratio = crossings[first].T / crossings[first + 2].T;
            if (ratio is >= 0.25 and <= 0.6)
            {
                return crossings[first + 2].T;
            }
        }

        return crossings[first].T;
    }

    /// <summary>
    /// Second look (T2-4): the two axis rays, as edge normals. A ray meets an edge square-on where its
    /// length plus its opposite's, S, has a local minimum (no smaller within 3 rays either side). The
    /// first axis is the smallest S overall; the second the smallest local minimum of S 60° to 120°
    /// from it, or the perpendicular when there is none. A local minimum, not just the smallest S in
    /// that range: on a finder squashed to half, rays leaning towards the short axis meet the near
    /// edges first and come back shorter than the long axis's true normal. Null if a ray pair is
    /// missing at the first axis.
    /// </summary>
    private static (int First, int Second)? Axes(double[] r)
    {
        int half = r.Length / 2;
        double S(int i) => r[((i % r.Length) + r.Length) % r.Length] + r[(((i + half) % r.Length) + r.Length) % r.Length];
        int first = -1;
        double firstSum = double.MaxValue;
        for (int i = 0; i < half; i++)
        {
            double v = S(i);
            if (!double.IsNaN(v) && v < firstSum)
            {
                firstSum = v;
                first = i;
            }
        }

        if (first < 0)
        {
            return null;
        }

        int second = first + (r.Length / 4);
        double secondSum = double.MaxValue;
        for (int d = r.Length / 6; d <= r.Length / 3; d++)
        {
            int i = first + d;
            double v = S(i);
            if (double.IsNaN(v) || v >= secondSum)
            {
                continue;
            }

            bool local = true;
            for (int k = 1; k <= 3 && local; k++)
            {
                local = !(S(i - k) < v) && !(S(i + k) < v);
            }

            if (local)
            {
                secondSum = v;
                second = i;
            }
        }

        return (first, second % r.Length);
    }

    /// <summary>
    /// Second look (T2-4): replaces each ray length by the median of the 7 rays centred on it (21°),
    /// missing rays left out, so a single ray caught by a stray crossing can't decide the axis angle.
    /// A ray keeps its value when fewer than 4 of the 7 are present.
    /// </summary>
    private static void SmoothRays(double[] r)
    {
        double[] raw = (double[])r.Clone();
        double[] window = new double[7];
        for (int i = 0; i < r.Length; i++)
        {
            int n = 0;
            for (int k = -3; k <= 3; k++)
            {
                double v = raw[(i + k + r.Length) % r.Length];
                if (!double.IsNaN(v))
                {
                    window[n++] = v;
                }
            }

            if (n >= 4)
            {
                Array.Sort(window, 0, n);
                r[i] = window[n / 2];
            }
        }
    }

    private static (double X, double Y) Negate((double X, double Y) v) => (-v.X, -v.Y);

    /// <summary>The normalised mean of two unit directions (either may be missing).</summary>
    private static (double X, double Y)? Average((double X, double Y)? p, (double X, double Y)? q)
    {
        if (p is not (double, double) a)
        {
            return q;
        }

        if (q is not (double, double) b)
        {
            return a;
        }

        double x = a.X + b.X;
        double y = a.Y + b.Y;
        double length = Math.Sqrt((x * x) + (y * y));
        return length < 1e-9 ? a : (x / length, y / length);
    }
}
