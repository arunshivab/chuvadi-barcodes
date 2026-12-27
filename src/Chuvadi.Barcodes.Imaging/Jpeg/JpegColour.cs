using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Imaging.Jpeg;

/// <summary>Upsamples component planes and converts them to output pixels or luminance.</summary>
/// <remarks>
/// Upsampling: box (sample replication), Rule 5 B-68. YCbCr → RGB: ITU-T T.871 clause 7,
/// rounded and clamped. Three components are RGB when an Adobe APP14 transform of 0 is
/// present, or when the component identifiers are 'R', 'G', 'B' with no APP14; otherwise
/// YCbCr. Four components are CMYK (APP14 transform 0 or none) or YCCK (transform 2), stored
/// inverted as Adobe applications write them; for YCCK the YCC triple converts to the
/// complement of the stored CMY (TRACE U-17, both inferred from oracle output). For
/// <c>Read</c>, each RGB channel is stored C·K/255 (an approximation, no colour management).
/// Luminance for one- and two-component and YCbCr images is the first plane itself (B-67,
/// B-70a); for RGB the BT.601 luma; for CMYK/YCCK the B-69 formula.
/// </remarks>
internal static class JpegColour
{
    public static bool LumaIsFirstPlane(int componentCount, int adobeTransform, IReadOnlyList<Component> components) =>
        componentCount <= 2 || (componentCount == 3 && !IsRgb(adobeTransform, components));

    /// <summary>Writes image rows [<paramref name="yStart"/>, <paramref name="yEnd"/>) into the sink from the planes.</summary>
    public static void ConvertRows(JpegDecoder frame, IReadOnlyList<Component> components, bool luminanceOnly, PixelSink sink, int yStart, int yEnd)
    {
        int width = frame.Width;
        int n = components.Count;
        bool firstPlane = luminanceOnly ? LumaIsFirstPlane(n, frame.AdobeTransform, components) : n <= 2;
        Span<byte> raw = sink.Raw;
        bool rgbInput = n == 3 && IsRgb(frame.AdobeTransform, components);
        bool ycck = n == 4 && frame.AdobeTransform == 2;
        int planes = firstPlane ? 1 : n;
        Span<int> starts = stackalloc int[planes];
        int[][] columns = new int[planes][];
        for (int i = 0; i < planes; i++)
        {
            columns[i] = components[i].ColumnMap(width, frame.HMax);
        }

        for (int y = yStart; y < yEnd; y++)
        {
            for (int i = 0; i < planes; i++)
            {
                Component c = components[i];
                int planeRow = (y * c.V / frame.VMax) - (c.PlaneBlockRow * 8);
                starts[i] = planeRow * c.BlocksPerLine * 8;
            }

            if (firstPlane)
            {
                byte[] plane = components[0].Plane;
                int[] map = columns[0];
                for (int x = 0; x < width; x++)
                {
                    raw[(y * width) + x] = plane[starts[0] + map[x]];
                }

                continue;
            }

            byte[] p0 = components[0].Plane, p1 = components[1].Plane, p2 = components[2].Plane;
            int[] m0 = columns[0], m1 = columns[1], m2 = columns[2];
            for (int x = 0; x < width; x++)
            {
                byte s0 = p0[starts[0] + m0[x]];
                byte s1 = p1[starts[1] + m1[x]];
                byte s2 = p2[starts[2] + m2[x]];
                byte r;
                byte g;
                byte b;
                if (rgbInput)
                {
                    (r, g, b) = (s0, s1, s2);
                }
                else if (n == 3)
                {
                    (r, g, b) = YccToRgb(s0, s1, s2);
                }
                else
                {
                    byte k = components[3].Plane[starts[3] + columns[3][x]];
                    if (ycck)
                    {
                        (byte c0, byte c1, byte c2) = YccToRgb(s0, s1, s2);
                        (s0, s1, s2) = ((byte)(255 - c0), (byte)(255 - c1), (byte)(255 - c2));
                    }

                    if (luminanceOnly)
                    {
                        // B-69: C = 255 − stored (Adobe inversion); lum = 255 − min(255, 0.299C + 0.587M + 0.114Y + K).
                        int ink = (((299 * (255 - s0)) + (587 * (255 - s1)) + (114 * (255 - s2)) + 500) / 1000) + (255 - k);
                        raw[(y * width) + x] = (byte)(255 - Math.Min(255, ink));
                        continue;
                    }

                    r = (byte)(((s0 * k) + 127) / 255);
                    g = (byte)(((s1 * k) + 127) / 255);
                    b = (byte)(((s2 * k) + 127) / 255);
                }

                int i = (y * width) + x;
                if (luminanceOnly)
                {
                    raw[i] = LuminanceImage.Luma(r, g, b);
                }
                else
                {
                    raw[3 * i] = r;
                    raw[(3 * i) + 1] = g;
                    raw[(3 * i) + 2] = b;
                }
            }
        }
    }

    private static bool IsRgb(int adobeTransform, IReadOnlyList<Component> components) =>
        adobeTransform == 0
        || (adobeTransform < 0 && components.Count == 3 && components[0].Id == 'R' && components[1].Id == 'G' && components[2].Id == 'B');

    /// <summary>T.871 clause 7: R = Y + 1.402(Cr − 128); G = Y − (0.114·1.772(Cb − 128) + 0.299·1.402(Cr − 128)) / 0.587; B = Y + 1.772(Cb − 128).</summary>
    private static (byte R, byte G, byte B) YccToRgb(byte y, byte cb, byte cr)
    {
        double u = cb - 128;
        double v = cr - 128;
        return (
            Clamp(y + (1.402 * v)),
            Clamp(y - (((0.114 * 1.772 * u) + (0.299 * 1.402 * v)) / 0.587)),
            Clamp(y + (1.772 * u)));
    }

    private static byte Clamp(double value) => (byte)Math.Clamp((int)Math.Round(value, MidpointRounding.AwayFromZero), 0, 255);
}
