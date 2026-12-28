using System.Linq;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>API shape revision 2, section 3.1: smallest area, then the square, then fewer rows.</summary>
public sealed class DataMatrixSizeSelectionTests
{
    // Areas by hand: 8x18 = 144 = 12x12; 8x32 = 256 = 16x16; 12x26 = 312; 18x18 = 324; 20x20 = 400; 12x36 = 432.
    [Theory]
    [InlineData(0, 10, 10)]
    [InlineData(3, 10, 10)]
    [InlineData(4, 12, 12)]
    [InlineData(5, 12, 12)]
    [InlineData(6, 14, 14)]
    [InlineData(9, 16, 16)]
    [InlineData(10, 16, 16)]
    [InlineData(13, 12, 26)]
    [InlineData(16, 12, 26)]
    [InlineData(17, 18, 18)]
    [InlineData(19, 20, 20)]
    [InlineData(22, 20, 20)]
    [InlineData(31, 24, 24)]
    [InlineData(1558, 144, 144)]
    public void TheSmallestAreaThatFitsWinsAndATieGoesToTheSquare(int codewords, int rows, int columns)
    {
        DataMatrixSize size = DataMatrixSizeSelection.SmallestFirst(DataMatrixSize.All).First(s => s.DataCodewords >= codewords);
        (size.Rows, size.Columns).Should().Be((rows, columns));
    }

    [Fact]
    public void TheOrderOfTheCandidatesDoesNotMatter()
    {
        DataMatrixSizeSelection.SmallestFirst(DataMatrixSize.All.Reverse()).Should().Equal(DataMatrixSizeSelection.SmallestFirst(DataMatrixSize.All));
        DataMatrixSizeSelection.SmallestFirst(DataMatrixSize.All).Should().BeEquivalentTo(DataMatrixSize.All);
    }

    // Made-up rows of equal area, no square among them.
    [Fact]
    public void WithoutASquareATieGoesToFewerRows()
    {
        DataMatrixSize flat = new(10, 40, 1, 1, 5, 5, 1);
        DataMatrixSize tall = new(16, 25, 1, 1, 9, 5, 1);
        DataMatrixSizeSelection.SmallestFirst([tall, flat]).Should().Equal(flat, tall);
    }
}
