using System;
using System.Linq;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Check codewords, placement and patterns against the worked examples of the approved sources (IDs: CLEANROOM.md section 4).</summary>
public sealed class DataMatrixSymbolTests
{
    // DM-6 A.7, step 3: "codeword.bit" for the 8 x 8 data area of a 10 x 10 symbol.
    private static readonly string[] Gs1Placement =
    [
        "2.1 2.2 3.6 3.7 3.8 4.3 4.4 4.5",
        "2.3 2.4 2.5 5.1 5.2 4.6 4.7 4.8",
        "2.6 2.7 2.8 5.3 5.4 5.5 1.1 1.2",
        "1.5 6.1 6.2 5.6 5.7 5.8 1.3 1.4",
        "1.8 6.3 6.4 6.5 8.1 8.2 1.6 1.7",
        "7.2 6.6 6.7 6.8 8.3 8.4 8.5 7.1",
        "7.4 7.5 3.1 3.2 8.6 8.7 8.8 7.3",
        "7.7 7.8 3.3 3.4 3.5 4.1 4.2 7.6",
    ];

    // DM-6 A.7, last figure: the finished symbol for "123456".
    private static readonly string[] Gs1Symbol =
    [
        "1010101010",
        "1100101101",
        "1100000100",
        "1100011101",
        "1100001000",
        "1000001111",
        "1110110000",
        "1111011001",
        "1001110100",
        "1111111111",
    ];

    public static TheoryData<int, int> Sizes()
    {
        TheoryData<int, int> data = [];
        foreach (DataMatrixSize size in DataMatrixSize.All)
        {
            data.Add(size.Rows, size.Columns);
        }

        return data;
    }

    [Theory]
    [InlineData("88 106 108 106 113 102 101 106 98 129 251 147", 16, "104 216 88 39 233 202 71 217 26 92 25 232")] // DM-1, "Byte encoding"
    [InlineData("142 164 186", 10, "114 25 5 88 102")] // DM-6 A.7, step 2
    public void CheckCodewordsMatchTheWorkedExamples(string data, int side, string check)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(check);
        byte[] all = DataMatrixErrorCorrection.Append(Numbers(data), Size(side, side));
        all.Should().Equal([.. Numbers(data), .. Numbers(check)]);
    }

    [Fact]
    public void PlacementMatchesTheTenByTenFigure()
    {
        int[] map = DataMatrixPlacement.Create(8, 8);
        int[] expected = [.. string.Join(' ', Gs1Placement).Split(' ').Select(cell => ((cell[0] - '1') * 8) + (cell[2] - '1'))];
        map.Should().Equal(expected);
    }

    // DM-1, 16 x 16 figure: the eighth codeword (the third "i") is corner pattern 2.
    [Fact]
    public void TheEighthCodewordOfTheSixteenSymbolIsCornerPatternTwo()
    {
        int[] map = DataMatrixPlacement.Create(14, 14);
        int[] cells = [.. Enumerable.Range(0, 8).Select(bit => Array.IndexOf(map, (7 * 8) + bit))];
        cells.Should().Equal(11 * 14, 12 * 14, 13 * 14, 10, 11, 12, 13, 27);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void EveryModuleIsUsedOnce(int rows, int columns)
    {
        DataMatrixSize size = Size(rows, columns);
        int[] map = DataMatrixPlacement.Create(size.DataRows, size.DataColumns);
        int codewords = size.DataCodewords + size.ErrorCorrectionCodewords;
        map.Where(m => m >= 0).Order().Should().Equal(Enumerable.Range(0, codewords * 8));
        int spare = map.Length - (codewords * 8);
        spare.Should().BeOneOf(0, 4);
        if (spare == 4)
        {
            // DM-1's 16 x 16 figure ("unused", X): dark, light / light, dark in the lower-right corner.
            int last = map.Length - 1;
            int above = last - size.DataColumns;
            new[] { map[above - 1], map[above], map[last - 1], map[last] }.Should().Equal(
                DataMatrixPlacement.AlwaysDark, DataMatrixPlacement.AlwaysLight, DataMatrixPlacement.AlwaysLight, DataMatrixPlacement.AlwaysDark);
        }
    }

    [Fact]
    public void TheWholeTenByTenSymbolMatchesTheFigure()
    {
        BitMatrix matrix = DataMatrixAssembler.Build(Numbers("142 164 186"), Size(10, 10));
        matrix.ToString().Should().Be(string.Join('\n', Gs1Symbol));
    }

    // DM-1: solid left and bottom sides, alternating top and right, upper-right corner light; one frame per region.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void EveryRegionHasItsFrame(int rows, int columns)
    {
        DataMatrixSize size = Size(rows, columns);
        BitMatrix matrix = DataMatrixAssembler.Build(new byte[size.DataCodewords], size);
        matrix.Width.Should().Be(columns);
        matrix.Height.Should().Be(rows);
        int height = rows / size.RegionsDown;
        int width = columns / size.RegionsAcross;
        int wrong = 0;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                (int ry, int rx) = (y % height, x % width);
                bool? expected = rx == 0 || ry == height - 1 ? true
                    : ry == 0 ? rx % 2 == 0
                    : rx == width - 1 ? ry % 2 == 1
                    : null;
                wrong += expected is bool dark && matrix[x, y] != dark ? 1 : 0;
            }
        }

        wrong.Should().Be(0);
    }

    // DM-6 Table 1-1: "max. correctable codewords, error/erasure" for some multi-block sizes.
    [Theory]
    [InlineData(48, 34, 65)]
    [InlineData(52, 42, 78)]
    [InlineData(64, 56, 106)]
    [InlineData(72, 72, 132)]
    [InlineData(80, 96, 180)]
    [InlineData(88, 112, 212)]
    [InlineData(96, 136, 260)]
    [InlineData(104, 168, 318)]
    [InlineData(120, 204, 390)]
    [InlineData(132, 248, 472)]
    [InlineData(144, 310, 590)]
    public void BlockCountsAgreeWithTheCorrectionColumns(int side, int errors, int erasures)
    {
        DataMatrixSize size = Size(side, side);
        (size.CheckPerBlock / 2 * size.Blocks).Should().Be(errors);
        ((size.CheckPerBlock - 3) * size.Blocks).Should().Be(erasures);
    }

    [Fact]
    public void WrongDataLengthIsRejected()
    {
        Action build = () => DataMatrixAssembler.Build(new byte[4], Size(10, 10));
        build.Should().Throw<ArgumentException>();
    }

    private static DataMatrixSize Size(int rows, int columns) => DataMatrixSize.All.Single(s => s.Rows == rows && s.Columns == columns);

    private static byte[] Numbers(string text) => [.. text.Split(' ').Select(byte.Parse)];
}
