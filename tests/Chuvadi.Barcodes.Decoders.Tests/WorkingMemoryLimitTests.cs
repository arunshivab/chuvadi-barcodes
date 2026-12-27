using System;
using System.Collections.Generic;
using System.Threading;
using Chuvadi.Barcodes.Decoders.Detection;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// <see cref="ReadLimits.MaxWorkingBytes"/> bounds finder detection and grouping whatever
/// <see cref="ReadLimits.MaxFinderCandidates"/> (L-3) and <see cref="ReadLimits.MaxGroupingEvaluations"/>
/// (L-10) are set to (L-11, D-038).
/// </summary>
public sealed class WorkingMemoryLimitTests
{
    private const long SmallBudget = 64L * 1024 * 1024;

    public static TheoryData<string> LiftedLimits => new() { "default with L-3 and L-10 lifted", "trusted input" };

    [Theory]
    [MemberData(nameof(LiftedLimits))]
    public void LiftedFinderAndGroupingLimitsStillStopAtMaxWorkingBytes(string name)
    {
        ReadLimits limits = name == "trusted input"
            ? ReadLimits.ForTrustedInput() with { MaxFinderCandidates = int.MaxValue, MaxGroupingEvaluations = long.MaxValue, MaxWorkingBytes = SmallBudget }
            : ReadLimits.Default with { MaxFinderCandidates = int.MaxValue, MaxGroupingEvaluations = long.MaxValue, MaxWorkingBytes = SmallBudget };

        Action read = () => BarcodeReader.Read(Flood(), new ReadOptions { Limits = limits });

        read.Should().Throw<BarcodeLimitExceededException>()
            .Which.LimitName.Should().Be(nameof(ReadLimits.MaxWorkingBytes));
    }

    [Fact]
    public void TheFloodReadsWithinTheDefaultLimits()
    {
        BarcodeReader.Read(Flood()).Should().BeEmpty();
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(1_000L)]
    [InlineData(123_457L)]
    public void GroupingStopsAtExactlyMaxGroupingEvaluations(long evaluations)
    {
        ReadLimits limits = ReadLimits.Default with { MaxFinderCandidates = int.MaxValue, MaxGroupingEvaluations = evaluations };

        FinderGrouper.Group(Lattice(30), limits, CancellationToken.None, out GroupingStats stats);

        stats.Evaluations.Should().Be(evaluations);
    }

    [Fact]
    public void GroupingWithoutABudgetCountsEveryPairAndTriple()
    {
        ReadLimits limits = ReadLimits.Default with { MaxFinderCandidates = int.MaxValue, MaxGroupingEvaluations = long.MaxValue };

        FinderGrouper.Group(Lattice(15), limits, CancellationToken.None, out GroupingStats stats);

        long pairs = 225L * 224 / 2;
        stats.CandidatesUsed.Should().Be(225);
        stats.Evaluations.Should().BeGreaterThan(pairs, "every pair is tested and some triples are scored");
    }

    [Fact]
    public void GroupingStopsAtMaxWorkingBytesWithTheBudgetLifted()
    {
        // 900 candidates, every one compatible with many others: over 2 million triples are scored
        // if nothing stops it. The plan passes 64 MB long before that.
        ReadLimits limits = ReadLimits.Default with { MaxFinderCandidates = int.MaxValue, MaxGroupingEvaluations = long.MaxValue, MaxWorkingBytes = SmallBudget };

        Action group = () => FinderGrouper.Group(Lattice(30), limits, CancellationToken.None);

        group.Should().Throw<BarcodeLimitExceededException>()
            .Which.LimitName.Should().Be(nameof(ReadLimits.MaxWorkingBytes));
    }

    [Fact]
    public void GroupingUsesOnlyMaxFinderCandidates()
    {
        ReadLimits limits = ReadLimits.Default with { MaxFinderCandidates = 50, MaxGroupingEvaluations = long.MaxValue };

        List<FinderTriple> triples = FinderGrouper.Group(Lattice(30), limits, CancellationToken.None, out GroupingStats stats);

        stats.CandidatesUsed.Should().Be(50);
        triples.Should().NotBeEmpty();
        triples.Should().OnlyContain(t => t.TopLeft < 50 && t.TopRight < 50 && t.BottomLeft < 50);
    }

