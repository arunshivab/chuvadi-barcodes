using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests.Tuning;

/// <summary>
/// The corpus used to choose <c>BlockThreshold</c>'s block size and minimum contrast (similarity
/// check 3, R-8; TRACE §14). It is harder than the T3 bar on purpose, so that settings can be
/// told apart: 8 conditions × 16 cases, plus 24 images that hold no symbol.
/// </summary>
/// <remarks>
/// <c>tools/tune_threshold.py</c> rebuilds with each candidate pair and runs this test with
/// <c>CHUVADI_TUNING_OUT</c> set, which appends one line of results to that file. In a normal run
/// the variable is unset and the test only checks the chosen values still read the corpus well.
/// </remarks>
public sealed class ThresholdTuningCorpus
{
    public static readonly string[] Conditions = ["blur", "contrast", "light", "shadow", "noise", "small", "combined", "large"];

    [Fact]
    public void Corpus()
    {
        int read = 0;
        long corrections = 0;
        int total = 0;
        Dictionary<string, int> perCondition = [];
        Stopwatch watch = Stopwatch.StartNew();
        foreach (string condition in Conditions)
        {
            int hits = 0;
            for (int k = 0; k < 16; k++)
            {
                (LuminanceImage image, string text) = Case(condition, k);
                total++;
                IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
                if (results.Count == 1 && results[0].Text == text)
                {
                    hits++;
                    corrections += results[0].Qr!.CorrectedCodewords + results[0].Qr!.ErasedCodewords;
                }
            }

            perCondition[condition] = hits;
            read += hits;
        }

        int falseResults = 0;
        for (int k = 0; k < 24; k++)
        {
            falseResults += BarcodeReader.Read(Empty(k)).Count;
        }

        watch.Stop();
        string? output = Environment.GetEnvironmentVariable("CHUVADI_TUNING_OUT");
        if (output is not null)
        {
            string line = string.Create(CultureInfo.InvariantCulture, $"{Environment.GetEnvironmentVariable("CHUVADI_TUNING_LABEL")}\tread={read}/{total}\tcorr={corrections}\tfalse={falseResults}\tms={watch.ElapsedMilliseconds}\t{string.Join(" ", perCondition)}\n");
            File.AppendAllText(output, line);
            return;
        }

        falseResults.Should().Be(0);
        read.Should().BeGreaterThanOrEqualTo(MinimumRead, string.Join(" ", perCondition));
    }

    /// <summary>The chosen settings' score on this corpus, less a small allowance for platform floating-point differences (TRACE §14).</summary>
    private const int MinimumRead = 82;

    private static (LuminanceImage Image, string Text) Case(string condition, int k)
    {
        int version = new[] { 2, 5, 7, 10, 15, 25 }[k % 6];
        string text = "Tuning " + condition + " " + k.ToString(CultureInfo.InvariantCulture);
        QrSymbol symbol = QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = QrErrorCorrectionLevel.M });
        LuminanceImage render = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 1 });
        double moduleSize = condition switch
        {
            "small" => 1.25 + (k * 0.05),
            "large" => 10 + (k * 0.9),
            _ => 4,
        };
        double size = render.Width * moduleSize;
        int canvas = (int)(size * 1.5) + 24;
        Scene scene = new(canvas, canvas, 230);
        scene.Place(render, Scene.Square(canvas / 2.0, canvas / 2.0, size, (k * 23) % 360, condition == "combined" ? 0.1 : 0, k * 31));
        double blurModules = condition switch
        {
            "blur" => 0.45 + (k * 0.02),
            "combined" => 0.45,
            _ => 0.35,
        };
        scene.Blur(blurModules * moduleSize);
        switch (condition)
        {
            case "contrast":
                scene.Contrast(0.10 + (k * 0.01), -30 + (4 * k));
                break;
            case "light":
                scene.Light(1.0, 0.05 + (k * 0.0125), 1.0, 0.5);
                break;
            case "shadow":
                scene.Shadow(canvas / 2.0, canvas / 2.0, 20 + (k * 9), 0.25 + (k * 0.02), 3);
                break;
            case "noise":
                scene.Noise(30 + (k * 1.6), k);
                break;
            case "combined":
                scene.Contrast(0.3).Light(1.0, 0.4, 0.8, 1.0).Noise(12, k);
                break;
            case "large":
                scene.Contrast(0.2, 20).Light(0.6, 1.0, 1.0, 0.5);
                break;
            default:
                break;
        }

        return (scene.ToImage(), text);
    }

    private static LuminanceImage Empty(int k)
    {
        Scene scene = new(480, 360, 40 + (k * 8));
        Random random = new(k);
        for (int i = 0; i < 60; i++)
        {
            // Random dark and light rectangles, a few of them square: texture without a symbol.
            double w = 4 + (random.NextDouble() * 40);
            double h = random.Next(3) == 0 ? w : 4 + (random.NextDouble() * 40);
            byte[] fill = [(byte)random.Next(256)];
            double x = random.NextDouble() * 480;
            double y = random.NextDouble() * 360;
            scene.Place(LuminanceImage.FromGray8(fill, 1, 1, 1), [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]);
        }

        return scene.Blur(1 + (k % 3)).Noise(k % 4 * 6, k).ToImage();
    }
}
