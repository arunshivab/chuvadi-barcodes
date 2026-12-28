using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Module-for-module comparison with Zint 2.13.0 (black box). No exceptions are allowed in this set.</summary>
/// <remarks>The author works blind (TEST-PLAN.md, section 2): a failure tells only sizes and how many modules differ, never where.</remarks>
public sealed class DataMatrixFixtureTests
{
    public static IEnumerable<object[]> Digits => ZintFixture.InFolder("dm-digits");

    [Fact]
    public void EverySizeButTheOpenOneHasFourFixtures() =>
        Digits.Should().HaveCount(4 * (DataMatrixSize.All.Count - 1));

    [Theory]
    [MemberData(nameof(Digits))]
    public void DigitsMatchZintExactly(string path)
    {
        ZintFixture fixture = ZintFixture.Load(path);
        int rows = int.Parse(fixture.Get("rows")!, CultureInfo.InvariantCulture);
        int columns = int.Parse(fixture.Get("columns")!, CultureInfo.InvariantCulture);
        DataMatrixSize size = DataMatrixSize.All.Single(s => s.Rows == rows && s.Columns == columns);
        DataMatrixCodewordWriter writer = new();
        writer.WriteAscii(ZintFixture.Hex(fixture.Get("data-hex")!));
        if (fixture.Get("expect") == "refused")
        {
            writer.Count.Should().Be(size.DataCodewords + 1);
            return;
        }

        writer.Pad(size.DataCodewords);
        BitMatrix ours = DataMatrixAssembler.Build(writer.ToArray(), size);
        Assert.True(ours.Height == fixture.Rows.Count && ours.Width == fixture.Rows[0].Length, "the sizes differ");
        int different = 0;
        for (int y = 0; y < ours.Height; y++)
        {
            for (int x = 0; x < ours.Width; x++)
            {
                different += ours[x, y] == (fixture.Rows[y][x] == '1') ? 0 : 1;
            }
        }

        Assert.True(different == 0, $"{different} modules differ");
    }
}
