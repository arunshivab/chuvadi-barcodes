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
    /// dark ones light under blur (and the reverse). Modules within a small margin of the value
    /// they were compared with are marked unsure.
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

        ModuleSamples samples = new(size);
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                int i = (r * size) + c;
                double t = thresholds[i];
                if (decision == SampleDecision.Neighbourhood)
                {
                    double sum = 0;
                    int count = 0;
                    for (int dr = -1; dr <= 1; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int rr = r + dr;
                            int cc = c + dc;
                            if ((dr != 0 || dc != 0) && rr >= 0 && cc >= 0 && rr < size && cc < size && !outside[(rr * size) + cc])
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
    /// Measures the symbol size by counting a timing pattern (TRACE §15). Walks the line from one
    /// finder centre to another, moved <paramref name="offset"/> onto the timing row or column,
    /// and counts the one-module runs between the two finders' long dark runs: modules 7 to
    /// n − 8 alternate light and dark one module at a time, so there are n − 14 of them. Returns
    /// null when any run between is not about one module long (blur, damage, a wrong triple),
    /// or when the count gives no valid size.
    /// </summary>
    public static int? TimingSize(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) from, (double X, double Y) to, (double X, double Y) offset, double module)
    {
        double length = Math.Sqrt(((to.X - from.X) * (to.X - from.X)) + ((to.Y - from.Y) * (to.Y - from.Y)));
        double step = Math.Max(0.25, module / 6);
        int count = (int)(length / step);
        if (count < 16 || module <= 0)
        {
            return null;
        }

        List<(bool Dark, double Length)> runs = [];
        for (int k = 0; k <= count; k++)
        {
            double t = (double)k / count;
            double x = from.X + offset.X + (t * (to.X - from.X));
            double y = from.Y + offset.Y + (t * (to.Y - from.Y));
            if (x < 0 || y < 0 || x >= image.Width || y >= image.Height)
            {
                return null;
            }

            bool dark = RunLabeller.Foreground(image[(int)x, (int)y], threshold.Threshold((int)x, (int)y), inverted);
            if (runs.Count > 0 && runs[^1].Dark == dark)
            {
                runs[^1] = (dark, runs[^1].Length + (length / count));
            }
            else
            {
                runs.Add((dark, length / count));
            }
        }

        // The ends are the finders' dark rows; everything between must be single modules.
        if (runs.Count < 9 || !runs[0].Dark || !runs[^1].Dark)
        {
            return null;
        }

        for (int r = 1; r < runs.Count - 1; r++)
        {
            if (runs[r].Length < 0.4 * module || runs[r].Length > 1.6 * module)
            {
                return null;
            }
        }

        int size = runs.Count - 2 + 14;
        return (size - 17) % 4 == 0 && size >= 21 && size <= 177 ? size : null;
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
}
