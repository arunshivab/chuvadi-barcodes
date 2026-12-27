using System;

namespace Chuvadi.Barcodes.Decoders.Tests.Support;

/// <summary>Test-only image making: places rendered symbols on a canvas through a projective map, then blurs, lights and adds noise.</summary>
internal sealed class Scene
{
    private readonly double[] _pixels;

    public Scene(int width, int height, double background = 255)
    {
        Width = width;
        Height = height;
        _pixels = new double[width * height];
        Array.Fill(_pixels, background);
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>
    /// Draws a symbol: <paramref name="corners"/> are where the symbol image's corners (top-left,
    /// top-right, bottom-right, bottom-left) land. Pixels are supersampled 4 × 4.
    /// </summary>
    public Scene Place(LuminanceImage symbol, (double X, double Y)[] corners, bool invert = false)
    {
        // Inverse map: canvas → symbol image, from the 4 corners.
        double[] h = Solve(corners, [(0, 0), (symbol.Width, 0), (symbol.Width, symbol.Height), (0, symbol.Height)]);
        ReadOnlySpan<byte> src = symbol.Pixels.Span;
        double minX = Math.Max(0, Math.Floor(Min(corners, true)));
        double maxX = Math.Min(Width - 1, Math.Ceiling(Max(corners, true)));
        double minY = Math.Max(0, Math.Floor(Min(corners, false)));
        double maxY = Math.Min(Height - 1, Math.Ceiling(Max(corners, false)));
        for (int y = (int)minY; y <= (int)maxY; y++)
        {
            for (int x = (int)minX; x <= (int)maxX; x++)
            {
                double sum = 0;
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    for (int sx = 0; sx < 4; sx++)
                    {
                        double cx = x + ((sx + 0.5) / 4);
                        double cy = y + ((sy + 0.5) / 4);
                        double w = (h[6] * cx) + (h[7] * cy) + 1;
                        double u = ((h[0] * cx) + (h[1] * cy) + h[2]) / w;
                        double v = ((h[3] * cx) + (h[4] * cy) + h[5]) / w;
                        if (u >= 0 && v >= 0 && u < symbol.Width && v < symbol.Height)
                        {
                            double value = src[((int)v * symbol.Stride) + (int)u];
                            sum += invert ? 255 - value : value;
                            hits++;
                        }
                    }
                }

                if (hits > 0)
                {
                    int i = (y * Width) + x;
                    _pixels[i] = ((_pixels[i] * (16 - hits)) + sum) / 16;
                }
            }
        }

        return this;
    }

    /// <summary>
    /// Draws a symbol wrapped round a cylinder (curl), seen straight on: the symbol image, <paramref name="width"/>
    /// pixels wide, lies on a cylinder of radius <paramref name="radius"/> pixels whose axis passes through
    /// (<paramref name="cx"/>, <paramref name="cy"/>) at <paramref name="axisDegrees"/> from vertical. A point at arc
    /// length s from the centre line shows at R·sin(s / R) across the axis, and is shaded by 0.8 + 0.2·cos(s / R).
    /// Pixels are supersampled 4 × 4.
    /// </summary>
    public Scene PlaceOnCylinder(LuminanceImage symbol, double cx, double cy, double width, double radius, double axisDegrees)
    {
        double a = axisDegrees * Math.PI / 180;
        (double X, double Y) across = (Math.Cos(a), Math.Sin(a));
        (double X, double Y) along = (-Math.Sin(a), Math.Cos(a));
        double scale = symbol.Width / width;
        double height = symbol.Height / scale;
        double reach = (Math.Min(radius, width / 2) + height) * 1.5;
        ReadOnlySpan<byte> src = symbol.Pixels.Span;
        for (int y = Math.Max(0, (int)(cy - reach)); y <= Math.Min(Height - 1, (int)(cy + reach)); y++)
        {
            for (int x = Math.Max(0, (int)(cx - reach)); x <= Math.Min(Width - 1, (int)(cx + reach)); x++)
            {
                double sum = 0;
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    for (int sx = 0; sx < 4; sx++)
                    {
                        double dx = x + ((sx + 0.5) / 4) - cx;
                        double dy = y + ((sy + 0.5) / 4) - cy;
                        double u = (dx * across.X) + (dy * across.Y);
                        double v = (dx * along.X) + (dy * along.Y);
                        if (Math.Abs(u) >= radius)
                        {
                            continue;
                        }

                        double angle = Math.Asin(u / radius);
                        double s = radius * angle;
                        double su = (s + (width / 2)) * scale;
                        double sv = (v + (height / 2)) * scale;
                        if (su >= 0 && sv >= 0 && su < symbol.Width && sv < symbol.Height)
                        {
                            sum += src[((int)sv * symbol.Stride) + (int)su] * (0.8 + (0.2 * Math.Cos(angle)));
                            hits++;
                        }
                    }
                }

                if (hits > 0)
                {
                    int i = (y * Width) + x;
                    _pixels[i] = ((_pixels[i] * (16 - hits)) + sum) / 16;
                }
            }
        }

