using System;
using System.Threading;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Tests;

/// <summary>Rule 5 B-81 (direct pixel inputs), B-63 (alpha over white) and the read limits.</summary>
public sealed class PixelInputTests
{
    [Theory]
    [InlineData(0, 1, 3, 3)]
    [InlineData(1, 0, 3, 3)]
    [InlineData(2, 1, 5, 6)] // stride below 2 × 3 bytes
    public void PixelBufferRejectsBadSizes(int width, int height, int stride, int length) =>
        FluentActions.Invoking(() => PixelBuffer.Create(new byte[length], width, height, stride, PixelFormat.Rgb24))
            .Should().Throw<ArgumentOutOfRangeException>();

    [Fact]
    public void PixelBufferRejectsAShortBuffer()
    {
        // (h − 1) × stride + w × bpp = 1 × 8 + 2 × 4 = 16 bytes needed.
        PixelBuffer.Create(new byte[16], 2, 2, 8, PixelFormat.Rgba32).Height.Should().Be(2);
        FluentActions.Invoking(() => PixelBuffer.Create(new byte[15], 2, 2, 8, PixelFormat.Rgba32))
            .Should().Throw<ArgumentException>().Which.ParamName.Should().Be("pixels");
    }

    [Fact]
    public void PixelBufferSizeArithmeticDoesNotOverflow() =>
        FluentActions.Invoking(() => PixelBuffer.Create(new byte[16], int.MaxValue / 2, 3, int.MaxValue, PixelFormat.Bgra32))
            .Should().Throw<ArgumentException>();

    [Fact]
    public void ConvertsEveryFormatToTheSameLuminance()
    {
        // Pixels: opaque red, half-transparent black, fully transparent green (→ white).
        byte[] rgba = [255, 0, 0, 255, 0, 0, 0, 128, 0, 255, 0, 0];
        byte[] bgra = [0, 0, 255, 255, 0, 0, 0, 128, 0, 255, 0, 0];
        byte[] expected = [76, 127, 255];
        Gray(PixelBuffer.Create(rgba, 3, 1, 12, PixelFormat.Rgba32)).Should().Equal(expected);
        Gray(PixelBuffer.Create(bgra, 3, 1, 12, PixelFormat.Bgra32)).Should().Equal(expected);
        Gray(PixelBuffer.Create(new byte[] { 255, 0, 0, 0, 0, 0, 0, 255, 0 }, 3, 1, 9, PixelFormat.Rgb24)).Should().Equal(76, 0, 150);
        Gray(PixelBuffer.Create(new byte[] { 7, 9, 99, 8 }, 2, 2, 2, PixelFormat.Gray8)).Should().Equal(7, 9, 99, 8);
    }

    [Fact]
    public void FromPixelsHonoursStridePadding()
    {
        byte[] padded = [1, 2, 0xEE, 3, 4, 0xEE];
        Gray(PixelBuffer.Create(padded, 2, 2, 3, PixelFormat.Gray8)).Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public void FromPixelsAppliesTheLimits()
    {
        PixelBuffer pixels = PixelBuffer.Create(new byte[100], 10, 10, 10, PixelFormat.Gray8);
        FluentActions.Invoking(() => LuminanceImage.FromPixels(pixels, ReadLimits.Default with { MaxPixels = 99 }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxPixels");
        FluentActions.Invoking(() => LuminanceImage.FromPixels(pixels, ReadLimits.Default with { MaxWidth = 9 }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWidth");
        FluentActions.Invoking(() => LuminanceImage.FromPixels(pixels, ReadLimits.Default with { MaxWorkingBytes = 99 }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWorkingBytes");
    }

    [Fact]
    public void FromPixelsHonoursCancellation()
    {
        using CancellationTokenSource cancel = new();
        cancel.Cancel();
        PixelBuffer pixels = PixelBuffer.Create(new byte[4], 2, 2, 2, PixelFormat.Gray8);
        FluentActions.Invoking(() => LuminanceImage.FromPixels(pixels, null, cancel.Token)).Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void ReadLimitsDefaultsAndValidation()
    {
        ReadLimits d = ReadLimits.Default;
        (d.MaxPixels, d.MaxWidth, d.MaxHeight, d.MaxFinderCandidates, d.MaxSymbolAttempts, d.MaxResults, d.MaxGroupingEvaluations, d.MaxWorkingBytes, d.MaxAncillaryChunkBytes)
            .Should().Be((40_000_000L, 16_384, 16_384, 256, 64, 32, 131_072L, 268_435_456L, 16_777_216));
        ReadLimits t = ReadLimits.ForTrustedInput();
        (t.MaxPixels, t.MaxFinderCandidates, t.MaxSymbolAttempts, t.MaxResults, t.MaxGroupingEvaluations, t.MaxWorkingBytes)
            .Should().Be((long.MaxValue, 4096, 1024, 1024, 16_777_216L, long.MaxValue));
        FluentActions.Invoking(() => ReadLimits.Default with { MaxResults = 0 }).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("MaxResults");
        FluentActions.Invoking(() => ReadLimits.Default with { MaxPixels = 0 }).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("MaxPixels");
        (ReadLimits.Default with { MaxResults = 5 }).MaxResults.Should().Be(5);
        ReadLimits.Default.MaxResults.Should().Be(32, "with makes a copy");
    }

    private static byte[] Gray(PixelBuffer pixels) => LuminanceImage.FromPixels(pixels).Pixels.ToArray();

    [Theory]
    [InlineData(0, 2, 0, true)]
    [InlineData(15, 16, 255, true)]
    [InlineData(0, 1, 7, true)]
    [InlineData(2, 2, 0, false)]
    [InlineData(-1, 2, 0, false)]
    [InlineData(0, 17, 0, false)]
    [InlineData(0, 0, 0, false)]
    [InlineData(0, 2, 256, false)]
    [InlineData(0, 2, -1, false)]
    public void StructuredAppendInfoAcceptsOnlyHeaderValues(int index, int count, int parity, bool valid)
    {
        if (valid)
        {
            new QrStructuredAppendInfo(index, count, parity).Should().Be(new QrStructuredAppendInfo(index, count, parity));
        }
        else
        {
            FluentActions.Invoking(() => new QrStructuredAppendInfo(index, count, parity)).Should().Throw<ArgumentOutOfRangeException>();
        }
    }
}

