using System;
using System.Collections.Generic;
using System.Globalization;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;

namespace Chuvadi.Barcodes.Conformance.Tests.Camera;

/// <summary>One synthetic camera image and what it holds.</summary>
internal sealed record CameraCase(string Family, string Condition, int Level, int Index, int Version, string Ecl, string Text);

/// <summary>
/// The synthetic camera corpus (Rule 5 §5 "Reader synthetic", T5): 8 conditions × 8 severity
/// levels, 70 QR and 20 Micro QR images per cell, 5,760 images. Every image is made from a fixed
/// seed by our encoder and the test-only <see cref="Scene"/>, so every reader sees the same
/// pixels. Texts are ASCII so that every reader's text output can be compared exactly.
/// </summary>
/// <remarks>
/// Every image has a camera baseline: any rotation, a light blur (0.35 module), a little noise
/// and print contrast (dark about 36, light about 212). Each condition then turns one factor up
/// over its 8 levels:
/// rotation (0–315° in 45° steps, plus a per-image offset), perspective (real 3-D tilt 0–45°,
/// pinhole camera at 1.5 code widths), blur (σ 0–1.75 modules), noise (σ 0–63 grey levels),
/// scale (1.5–12 px per module), light (a falling gradient, vignette and, from level 4, a hard
/// shadow), JPEG (quality 95 down to 20, applied by <c>tools/bench_camera.py</c>) and curl
/// (flat, then a cylinder of radius 10 down to 2 code widths).
/// </remarks>
internal static class CameraCorpus
{
    public static readonly string[] Conditions = ["rotation", "perspective", "blur", "noise", "scale", "light", "jpeg", "curl"];

    public static readonly int[] JpegQuality = [95, 85, 75, 60, 50, 40, 30, 20];

    private static readonly double[] ScalePixels = [1.5, 2, 2.5, 3, 4, 6, 9, 12];

    private static readonly double[] CurlRadius = [0, 10, 8, 6, 5, 4, 3, 2];

    public static IEnumerable<CameraCase> Cases()
    {
        foreach ((string family, int perCell) in new[] { ("qr", 70), ("microqr", 20) })
        {
            foreach (string condition in Conditions)
            {
                for (int level = 0; level < 8; level++)
                {
                    for (int index = 0; index < perCell; index++)
                    {
                        yield return Describe(family, condition, level, index);
                    }
                }
            }
        }
    }

    public static CameraCase Describe(string family, string condition, int level, int index)
    {
        string id = string.Create(CultureInfo.InvariantCulture, $"{condition} {level} {index}");
        if (family == "qr")
        {
            int version = new[] { 1, 2, 3, 4, 5, 7, 10, 15, 20, 25 }[index % 10];
            string ecl = "LMQH"[(index / 10) % 4].ToString();
            QrErrorCorrectionLevel level2 = Enum.Parse<QrErrorCorrectionLevel>(ecl);
            string text = Fill("CAMERA " + id.ToUpperInvariant() + " ", "SAMPLE TEXT 0123456789 ", t => Fits(() => QrEncoder.Encode(t, new QrEncodeOptions { Version = version, ErrorCorrection = level2 })));
            return new CameraCase(family, condition, level, index, version, ecl, text);
        }

        (int micro, string microEcl) = new[] { (1, "DetectionOnly"), (2, "L"), (2, "M"), (3, "L"), (3, "M"), (4, "L"), (4, "M"), (4, "Q") }[index % 8];
        MicroQrErrorCorrectionLevel microLevel = Enum.Parse<MicroQrErrorCorrectionLevel>(microEcl);
        string prefix = micro == 1 ? string.Create(CultureInfo.InvariantCulture, $"{level}{index:D2}") : string.Create(CultureInfo.InvariantCulture, $"M{level} {index} ");
        string filler = micro <= 2 ? "0123456789" : "MICRO 0123456789 ";
        string microText = Fill(prefix, micro == 1 ? "0123456789" : filler, t => Fits(() => MicroQrEncoder.Encode(t, new MicroQrEncodeOptions { Version = micro, ErrorCorrection = microLevel })));
        return new CameraCase(family, condition, level, index, micro, microEcl, microText);
    }

    /// <summary>Renders a case: the clean canvas for "jpeg" (the script compresses it), the finished image otherwise.</summary>
    public static LuminanceImage Render(CameraCase c)
    {
        ArgumentNullException.ThrowIfNull(c);
        MatrixSymbol symbol = c.Family == "qr"
            ? QrEncoder.Encode(c.Text, new QrEncodeOptions { Version = c.Version, ErrorCorrection = Enum.Parse<QrErrorCorrectionLevel>(c.Ecl) })
            : MicroQrEncoder.Encode(c.Text, new MicroQrEncodeOptions { Version = c.Version, ErrorCorrection = Enum.Parse<MicroQrErrorCorrectionLevel>(c.Ecl) });
        LuminanceImage render = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 1 });
        Random random = new(Seed(c));
        double px = c.Condition == "scale" ? ScalePixels[c.Level] : 4;
        double size = render.Width * px;
        int canvas = (int)Math.Ceiling(size * 1.6) + 32;
        Scene scene = new(canvas, canvas, 235);
        double angle = c.Condition == "rotation" ? (c.Level * 45) + (random.NextDouble() * 45) : random.NextDouble() * 360;
        double centre = canvas / 2.0;
        if (c.Condition == "curl" && c.Level > 0)
        {
            scene.PlaceOnCylinder(render, centre, centre, size, CurlRadius[c.Level] * size, angle);
        }
        else if (c.Condition == "perspective")
        {
            scene.Place(render, Scene.Tilted(centre, centre, size, angle, c.Level * 45.0 / 7, random.NextDouble() * 360));
        }
        else
        {
            scene.Place(render, Scene.Square(centre, centre, size, angle));
        }

        double blur = c.Condition == "blur" ? c.Level * 0.25 : 0.35;
        scene.Blur(Math.Max(blur, 0.35) * px);
        if (c.Condition == "light")
        {
            double strength = c.Level / 7.0;
            scene.Light(1.0, 1.0 - (0.7 * strength), 1.0, 1.0 - (0.3 * strength)).Vignette(1.0 - (0.6 * strength));
            if (c.Level >= 4)
            {
                scene.Shadow(centre, centre, random.NextDouble() * 360, 0.7 - ((c.Level - 4) * 0.1), 3);
            }
        }

        scene.Contrast(0.75, 4);
        double noise = c.Condition == "noise" ? c.Level * 9 : 4;
        scene.Noise(noise, Seed(c) + 1);
        return scene.ToImage();
    }

    /// <summary>A fixed seed per case (not <see cref="HashCode"/>, which is seeded differently in every process).</summary>
    private static int Seed(CameraCase c) => ((c.Family == "qr" ? 0 : 1) * 1_000_003) + (Array.IndexOf(Conditions, c.Condition) * 10_007) + (c.Level * 1_009) + c.Index;

    private static bool Fits(Action encode)
    {
        try
        {
            encode();
            return true;
        }
        catch (BarcodeEncodingException)
        {
            return false;
        }
    }

    /// <summary>The longest prefix + filler text (at most 400 characters) that still fits.</summary>
    private static string Fill(string prefix, string filler, Func<string, bool> fits)
    {
        string full = prefix;
        while (full.Length < 400)
        {
            full += filler;
        }

        int lo = Math.Min(prefix.Length, 1);
        int hi = 400;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (fits(full[..mid]))
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return full[..lo];
    }
}
