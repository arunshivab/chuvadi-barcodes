using System;
using Chuvadi.Barcodes.ErrorCorrection;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Tests;

public sealed class CoreTypeTests
{
    private static readonly byte[] Cells = [1, 0, 0, 1, 1, 0];

    [Fact]
    public void BitMatrixIsImmutableValueLike()
    {
        BitMatrix a = new(3, 2, Cells);
        BitMatrix b = new(3, 2, Cells);
        a.Should().Be(b);
        a.GetHashCode().Should().Be(b.GetHashCode());
        a[0, 0].Should().BeTrue();
        a[2, 1].Should().BeFalse();
        a.ToString().Should().Be("100\n110");
        new BitMatrix(2, 3, Cells).Should().NotBe(a);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(3, 0)]
    [InlineData(0, 2)]
    public void BitMatrixIndexerChecksBounds(int x, int y)
    {
        BitMatrix matrix = new(3, 2, Cells);
        Func<bool> read = () => matrix[x, y];
        read.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void LuminanceImageValidatesSizesWithoutOverflow()
    {
        byte[] pixels = new byte[10];
        LuminanceImage.FromGray8(pixels, 5, 2, 5).Width.Should().Be(5);
        ((Action)(() => LuminanceImage.FromGray8(pixels, 5, 3, 5))).Should().Throw<ArgumentException>();
        ((Action)(() => LuminanceImage.FromGray8(pixels, 6, 1, 5))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => LuminanceImage.FromGray8(pixels, int.MaxValue, int.MaxValue, int.MaxValue))).Should().Throw<ArgumentException>();
        ((Action)(() => LuminanceImage.FromGray8(pixels, 0, 1, 1))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void GaloisFieldMultiplicationAndDivisionAreInverse()
    {
        for (int a = 1; a < 256; a++)
        {
            for (int b = 1; b < 256; b += 7)
            {
                byte product = GaloisField256.Multiply((byte)a, (byte)b);
                GaloisField256.Divide(product, (byte)b).Should().Be((byte)a);
            }
        }

        GaloisField256.Exp(8).Should().Be(0x1D, "2^8 reduced by 0x11D");
    }

    [Fact]
    public void LimitExceptionCarriesTheLimit()
    {
        BarcodeLimitExceededException error = new("MaxPixels", 10, 20);
        error.LimitName.Should().Be("MaxPixels");
        error.Limit.Should().Be(10);
        error.Actual.Should().Be(20);
    }
}
