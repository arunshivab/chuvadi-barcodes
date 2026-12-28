using System;
using System.Collections.Generic;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.Geometry;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>Samples a module grid through a homography, and finds alignment patterns (Rule 5 B-44).</summary>
internal static class QrSampler
{
    /// <summary>Samples each module at its centre (bilinear luminance).</summary>
    /// <remarks>
    /// Two decisions (Rule 5 B-44, B-49 sampling variants):
    /// <see cref="SampleDecision.Threshold"/> compares with the local block threshold;
    /// <see cref="SampleDecision.Neighbourhood"/> compares with the mean of that threshold and the
    /// mean of the eight neighbouring module samples, which keeps a single light module between
    /// dark ones light under blur (and the reverse); <see cref="SampleDecision.ShadowSplit"/>
    /// (D-068) does the same with one threshold per side of a straight shadow edge, and only
    /// same-side neighbours. Modules within a small margin of the value they were compared with
    /// are marked unsure.
    /// </remarks>
    public static ModuleSamples Sample(GreyImage image, BlockThreshold threshold, bool inverted, IModuleMap map, int size, SampleDecision decision)
    {
        double[] values = new double[size * size];
        int[] thresholds = new int[size * size];
        double[] margins = new double[size * size];
        bool[] outside = new bool[size * size];
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                int i = (r * size) + c;
                (double x, double y) = map.Map(c + 0.5, r + 0.5);
                if (!(x >= 0 && y >= 0 && x < image.Width && y < image.Height))
                {
                    outside[i] = true;
                    values[i] = inverted ? 0 : 255;
                    thresholds[i] = 128;
                    margins[i] = 255;
                    continue;
                }

                int px = (int)x;
                int py = (int)y;
                values[i] = Bilinear(image, x - 0.5, y - 0.5);
                thresholds[i] = threshold.Threshold(px, py);
                margins[i] = Math.Max(4, threshold.Range(px, py) / 8.0);
            }
        }

        bool[]? side = null;
        if (decision == SampleDecision.ShadowSplit)
        {
            side = ShadowSides(image, inverted, map, size);
            if (side is null)
            {
                return Sample(image, threshold, inverted, map, size, SampleDecision.Neighbourhood);
            }

            foreach (bool part in new[] { false, true })
            {
                int[] histogram = new int[256];
                for (int i = 0; i < values.Length; i++)
                {
                    if (!outside[i] && side[i] == part)
                    {
                        histogram[Math.Clamp((int)Math.Round(values[i]), 0, 255)]++;
                    }
                }

                int otsu = Otsu(histogram);
                for (int i = 0; i < values.Length; i++)
                {
                    if (!outside[i] && side[i] == part)
                    {
                        thresholds[i] = otsu;
                    }
                }
            }
        }

        ModuleSamples samples = new(size);
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                int i = (r * size) + c;
                double t = thresholds[i];
                if (decision is SampleDecision.Neighbourhood or SampleDecision.ShadowSplit)
                {
                    double sum = 0;
                    int count = 0;
                    for (int dr = -1; dr <= 1; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int rr = r + dr;
                            int cc = c + dc;
                            if ((dr != 0 || dc != 0) && rr >= 0 && cc >= 0 && rr < size && cc < size && !outside[(rr * size) + cc] && (side is null || side[(rr * size) + cc] == side[i]))
                            {
                                sum += values[(rr * size) + cc];
                                count++;
                            }
                        }
                    }

                    if (count > 0)
                    {
                        t = (t + (sum / count)) / 2;
                    }
                }

                double v = values[i];
                samples[r, c] = inverted ? v >= t : v < t;
                if (outside[i] || Math.Abs(v - t) < margins[i])
                {
                    samples.MarkUnsure(r, c);
                }
            }
        }

        return samples;
    }

    /// <summary>
    /// Checks the two timing patterns (row 6 and column 6, modules 8 … n − 9, dark on even
    /// indexes) through a map, and returns the share of modules that match. A timing module
    /// counts as dark when it is darker than the mean of its two neighbours along the pattern,
    /// which holds under blur and uneven light. Used to reject finder triples from different
    /// symbols and wrong version guesses before full sampling.
    /// </summary>
    public static double TimingMatch(GreyImage image, IModuleMap map, int size, bool inverted)
    {
        int match = 0;
        int total = 0;
        for (int axis = 0; axis < 2; axis++)
        {
            int count = size - 15;
            double[] values = new double[count];
            for (int k = 0; k < count; k++)
            {
                int index = k + 7;
                (double x, double y) = axis == 0 ? map.Map(index + 0.5, 6.5) : map.Map(6.5, index + 0.5);
                values[k] = x < 0 || y < 0 || x >= image.Width || y >= image.Height ? double.NaN : Bilinear(image, x - 0.5, y - 0.5);
            }

            // values[0] and values[^1] are modules 7 and n − 8 (separator-adjacent), used only as neighbours.
            for (int k = 1; k < count - 1; k++)
            {
                total++;
                if (double.IsNaN(values[k - 1]) || double.IsNaN(values[k]) || double.IsNaN(values[k + 1]))
                {
                    continue;
                }

                bool darker = values[k] < (values[k - 1] + values[k + 1]) / 2;
                bool dark = inverted ? !darker : darker;
                match += dark == ((k + 7) % 2 == 0) ? 1 : 0;
            }
        }

        return total == 0 ? 0 : (double)match / total;
    }

    /// <summary>
    /// The centre of a finder's outer row or column on the timing side (D-054): from the finder's
    /// centre along <paramref name="direction"/> (a unit vector) the runs are the dark core (half of
    /// three modules), the light ring (one), the dark outer ring (one) and the light separator. The
    /// middle of that outer dark run is row or column 6 of the symbol. Sampled every tenth of a
    /// module out to six modules; null when the runs don't have that shape.
    /// </summary>
    public static (double X, double Y)? OuterRingCentre(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, (double X, double Y) direction, double module)
    {
        List<(bool Dark, double Start, double End)> runs = [];
        double step = module / 10;
        for (int k = 0; k <= 60; k++)
        {
            double x = centre.X + (direction.X * step * k);
            double y = centre.Y + (direction.Y * step * k);
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return null;
            }

            bool dark = RunLabeller.Foreground(image[(int)x, (int)y], threshold.Threshold((int)x, (int)y), inverted);
            if (runs.Count > 0 && runs[^1].Dark == dark)
            {
                runs[^1] = (dark, runs[^1].Start, (k + 0.5) * step);
            }
            else
            {
                runs.Add((dark, Math.Max(0, (k - 0.5) * step), (k + 0.5) * step));
            }
        }

        if (runs.Count < 4 || !runs[0].Dark || runs[1].Dark)
        {
            return null;
        }

        double core = runs[0].End;
        double ring = runs[1].End - runs[1].Start;
        double outer = runs[2].End - runs[2].Start;
        if (core < 0.8 * module || core > 2.6 * module || ring < 0.4 * module || ring > 1.8 * module || outer < 0.4 * module || outer > 1.8 * module)
        {
            return null;
        }

        double middle = (runs[2].Start + runs[2].End) / 2;
        return (centre.X + (direction.X * middle), centre.Y + (direction.Y * middle));
    }

    /// <summary>
    /// Walks a timing pattern (TRACE §15, D-054): the line from <paramref name="from"/> to
    /// <paramref name="to"/>, the two finders' centres moved onto the timing row or column, each by
    /// its own finder's module size. Counts the one-module runs between the two finders' long dark
    /// runs (modules 7 to n − 8 alternate one module at a time, so there are n − 14 of them) and
    /// returns the size with the centre of each of those runs, module 7 first. The module size
    /// changes linearly from <paramref name="moduleFrom"/> to <paramref name="moduleTo"/> along the
    /// line, so a pattern foreshortened by perspective still counts. Null when any run between is
    /// not about one local module long (blur, damage, a wrong triple), or when the count gives no
    /// valid size.
    /// </summary>
    public static TimingWalk? WalkTiming(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) from, (double X, double Y) to, double moduleFrom, double moduleTo)
    {
        double length = Math.Sqrt(((to.X - from.X) * (to.X - from.X)) + ((to.Y - from.Y) * (to.Y - from.Y)));
        double step = Math.Max(0.25, Math.Min(moduleFrom, moduleTo) / 6);
        int count = (int)(length / step);
        if (count < 16 || moduleFrom <= 0 || moduleTo <= 0)
        {
            return null;
        }

        List<(bool Dark, double Start, double End)> runs = [];
        for (int k = 0; k <= count; k++)
        {
            double t = (double)k / count;
            double x = from.X + (t * (to.X - from.X));
            double y = from.Y + (t * (to.Y - from.Y));
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return null;
            }

            bool dark = RunLabeller.Foreground(image[(int)x, (int)y], threshold.Threshold((int)x, (int)y), inverted);
            double end = (k + 0.5) * length / count;
            if (runs.Count > 0 && runs[^1].Dark == dark)
            {
                runs[^1] = (dark, runs[^1].Start, Math.Min(end, length));
            }
            else
            {
                runs.Add((dark, Math.Max(0, (k - 0.5) * length / count), Math.Min(end, length)));
            }
        }

        // A speck shorter than a quarter of the local module (noise, a print fleck) joins the runs
        // on either side, which have the other colour.
        for (int r = 1; r < runs.Count - 1; r++)
        {
            double local = moduleFrom + ((moduleTo - moduleFrom) * (runs[r].Start + runs[r].End) / 2 / length);
            if (runs[r].End - runs[r].Start < 0.25 * local)
            {
                runs[r - 1] = (runs[r - 1].Dark, runs[r - 1].Start, runs[r + 1].End);
                runs.RemoveRange(r, 2);
                r--;
            }
        }

        // The ends are the finders' dark rows; everything between must be single modules.
        if (runs.Count < 9 || !runs[0].Dark || !runs[^1].Dark)
        {
            return null;
        }

        // Each run between, as a share of the module size expected where it lies.
        double[] shares = new double[runs.Count - 2];
        (double X, double Y)[] centres = new (double X, double Y)[runs.Count - 2];
        for (int r = 1; r < runs.Count - 1; r++)
        {
            double middle = (runs[r].Start + runs[r].End) / 2;
            double module = moduleFrom + ((moduleTo - moduleFrom) * middle / length);
            shares[r - 1] = (runs[r].End - runs[r].Start) / module;
            centres[r - 1] = (from.X + ((to.X - from.X) * middle / length), from.Y + ((to.Y - from.Y) * middle / length));
        }

        // D-056: the finders' module size is measured over their area, so a symbol squashed
        // along this line (seen at a steep angle) has longer or shorter modules here. If the runs
        // fail against it, they are judged against their own median instead, which must be
        // within a factor of 2.5 of the finders' size.
        if (!SingleModules(shares, 1))
        {
            double[] sorted = (double[])shares.Clone();
            Array.Sort(sorted);
            double median = sorted[sorted.Length / 2];
            if (median < 0.4 || median > 2.5 || !SingleModules(shares, median))
            {
                return null;
            }
        }

        int size = runs.Count - 2 + 14;
        return (size - 17) % 4 == 0 && size >= 21 && size <= 177 ? new TimingWalk(size, centres) : null;
    }

    /// <summary>Whether every share is between 0.4 and 1.6 times <paramref name="scale"/>.</summary>
    private static bool SingleModules(double[] shares, double scale)
    {
        foreach (double share in shares)
        {
            if (share < 0.4 * scale || share > 1.6 * scale)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Searches ±<paramref name="reachModules"/> modules (default 4) around <paramref name="predicted"/>
    /// for the 5 × 5 alignment pattern, using the local module axes, and returns its centre. Returns
    /// null when no position matches at least 22 of the 25 modules.
    /// </summary>
    /// <remarks>
    /// The template follows the published description (TRACE §14): a dark 5 × 5 square, a light
    /// 3 × 3 square inside it, a dark centre module. Every offset within about half a module of
    /// the true centre matches equally well, so the best score is a plateau around the centre.
    /// The result is the mean of the best-scoring offsets within one module of the best one
    /// nearest the prediction; on a clean image that is the true centre, where picking a single
    /// offset would lean towards the prediction (owner T3 review A1-1).
    /// </remarks>
    public static (double X, double Y)? FindAlignment(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) predicted, (double X, double Y) axisU, (double X, double Y) axisV, double reachModules = 4)
    {
        double module = Math.Sqrt(Math.Abs((axisU.X * axisV.Y) - (axisU.Y * axisV.X)));
        double step = Math.Max(0.5, module / 4);
        int reach = (int)Math.Ceiling(reachModules * module / step);
        int side = (2 * reach) + 1;
        int[] scores = new int[side * side];
        int bestScore = 21;
        int bestIndex = -1;
        double bestDistance = double.MaxValue;
        for (int sy = -reach; sy <= reach; sy++)
        {
            for (int sx = -reach; sx <= reach; sx++)
            {
                double cx = predicted.X + (sx * step);
                double cy = predicted.Y + (sy * step);
                int score = TemplateScore(image, threshold, inverted, cx, cy, axisU, axisV);
                int index = ((sy + reach) * side) + sx + reach;
                scores[index] = score;
                double distance = (sx * sx) + (sy * sy);
                if (score > bestScore || (score == bestScore && distance < bestDistance))
                {
                    bestScore = score;
                    bestDistance = distance;
                    bestIndex = index;
                }
            }
        }

        if (bestIndex < 0)
        {
            return null;
        }

        int bx = (bestIndex % side) - reach;
        int by = (bestIndex / side) - reach;
        int window = Math.Max(1, (int)Math.Round(module / step));
        double sumX = 0;
        double sumY = 0;
        int count = 0;
        for (int sy = Math.Max(-reach, by - window); sy <= Math.Min(reach, by + window); sy++)
        {
            for (int sx = Math.Max(-reach, bx - window); sx <= Math.Min(reach, bx + window); sx++)
            {
                if (scores[((sy + reach) * side) + sx + reach] == bestScore)
                {
                    sumX += sx;
                    sumY += sy;
                    count++;
                }
            }
        }

        return (predicted.X + (sumX / count * step), predicted.Y + (sumY / count * step));
    }

    private static int TemplateScore(GreyImage image, BlockThreshold threshold, bool inverted, double cx, double cy, (double X, double Y) axisU, (double X, double Y) axisV)
    {
        int score = 0;
        for (int dv = -2; dv <= 2; dv++)
        {
            for (int du = -2; du <= 2; du++)
            {
                double x = cx + (du * axisU.X) + (dv * axisV.X);
                double y = cy + (du * axisU.Y) + (dv * axisV.Y);
                if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
                {
                    continue;
                }

                // Dark 5 × 5 square, light 3 × 3 square inside it, dark centre module.
                bool insideLightSquare = du >= -1 && du <= 1 && dv >= -1 && dv <= 1;
                bool expectDark = !insideLightSquare || (du == 0 && dv == 0);
                bool dark = RunLabeller.Foreground(image[(int)x, (int)y], threshold.Threshold((int)x, (int)y), inverted);
                score += dark == expectDark ? 1 : 0;
            }
        }

        return score;
    }

    /// <summary>
    /// D-068: finds a straight shadow edge across a symbol from its quiet zone. The ring 1.5
    /// modules outside the symbol, which should be all light, is sampled once per module; the
    /// sharpest rise and the sharpest fall around it (each the mean of the three samples after
    /// minus the three before) are the two places where the edge crosses it. They count only when
    /// each is at least a fifth of the brighter side there and at least four times the ring's
    /// median change, and each arc is at least a twelfth of the ring.
    /// </summary>
    /// <returns>For each module (row-major), which side of the line through the two crossings it lies on; or null when there is no clear edge or the ring leaves the image.</returns>
    public static bool[]? ShadowSides(GreyImage image, bool inverted, IModuleMap map, int size)
    {
        List<(double U, double V)> at = [];
        double low = -1.5;
        double high = size + 1.5;
        for (double u = low; u < high; u++)
        {
            at.Add((u, low));
        }

        for (double v = low; v < high; v++)
        {
            at.Add((high, v));
        }

        for (double u = high; u > low; u--)
        {
            at.Add((u, high));
        }

        for (double v = high; v > low; v--)
        {
            at.Add((low, v));
        }

        int count = at.Count;
        double[] ring = new double[count];
        for (int k = 0; k < count; k++)
        {
            (double x, double y) = map.Map(at[k].U, at[k].V);
            if (!(x >= 1 && y >= 1 && x < image.Width - 1 && y < image.Height - 1))
            {
                return null;
            }

            double value = Bilinear(image, x - 0.5, y - 0.5);
            ring[k] = inverted ? 255 - value : value;
        }

        double After(int k) => (ring[k % count] + ring[(k + 1) % count] + ring[(k + 2) % count]) / 3;
        double Before(int k) => (ring[(k + count - 1) % count] + ring[(k + count - 2) % count] + ring[(k + count - 3) % count]) / 3;
        double[] edges = new double[count];
        int rise = 0;
        int fall = 0;
        for (int k = 0; k < count; k++)
        {
            edges[k] = After(k) - Before(k);
            if (edges[k] > edges[rise])
            {
                rise = k;
            }

            if (edges[k] < edges[fall])
            {
                fall = k;
            }
        }

        double[] magnitudes = Array.ConvertAll(edges, Math.Abs);
        Array.Sort(magnitudes);
        double typical = magnitudes[count / 2];
        int length = (fall - rise + count) % count;
        int shortest = Math.Max(3, count / 12);
        if (length < shortest || count - length < shortest
            || edges[rise] < 0.2 * Math.Max(After(rise), Before(rise)) || -edges[fall] < 0.2 * Math.Max(After(fall), Before(fall))
            || Math.Min(edges[rise], -edges[fall]) < 4 * typical)
        {
            return null;
        }

        (double U, double V) p = at[rise];
        (double U, double V) q = at[fall];
        bool[] sides = new bool[size * size];
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                sides[(r * size) + c] = ((q.U - p.U) * (r + 0.5 - p.V)) - ((q.V - p.V) * (c + 0.5 - p.U)) > 0;
            }
        }

        return sides;
    }

    /// <summary>The Otsu threshold of a 256-bin histogram (the level that maximises the between-class variance; Otsu 1979).</summary>
    private static int Otsu(int[] histogram)
    {
        long total = 0;
        long sum = 0;
        for (int i = 0; i < 256; i++)
        {
            total += histogram[i];
            sum += (long)i * histogram[i];
        }

        long weightBelow = 0;
        long sumBelow = 0;
        double best = -1;
        int threshold = 128;
        for (int t = 0; t < 256; t++)
        {
            weightBelow += histogram[t];
            sumBelow += (long)t * histogram[t];
            long weightAbove = total - weightBelow;
            if (weightBelow == 0)
            {
                continue;
            }

            if (weightAbove == 0)
            {
                break;
            }

            double meanBelow = (double)sumBelow / weightBelow;
            double meanAbove = (double)(sum - sumBelow) / weightAbove;
            double between = (double)weightBelow * weightAbove * (meanBelow - meanAbove) * (meanBelow - meanAbove);
            if (between > best)
            {
                best = between;
                threshold = t + 1;
            }
        }

        return threshold;
    }

    private static double Bilinear(GreyImage image, double x, double y)
    {
        int x0 = Math.Clamp((int)Math.Floor(x), 0, image.Width - 1);
        int y0 = Math.Clamp((int)Math.Floor(y), 0, image.Height - 1);
        int x1 = Math.Min(x0 + 1, image.Width - 1);
        int y1 = Math.Min(y0 + 1, image.Height - 1);
        double fx = Math.Clamp(x - x0, 0, 1);
        double fy = Math.Clamp(y - y0, 0, 1);
        double top = (image[x0, y0] * (1 - fx)) + (image[x1, y0] * fx);
        double bottom = (image[x0, y1] * (1 - fx)) + (image[x1, y1] * fx);
        return (top * (1 - fy)) + (bottom * fy);
    }
}

/// <summary>How a sampled module value becomes dark or light.</summary>
internal enum SampleDecision
{
    /// <summary>Against the local block threshold.</summary>
    Threshold,

    /// <summary>Against the mean of the block threshold and the eight neighbouring samples.</summary>
    Neighbourhood,

    /// <summary>
    /// D-068: a straight shadow edge found on the quiet zone splits the symbol in two; each side
    /// is judged against its own Otsu threshold, blended with the mean of the neighbouring samples
    /// on the same side. Falls back to <see cref="Neighbourhood"/> when no edge is found.
    /// </summary>
    ShadowSplit,
}

/// <summary>A walked timing pattern: the symbol size it counts, and the centres of modules 7 to n − 8 in order.</summary>
internal sealed record TimingWalk(int Size, (double X, double Y)[] Centres);
