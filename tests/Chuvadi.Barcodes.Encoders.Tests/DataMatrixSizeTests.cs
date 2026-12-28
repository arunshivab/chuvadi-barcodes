using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>The size table's arithmetic (made-up rows), and what the API shape says the table must hold.</summary>
public sealed class DataMatrixSizeTests
{
    [Theory]
    [InlineData(20, 10, 1, 10, 20, 0)]
    [InlineData(20, 10, 2, 5, 10, 0)]
    [InlineData(23, 12, 3, 4, 7, 2)]
    [InlineData(22, 12, 3, 4, 7, 1)]
    public void DataIsSharedAsEvenlyAsPossible(int data, int check, int blocks, int checkPerBlock, int shortBlockData, int longBlocks)
    {
        DataMatrixSize facts = new(2, 2, 1, 1, data, check, blocks);
        facts.CheckPerBlock.Should().Be(checkPerBlock);
        facts.ShortBlockData.Should().Be(shortBlockData);
        facts.LongBlocks.Should().Be(longBlocks);
        ((facts.ShortBlockData * blocks) + facts.LongBlocks).Should().Be(data);
    }

    [Theory]
    [InlineData(20, 10, 0)]
    [InlineData(20, 10, 3)]
    [InlineData(2, 9, 3)]
    [InlineData(250, 6, 1)]
    public void ImpossibleRowsAreRejected(int data, int check, int blocks)
    {
        Action create = () => _ = new DataMatrixSize(2, 2, 1, 1, data, check, blocks);
        create.Should().Throw<ArgumentException>();
    }

    // API shape 2.3: "The 24 square sizes, 10x10 to 144x144".
    [Fact]
    public void TheShapesTwentyFourSquaresArePresent()
    {
        List<DataMatrixSize> squares = [.. DataMatrixSize.All.Where(s => s.Rows == s.Columns).OrderBy(s => s.Rows)];
        squares.Should().HaveCount(24);
        squares[0].Rows.Should().Be(10);
        squares[^1].Rows.Should().Be(144);
    }

    // API shape 2.3: "The 6 standard rectangles, 8x18 to 16x48".
    [Fact]
    public void TheShapesSixRectanglesArePresent()
    {
        DataMatrixSize.All.Where(s => s.Rows != s.Columns).Should().HaveCount(6)
            .And.Contain(s => s.Rows == 8 && s.Columns == 18)
            .And.Contain(s => s.Rows == 16 && s.Columns == 48);
    }

    [Fact]
    public void NoSizeIsListedTwice() =>
        DataMatrixSize.All.Select(s => (s.Rows, s.Columns)).Should().OnlyHaveUniqueItems();
}
