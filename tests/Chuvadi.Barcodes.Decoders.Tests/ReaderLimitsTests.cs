using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Imaging;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Limits (L-1 to L-5, L-10, L-11), formats, cancellation, threading and file round trips.</summary>
public sealed class ReaderLimitsTests
{
    private static LuminanceImage Grid(int across, int down, int moduleSize = 3)
    {
        int cell = 40 * moduleSize;
        Scene scene = new(across * cell, down * cell, 255);
        for (int j = 0; j < down; j++)
        {
            for (int i = 0; i < across; i++)
            {
                LuminanceImage symbol = RasterRenderer.Render(QrEncoder.Encode($"cell {i},{j}", new QrEncodeOptions { Version = 2 }), new RasterRenderOptions { ModuleSize = 1 });
                double size = symbol.Width * moduleSize;
                double cx = (i * cell) + (cell / 2.0);
                double cy = (j * cell) + (cell / 2.0);
                scene.Place(symbol, [(cx - (size / 2), cy - (size / 2)), (cx + (size / 2), cy - (size / 2)), (cx + (size / 2), cy + (size / 2)), (cx - (size / 2), cy + (size / 2))]);
            }
        }

        return scene.ToImage();
    }

    [Fact]
    public void StopsAtMaxResults()
    {
        LuminanceImage image = Grid(4, 3);
        BarcodeReader.Read(image).Should().HaveCount(12);
        BarcodeReader.Read(image, new ReadOptions { Limits = ReadLimits.Default with { MaxResults = 5 } }).Should().HaveCount(5);
        BarcodeReader.Read(image, new ReadOptions { Limits = ReadLimits.Default with { MaxSymbolAttempts = 3 } }).Should().HaveCount(3);
    }

    [Fact]
    public void ResultsAreInReadingOrder()
    {
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(Grid(4, 3));
        results.Select(r => r.Text).Should().Equal(Enumerable.Range(0, 12).Select(k => $"cell {k % 4},{k / 4}"));
    }

