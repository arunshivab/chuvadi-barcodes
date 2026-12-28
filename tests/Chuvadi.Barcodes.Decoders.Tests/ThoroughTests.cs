using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// <see cref="ReadEffort.Thorough"/> (Rule 5 B-82, T5-12): a fine 4-px-block pass, and full-resolution
/// tiles when detection ran on a reduced copy. It spends the same attempt budget (L-4) as Normal.
/// </summary>
public sealed class ThoroughTests
{
    /// <summary>A 12 MP image with small codes at 2 px per module: 1 px per module on the halved detection copy.</summary>
    private static (LuminanceImage Image, string[] Texts) SmallCodesInALargeImage()
    {
        Scene scene = new(4000, 3000, 235);
        List<string> texts = [];
        (double X, double Y)[] places = [(300, 300), (3700, 300), (2000, 1500), (300, 2700), (3700, 2700), (1990, 300)];
        for (int i = 0; i < places.Length; i++)
        {
            string text = "SMALL CODE " + i;
            MatrixSymbol symbol = i == 5
                ? MicroQrEncoder.Encode("M" + i + " 12345", new MicroQrEncodeOptions { Version = 3 })
                : QrEncoder.Encode(text, new QrEncodeOptions { Version = 2 });
            texts.Add(i == 5 ? "M" + i + " 12345" : text);
            LuminanceImage render = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 1 });
            scene.Place(render, Scene.Square(places[i].X, places[i].Y, render.Width * 2.2, 10 + (i * 37)));
        }

        return (scene.Blur(0.5).Noise(3, 1).ToImage(), [.. texts]);
    }

    [Fact]
    public void FindsSmallCodesInALargeImageThatNormalMisses()
    {
        (LuminanceImage image, string[] texts) = SmallCodesInALargeImage();
        IReadOnlyList<BarcodeResult> normal = BarcodeReader.Read(image);
        IReadOnlyList<BarcodeResult> thorough = BarcodeReader.Read(image, new ReadOptions { Effort = ReadEffort.Thorough });
        thorough.Select(r => r.Text).Should().BeEquivalentTo(texts);
        normal.Count.Should().BeLessThan(texts.Length, "the codes are too small for the reduced detection copy, which is what the tiles are for");
    }

    [Fact]
    public void NeverReadsLessThanNormalOnThePhotoSheets()
    {
        foreach (string page in new[] { "A1", "A2", "B", "C", "D" })
        {
            LuminanceImage image = Imaging.ImageReader.ReadLuminance(System.IO.File.ReadAllBytes(System.IO.Path.Combine(System.AppContext.BaseDirectory, "Fixtures", "PhotoSheets", "sheet-" + page + ".png")));
            HashSet<string> normal = [.. BarcodeReader.Read(image).Select(r => System.Convert.ToHexString(r.Bytes.Span))];
            HashSet<string> thorough = [.. BarcodeReader.Read(image, new ReadOptions { Effort = ReadEffort.Thorough }).Select(r => System.Convert.ToHexString(r.Bytes.Span))];
            thorough.Should().BeEquivalentTo(normal, page);
        }
    }

    [Fact]
    public void AFinderFloodInALargeImageStaysBounded()
    {
        // 40 MP of finder-like squares: every tile is full of candidates, and all tiles share one budget.
        int width = 7700;
        int height = 5100;
        byte[] pixels = new byte[width * height];
        System.Array.Fill(pixels, (byte)255);
        for (int y = 40; y + 16 < height; y += 40)
        {
            for (int x = 40; x + 16 < width; x += 40)
            {
                for (int dy = 0; dy < 14; dy++)
                {
                    for (int dx = 0; dx < 14; dx++)
                    {
                        bool inLight = dx >= 2 && dx < 12 && dy >= 2 && dy < 12;
                        bool inCore = dx >= 4 && dx < 10 && dy >= 4 && dy < 10;
                        pixels[((y + dy) * width) + x + dx] = inLight && !inCore ? (byte)255 : (byte)0;
                    }
                }
            }
        }

        ReadLimits limits = ReadLimits.Default;
        Stopwatch watch = Stopwatch.StartNew();
        ReadStats stats = ReadStatsTests.Read(LuminanceImage.FromGray8(pixels, width, height, width), new ReadOptions { Effort = ReadEffort.Thorough });
        watch.Stop();

        // By count (0.2.0 T1, D-041): 3 passes and 15 tiles (5 × 3 of 2,000 px, 400 overlap) per polarity,
        // all sharing one attempt budget.
        stats.Results.Should().Be(0);
        stats.Passes.Count(p => !p.Tile).Should().Be(6);
        stats.Passes.Count(p => p.Tile).Should().Be(30);
        stats.Passes.Should().OnlyContain(p => p.CandidatesGrouped == Math.Min(p.CandidatesFound, limits.MaxFinderCandidates), "L-3");
        stats.Passes.Should().OnlyContain(p => p.GroupingEvaluations <= limits.MaxGroupingEvaluations, "L-10");
        stats.Attempts.Should().BeLessThanOrEqualTo(limits.MaxSymbolAttempts, "L-4, for the whole image");
        stats.Rejections.Should().BeLessThanOrEqualTo(limits.MaxSymbolAttempts * 16, "L-4 rejections, for the whole image");

        // The clock only catches a hang (Auditor-2 measured about 6 s for this image).
        watch.Elapsed.TotalSeconds.Should().BeLessThan(60, "hang backstop");
    }
}