        return this;
    }

    /// <summary>Darkens towards the corners: the centre is unchanged, the corners are multiplied by <paramref name="corner"/>.</summary>
    public Scene Vignette(double corner)
    {
        double cx = Width / 2.0;
        double cy = Height / 2.0;
        double max = (cx * cx) + (cy * cy);
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                double d = (((x - cx) * (x - cx)) + ((y - cy) * (y - cy))) / max;
                _pixels[(y * Width) + x] *= 1 - ((1 - corner) * d);
            }
        }

        return this;
    }

    /// <summary>Gaussian blur with standard deviation <paramref name="sigma"/> pixels (separable).</summary>
    public Scene Blur(double sigma)
    {
        if (sigma <= 0)
        {
            return this;
        }

        int radius = (int)Math.Ceiling(3 * sigma);
        double[] kernel = new double[(2 * radius) + 1];
        double total = 0;
        for (int i = -radius; i <= radius; i++)
        {
            kernel[i + radius] = Math.Exp(-(i * i) / (2 * sigma * sigma));
            total += kernel[i + radius];
        }

        for (int i = 0; i < kernel.Length; i++)
        {
            kernel[i] /= total;
        }

        double[] tmp = new double[_pixels.Length];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                double s = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    s += kernel[k + radius] * _pixels[(y * Width) + Math.Clamp(x + k, 0, Width - 1)];
                }

                tmp[(y * Width) + x] = s;
            }
        }

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                double s = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    s += kernel[k + radius] * tmp[(Math.Clamp(y + k, 0, Height - 1) * Width) + x];
                }

                _pixels[(y * Width) + x] = s;
            }
        }

        return this;
    }

    /// <summary>Multiplies by a linear light gradient from <paramref name="left"/> to <paramref name="right"/> (0–1).</summary>
    public Scene Light(double left, double right, double top = 1, double bottom = 1)
    {
        for (int y = 0; y < Height; y++)
        {
            double fy = top + ((bottom - top) * y / Math.Max(1, Height - 1));
            for (int x = 0; x < Width; x++)
            {
                double fx = left + ((right - left) * x / Math.Max(1, Width - 1));
                _pixels[(y * Width) + x] *= fx * fy;
            }
        }

        return this;
    }

    /// <summary>
    /// A hard shadow: multiplies by <paramref name="factor"/> every pixel on the far side of the
    /// line through (<paramref name="x"/>, <paramref name="y"/>) at <paramref name="degrees"/>, with a
    /// soft edge <paramref name="edge"/> pixels wide.
    /// </summary>
    public Scene Shadow(double x, double y, double degrees, double factor, double edge = 2)
    {
        double a = degrees * Math.PI / 180;
        double nx = -Math.Sin(a);
        double ny = Math.Cos(a);
        for (int py = 0; py < Height; py++)
        {
            for (int px = 0; px < Width; px++)
            {
                double d = ((px - x) * nx) + ((py - y) * ny);
                double w = Math.Clamp((d / Math.Max(edge, 1e-9)) + 0.5, 0, 1);
                _pixels[(py * Width) + px] *= 1 - ((1 - factor) * w);
            }
        }

        return this;
    }

    /// <summary>
    /// A crease: pixels near the line through (<paramref name="x"/>, <paramref name="y"/>) at
    /// <paramref name="degrees"/> move across it by up to <paramref name="shift"/> pixels, falling
    /// off as a Gaussian of the distance from the line (<paramref name="width"/> pixels). The
    /// symbol keeps its outline but its modules near the line sit off any single map.
    /// </summary>
    public Scene Crease(double x, double y, double degrees, double shift, double width)
    {
        double a = degrees * Math.PI / 180;
        double nx = -Math.Sin(a);
        double ny = Math.Cos(a);
        double[] source = (double[])_pixels.Clone();
        for (int py = 0; py < Height; py++)
        {
            for (int px = 0; px < Width; px++)
            {
                double d = ((px - x) * nx) + ((py - y) * ny);
                double move = shift * Math.Exp(-(d * d) / (width * width));
                double sx = Math.Clamp(px - (move * nx), 0, Width - 1.001);
                double sy = Math.Clamp(py - (move * ny), 0, Height - 1.001);
                int x0 = (int)sx;
                int y0 = (int)sy;
                double fx = sx - x0;
                double fy = sy - y0;
                double top = (source[(y0 * Width) + x0] * (1 - fx)) + (source[(y0 * Width) + x0 + 1] * fx);
                double bottom = (source[((y0 + 1) * Width) + x0] * (1 - fx)) + (source[((y0 + 1) * Width) + x0 + 1] * fx);
                _pixels[(py * Width) + px] = (top * (1 - fy)) + (bottom * fy);
            }
        }

        return this;
    }

    /// <summary>Adds Gaussian noise (Box–Muller) with the given standard deviation, seeded.</summary>
    public Scene Noise(double sigma, int seed)
    {
        Random random = new(seed);
        for (int i = 0; i < _pixels.Length; i++)
        {
            double u1 = 1 - random.NextDouble();
            double u2 = random.NextDouble();
            _pixels[i] += sigma * Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }

        return this;
    }

    /// <summary>Scales contrast around mid-grey: 1 = unchanged.</summary>
    public Scene Contrast(double factor, double offset = 0)
    {
        for (int i = 0; i < _pixels.Length; i++)
        {
            _pixels[i] = 128 + ((_pixels[i] - 128) * factor) + offset;
        }

        return this;
    }

    public LuminanceImage ToImage()
    {
        byte[] bytes = new byte[_pixels.Length];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)Math.Clamp(Math.Round(_pixels[i]), 0, 255);
        }

        return LuminanceImage.FromGray8(bytes, Width, Height, Width);
    }

    /// <summary>
    /// Corners of a square of side <paramref name="size"/> (top-left, top-right, bottom-right,
    /// bottom-left) turned <paramref name="degrees"/> in the image plane, then tilted
    /// <paramref name="tiltDegrees"/> out of the plane about an axis at <paramref name="axisDegrees"/>,
    /// and seen through a pinhole camera <paramref name="distance"/> sizes away (a phone held at
    /// about 1.5 code widths gives strong perspective). The centre stays at (cx, cy).
    /// </summary>
    public static (double X, double Y)[] Tilted(double cx, double cy, double size, double degrees, double tiltDegrees, double axisDegrees, double distance = 1.5)
    {
        (double, double)[] local = [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5)];
        double a = degrees * Math.PI / 180;
        double t = tiltDegrees * Math.PI / 180;
        double b = axisDegrees * Math.PI / 180;
        (double X, double Y)[] result = new (double, double)[4];
        for (int i = 0; i < 4; i++)
        {
            (double x, double y) = local[i];
            double rx = (x * Math.Cos(a)) - (y * Math.Sin(a));
            double ry = (x * Math.Sin(a)) + (y * Math.Cos(a));

            // Component across the tilt axis rotates out of the plane by t.
            double along = (rx * Math.Cos(b)) + (ry * Math.Sin(b));
            double across = (-rx * Math.Sin(b)) + (ry * Math.Cos(b));
            double z = across * Math.Sin(t);
            across *= Math.Cos(t);
            double px = (along * Math.Cos(b)) - (across * Math.Sin(b));
            double py = (along * Math.Sin(b)) + (across * Math.Cos(b));
            double f = distance / (distance + z);
            result[i] = (cx + (px * f * size), cy + (py * f * size));
        }

        return result;
    }

    /// <summary>Corners of a square of side <paramref name="size"/> centred at (cx, cy), rotated by <paramref name="degrees"/>, with a perspective tilt that shrinks the far edge by <paramref name="tilt"/> (0 = none).</summary>
    public static (double X, double Y)[] Square(double cx, double cy, double size, double degrees, double tilt = 0, double tiltDegrees = 0)
    {
        (double, double)[] local = [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5)];
        double t = tiltDegrees * Math.PI / 180;
        double a = degrees * Math.PI / 180;
        (double X, double Y)[] result = new (double, double)[4];
        for (int i = 0; i < 4; i++)
        {
            (double x, double y) = local[i];

            // Tilt: points on the far side of the tilt axis move towards the centre line.
            double along = (x * Math.Cos(t)) + (y * Math.Sin(t));
            double shrink = 1 - (tilt * (along + 0.5));
            double across = (-x * Math.Sin(t)) + (y * Math.Cos(t));
            across *= shrink;
            x = (along * Math.Cos(t)) - (across * Math.Sin(t));
            y = (along * Math.Sin(t)) + (across * Math.Cos(t));
            double rx = (x * Math.Cos(a)) - (y * Math.Sin(a));
            double ry = (x * Math.Sin(a)) + (y * Math.Cos(a));
            result[i] = (cx + (rx * size), cy + (ry * size));
        }

        return result;
    }

    private static double Min((double X, double Y)[] p, bool x) => Math.Min(Math.Min(x ? p[0].X : p[0].Y, x ? p[1].X : p[1].Y), Math.Min(x ? p[2].X : p[2].Y, x ? p[3].X : p[3].Y));

    private static double Max((double X, double Y)[] p, bool x) => Math.Max(Math.Max(x ? p[0].X : p[0].Y, x ? p[1].X : p[1].Y), Math.Max(x ? p[2].X : p[2].Y, x ? p[3].X : p[3].Y));

    /// <summary>Solves the 8 projective coefficients mapping <paramref name="from"/> to <paramref name="to"/> (test-only Gaussian elimination).</summary>
    private static double[] Solve((double X, double Y)[] from, (double X, double Y)[] to)
    {
        double[,] m = new double[8, 9];
        for (int k = 0; k < 4; k++)
        {
            (double u, double v) = from[k];
            (double x, double y) = to[k];
            m[2 * k, 0] = u;
            m[2 * k, 1] = v;
            m[2 * k, 2] = 1;
            m[2 * k, 6] = -u * x;
            m[2 * k, 7] = -v * x;
            m[2 * k, 8] = x;
            m[(2 * k) + 1, 3] = u;
            m[(2 * k) + 1, 4] = v;
            m[(2 * k) + 1, 5] = 1;
            m[(2 * k) + 1, 6] = -u * y;
            m[(2 * k) + 1, 7] = -v * y;
            m[(2 * k) + 1, 8] = y;
        }

        for (int c = 0; c < 8; c++)
        {
            int p = c;
            for (int r = c + 1; r < 8; r++)
            {
                if (Math.Abs(m[r, c]) > Math.Abs(m[p, c]))
                {
                    p = r;
                }
            }

            for (int k = 0; k < 9; k++)
            {
                (m[c, k], m[p, k]) = (m[p, k], m[c, k]);
            }

            for (int r = 0; r < 8; r++)
            {
                if (r != c)
                {
                    double f = m[r, c] / m[c, c];
                    for (int k = c; k < 9; k++)
                    {
                        m[r, k] -= f * m[c, k];
                    }
                }
            }
        }

        double[] h = new double[8];
        for (int i = 0; i < 8; i++)
        {
            h[i] = m[i, 8] / m[i, i];
        }

        return h;
    }
}
