using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Chuvadi.Barcodes.Imaging;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// Full-resolution retries (T2-3) run only after every first attempt of the read, so they can't use
/// up the attempt budget a later code needs for its first attempt (D-045, Checker F-1 on t2c).
/// </summary>
public sealed class RetryBudgetTests
{
    private static readonly byte[] C18 = Convert.FromHexString("43313820494E5620303132");

    private static LuminanceImage Sheet() =>
        ImageReader.ReadLuminance(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Budget", "sheet-C-crumple-blur.png")));

    [Theory]
    [InlineData(ReadEffort.Normal)]
    [InlineData(ReadEffort.Thorough)]
    public void EveryCodeGetsItsFirstAttemptBeforeRetries(ReadEffort effort)
    {
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(Sheet(), new ReadOptions { Effort = effort });

        results.Should().Contain(r => r.Bytes.ToArray().SequenceEqual(C18), "C18's first attempt must come before any retry");
        results.Should().HaveCountGreaterThanOrEqualTo(10, "the reader read 10 codes here before retries existed");
    }

    [Fact]
    public void RetriesRunAndStayWithinTheBudget()
    {
        ReadStats stats = new();

        BarcodeReader.Read(Sheet(), new ReadOptions { Effort = ReadEffort.Thorough }, CancellationToken.None, stats);

        stats.Retries.Should().BeGreaterThan(0, "this sheet has failed first attempts that refinement can move");
        stats.Attempts.Should().BeLessThanOrEqualTo(ReadLimits.Default.MaxSymbolAttempts);
        stats.Rejections.Should().BeLessThanOrEqualTo(ReadLimits.Default.MaxSymbolAttempts * 16);
    }
}
