using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Every read limit checked by count, not by the clock (0.2.0 T1).</summary>
public sealed class ReadStatsTests
{
    [Fact]
    public void NormalRunsThreePassesPerPolarityWhenNothingIsFound()
    {
        ReadStats stats = Read(WorkingMemoryLimitTests.Flood(), new ReadOptions());

        stats.Passes.Should().HaveCount(6);
        stats.Passes.Select(p => (p.Inverted, p.Local, p.Block)).Should().Equal(
            (false, true, 8), (false, true, 4), (false, false, 8),
            (true, true, 8), (true, true, 4), (true, false, 8));
        stats.Passes.Should().OnlyContain(p => !p.Tile);
    }

    [Fact]
    public void FastRunsOnePass()
    {
        ReadStats stats = Read(WorkingMemoryLimitTests.Flood(), new ReadOptions { Effort = ReadEffort.Fast });

        stats.Passes.Should().ContainSingle().Which.Should().Match<PassStats>(p => p.Local && p.Block == 8 && !p.Inverted);
    }

    [Fact]
    public void TheFloodStaysWithinEveryCountLimit()
    {
        ReadLimits limits = ReadLimits.Default;

        ReadStats stats = Read(WorkingMemoryLimitTests.Flood(), new ReadOptions());

        stats.Passes.Should().OnlyContain(p => p.CandidatesGrouped == Math.Min(p.CandidatesFound, limits.MaxFinderCandidates), "L-3 cuts grouping to the first candidates");
        stats.Passes.Should().Contain(p => p.CandidatesFound > limits.MaxFinderCandidates, "the flood is larger than L-3");
        stats.Passes.Should().OnlyContain(p => p.GroupingEvaluations <= limits.MaxGroupingEvaluations, "L-10");
        stats.Passes.Should().OnlyContain(p => p.ThresholdBytes <= limits.MaxWorkingBytes && p.DetectionBytes <= limits.MaxWorkingBytes && p.GroupingBytes <= limits.MaxWorkingBytes, "L-11");
        stats.Attempts.Should().BeLessThanOrEqualTo(limits.MaxSymbolAttempts, "L-4");
        stats.Rejections.Should().BeLessThanOrEqualTo(limits.MaxSymbolAttempts * 16);
        stats.Results.Should().Be(0);
    }

    [Fact]
    public void TheRejectionCapStopsTheFloodExactly()
    {
        ReadOptions options = new() { Limits = ReadLimits.Default with { MaxSymbolAttempts = 2 } };

        ReadStats stats = Read(WorkingMemoryLimitTests.Flood(), options);

        stats.Rejections.Should().Be(2 * 16, "16 candidates may be turned away per allowed attempt");
        stats.Attempts.Should().BeLessThanOrEqualTo(2);
    }

    [Fact]
    public void GroupingStopsAtTheEvaluationBudgetOnEveryCrowdedPass()
    {
        ReadOptions options = new() { Limits = ReadLimits.Default with { MaxGroupingEvaluations = 5_000 } };

        ReadStats stats = Read(WorkingMemoryLimitTests.Flood(), options);

        stats.Passes.Should().OnlyContain(p => p.GroupingEvaluations <= 5_000);
        stats.Passes.Where(p => p.CandidatesGrouped >= 200).Should().NotBeEmpty()
            .And.OnlyContain(p => p.GroupingEvaluations == 5_000, "a crowded pass runs until the budget stops it");
    }

    [Fact]
    public void ResultsAndAttemptsAreCounted()
    {
        QrSymbol symbol = QrEncoder.Encode("COUNTED", new QrEncodeOptions { Version = 2 });
        ReadStats stats = new();

        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 4 }), new ReadOptions(), CancellationToken.None, stats);

        results.Should().ContainSingle();
        stats.Results.Should().Be(1);
        stats.Attempts.Should().BeGreaterThanOrEqualTo(1);
        stats.Passes.Select(p => (p.Inverted, p.Block)).Should().Equal(
            new[] { (false, 8), (true, 8) },
            "once a symbol is found, Normal skips the 4-px and global passes in both polarities (T5-18)");
    }

    [Fact]
    public void MaxResultsIsCounted()
    {
        QrSymbol symbol = QrEncoder.Encode("ONE", new QrEncodeOptions { Version = 1 });
        LuminanceImage image = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 4 });
        LuminanceImage twice = Side(image, image);

        ReadStats all = Read(twice, new ReadOptions());
        ReadStats one = Read(twice, new ReadOptions { Limits = ReadLimits.Default with { MaxResults = 1 } });

        all.Results.Should().Be(2);
        one.Results.Should().Be(1);
    }

    internal static ReadStats Read(LuminanceImage image, ReadOptions options)
    {
        ReadStats stats = new();
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image, options, CancellationToken.None, stats);
        stats.Results.Should().Be(results.Count, "the count matches what was returned");
        return stats;
    }

    private static LuminanceImage Side(LuminanceImage left, LuminanceImage right)
    {
        int width = left.Width + right.Width;
        int height = Math.Max(left.Height, right.Height);
        byte[] pixels = new byte[width * height];
        Array.Fill(pixels, (byte)255);
        Copy(left, pixels, width, 0);
        Copy(right, pixels, width, left.Width);
        return LuminanceImage.FromGray8(pixels, width, height, width);
    }

    private static void Copy(LuminanceImage image, byte[] pixels, int stride, int x)
    {
        ReadOnlySpan<byte> source = image.Pixels.Span;
        for (int y = 0; y < image.Height; y++)
        {
            source.Slice(y * image.Stride, image.Width).CopyTo(pixels.AsSpan((y * stride) + x, image.Width));
        }
    }
}