    [Fact]
    public void AppliesSizeAndMemoryLimits()
    {
        LuminanceImage image = Grid(1, 1);
        FluentActions.Invoking(() => BarcodeReader.Read(image, new ReadOptions { Limits = ReadLimits.Default with { MaxWidth = 50 } }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWidth");
        FluentActions.Invoking(() => BarcodeReader.Read(image, new ReadOptions { Limits = ReadLimits.Default with { MaxPixels = 100 } }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxPixels");
        FluentActions.Invoking(() => BarcodeReader.Read(image, new ReadOptions { Limits = ReadLimits.Default with { MaxWorkingBytes = 100 } }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWorkingBytes");
    }

    [Fact]
    public void HonoursTheFormatFilter()
    {
        LuminanceImage image = Grid(1, 1);
        BarcodeReader.Read(image, new ReadOptions { Formats = BarcodeFormats.MicroQrCode }).Should().BeEmpty();
        BarcodeReader.Read(image, new ReadOptions { Formats = BarcodeFormats.QrCode }).Should().ContainSingle();
    }

    [Fact]
    public void HonoursCancellation()
    {
        using CancellationTokenSource cancel = new();
        cancel.Cancel();
        FluentActions.Invoking(() => BarcodeReader.Read(Grid(1, 1), null, cancel.Token)).Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void FinderFloodStaysBounded()
    {
        // 10,000 finder-like squares (7 × 7 rings with cores) on a 1,600 × 1,600 image.
        int size = 1600;
        byte[] pixels = new byte[size * size];
        Array.Fill(pixels, (byte)255);
        for (int j = 0; j < 100; j++)
        {
            for (int i = 0; i < 100; i++)
            {
                // Nested squares at 2 px per module: dark 7 × 7, light 5 × 5, dark 3 × 3.
                Fill(pixels, size, (i * 16) + 0, (j * 16) + 0, 14, 0);
                Fill(pixels, size, (i * 16) + 2, (j * 16) + 2, 10, 255);
                Fill(pixels, size, (i * 16) + 4, (j * 16) + 4, 6, 0);
            }
        }

        LuminanceImage image = LuminanceImage.FromGray8(pixels, size, size, size);
        ReadLimits limits = ReadLimits.Default;
        Stopwatch watch = Stopwatch.StartNew();
        ReadStats stats = ReadStatsTests.Read(image, new ReadOptions());
        watch.Stop();

        // The bounds, by count (0.2.0 T1, D-041).
        stats.Results.Should().Be(0);
        stats.Passes.Should().OnlyContain(p => p.CandidatesGrouped == Math.Min(p.CandidatesFound, limits.MaxFinderCandidates), "L-3");
        stats.Passes.Should().Contain(p => p.CandidatesGrouped == limits.MaxFinderCandidates, "the flood fills L-3");
        stats.Passes.Should().OnlyContain(p => p.GroupingEvaluations <= limits.MaxGroupingEvaluations, "L-10");
        stats.Attempts.Should().BeLessThanOrEqualTo(limits.MaxSymbolAttempts, "L-4");
        stats.Rejections.Should().BeLessThanOrEqualTo(limits.MaxSymbolAttempts * 16, "L-4 rejections");

        // And the clock: typically under 2 s; 10 s allows for a busy shared runner and still fails a
        // real slowdown (D-037, kept alongside the counts by D-043).
        watch.ElapsedMilliseconds.Should().BeLessThan(10_000, "bounded by L-3, L-4 and L-10");
    }

    [Fact]
    public void GivesTheSameResultsOnManyThreads()
    {
        LuminanceImage image = Grid(3, 2);
        string expected = Describe(BarcodeReader.Read(image));
        string[] seen = new string[16];
        Parallel.For(0, 16, i => seen[i] = Describe(BarcodeReader.Read(image)));
        seen.Should().AllBe(expected);
    }

    [Fact]
    public void ReadsLargeImagesThroughTheReducedDetectionCopy()
    {
        // 2,600 × 2,000 = 5.2 MP > 4 MP: detection runs on a half-size copy, sampling at full size.
        LuminanceImage symbol = RasterRenderer.Render(QrEncoder.Encode("large image", new QrEncodeOptions { Version = 6 }), new RasterRenderOptions { ModuleSize = 1 });
        Scene scene = new(2600, 2000, 230);
        scene.Place(symbol, Scene.Square(1700, 1200, symbol.Width * 7, 17));
        BarcodeResult result = BarcodeReader.Read(scene.Blur(1.0).Noise(6, 2).ToImage()).Should().ContainSingle().Subject;
        result.Text.Should().Be("large image");
        double cx = result.Corners.Average(p => p.X);
        double cy = result.Corners.Average(p => p.Y);
        cx.Should().BeApproximately(1700, 3);
        cy.Should().BeApproximately(1200, 3);
    }

    [Fact]
    public void ReadsThroughPngAndPixelBuffers()
    {
        QrSymbol symbol = QrEncoder.Encode("through a PNG file", new QrEncodeOptions { ErrorCorrection = QrErrorCorrectionLevel.Q });
        byte[] png = PngRenderer.Render(symbol, new PngRenderOptions { ModuleSize = 3, DarkColor = "#203060", LightColor = "#F0E8D0" });
        BarcodeReader.Read(ImageReader.ReadLuminance(png)).Should().ContainSingle().Which.Text.Should().Be("through a PNG file");
        BarcodeReader.Read(ImageReader.Read(png)).Should().ContainSingle().Which.Text.Should().Be("through a PNG file");
    }

    private static string Describe(IReadOnlyList<BarcodeResult> results) =>
        string.Join("|", results.Select(r => $"{r.Text}@{r.Corners[0].X:F3},{r.Corners[0].Y:F3}"));

    private static void Fill(byte[] pixels, int stride, int x, int y, int side, byte value)
    {
        for (int row = y; row < y + side; row++)
        {
            pixels.AsSpan((row * stride) + x, side).Fill(value);
        }
    }
}