    [Fact]
    public void GroupingAllocatesNoMoreThanItPlans()
    {
        ReadLimits limits = ReadLimits.Default with { MaxFinderCandidates = int.MaxValue, MaxGroupingEvaluations = long.MaxValue };
        List<FinderCandidate> lattice = Lattice(15);
        FinderGrouper.Group(lattice, limits, CancellationToken.None, out _);

        long before = GC.GetAllocatedBytesForCurrentThread();
        FinderGrouper.Group(lattice, limits, CancellationToken.None, out GroupingStats stats);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        allocated.Should().BeLessThanOrEqualTo(stats.PlannedBytes);
        stats.PlannedBytes.Should().BeLessThan(4 * allocated, "the plan is an upper bound, not a guess far above it");
    }

    [Theory]
    [InlineData("flood")]
    [InlineData("noise")]
    public void DetectionAllocatesNoMoreThanItPlans(string name)
    {
        LuminanceImage image = name == "flood" ? Flood() : Noise(1600, 7);
        GreyImage grey = GreyImage.From(image);
        BlockThreshold threshold = BlockThreshold.Compute(grey, local: true);
        FinderDetector.Find(grey, threshold, inverted: false, ReadLimits.Default, CancellationToken.None, out _);

        long before = GC.GetAllocatedBytesForCurrentThread();
        FinderDetector.Find(grey, threshold, inverted: false, ReadLimits.Default, CancellationToken.None, out long planned);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        allocated.Should().BeLessThanOrEqualTo(planned);
        planned.Should().BeLessThan(4 * allocated, "the plan is an upper bound, not a guess far above it");
    }

    [Fact]
    public void DetectionStopsAtMaxWorkingBytes()
    {
        GreyImage grey = GreyImage.From(Flood());
        BlockThreshold threshold = BlockThreshold.Compute(grey, local: true);
        FinderDetector.Find(grey, threshold, inverted: false, ReadLimits.Default, CancellationToken.None, out long planned);
        ReadLimits tight = ReadLimits.Default with { MaxWorkingBytes = planned / 2 };

        Action find = () => FinderDetector.Find(grey, threshold, inverted: false, tight, CancellationToken.None);

        find.Should().Throw<BarcodeLimitExceededException>()
            .Which.LimitName.Should().Be(nameof(ReadLimits.MaxWorkingBytes));
    }

    /// <summary>A side × side lattice of equal finder candidates, 40 px apart, 2 px modules.</summary>
    private static List<FinderCandidate> Lattice(int side)
    {
        List<FinderCandidate> candidates = [];
        for (int j = 0; j < side; j++)
        {
            for (int i = 0; i < side; i++)
            {
                candidates.Add(new FinderCandidate(20 + (i * 40), 20 + (j * 40), 2, 0));
            }
        }

        return candidates;
    }

    /// <summary>Seeded uniform noise, side × side pixels.</summary>
    private static LuminanceImage Noise(int side, int seed)
    {
        byte[] pixels = new byte[side * side];
        new Random(seed).NextBytes(pixels);
        return LuminanceImage.FromGray8(pixels, side, side, side);
    }

    /// <summary>10,000 finder-like squares (7 × 7 rings with cores, 2 px per module) on 1,600 × 1,600 pixels.</summary>
    internal static LuminanceImage Flood()
    {
        const int Size = 1600;
        byte[] pixels = new byte[Size * Size];
        Array.Fill(pixels, (byte)255);
        for (int j = 0; j < 100; j++)
        {
            for (int i = 0; i < 100; i++)
            {
                Fill(pixels, Size, i * 16, j * 16, 14, 0);
                Fill(pixels, Size, (i * 16) + 2, (j * 16) + 2, 10, 255);
                Fill(pixels, Size, (i * 16) + 4, (j * 16) + 4, 6, 0);
            }
        }

        return LuminanceImage.FromGray8(pixels, Size, Size, Size);
    }

    private static void Fill(byte[] pixels, int stride, int x, int y, int side, byte value)
    {
        for (int dy = 0; dy < side; dy++)
        {
            pixels.AsSpan(((y + dy) * stride) + x, side).Fill(value);
        }
    }
}
