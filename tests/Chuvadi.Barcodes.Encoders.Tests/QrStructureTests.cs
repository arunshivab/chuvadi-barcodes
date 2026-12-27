using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Chuvadi.Barcodes.Encoders.QrFamily;
using Chuvadi.Barcodes.ErrorCorrection;
using Chuvadi.Barcodes.QrFamily;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Structure facts checked against published test vectors and against each other.</summary>
public sealed class QrStructureTests
{
    private static readonly string[] ThonkyLines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Thonky", "format-version-remainder.txt"));

    private static readonly byte[] ThonkyBlockData = [67, 85, 70, 134, 87, 38, 85, 194, 119, 50, 6, 18, 6, 103, 38];

    private static readonly byte[] ThonkyBlockCheck = [213, 199, 11, 45, 115, 247, 241, 223, 229, 248, 154, 117, 154, 111, 86, 161, 111, 39];

    [Fact]
    public void ReedSolomonMatchesThonkyWorkedExample()
    {
        // Thonky tutorial, "Structure Final Message": version 5-Q, group 1 block 1.
        byte[] check = new byte[18];
        ReedSolomonEncoder.Compute(ThonkyBlockData, check);
        check.Should().Equal(ThonkyBlockCheck);
    }

    [Fact]
    public void FormatAndVersionInformationMatchThonkyTables()
    {
        int formats = 0;
        int versions = 0;
        foreach (string line in ThonkyLines)
        {
            string[] f = line.Split(' ');
            if (f[0] == "format")
            {
                QrErrorCorrectionLevel level = Enum.Parse<QrErrorCorrectionLevel>(f[1]);
                int mask = int.Parse(f[2], CultureInfo.InvariantCulture);
                QrFormatInfo.Format(level, mask).Should().Be(Convert.ToInt32(f[3], 2), line);
                formats++;
            }
            else if (f[0] == "version")
            {
                QrFormatInfo.Version(int.Parse(f[1], CultureInfo.InvariantCulture)).Should().Be(Convert.ToInt32(f[2], 2), line);
                versions++;
            }
        }

        formats.Should().Be(32);
        versions.Should().Be(34);
    }

    [Fact]
    public void FreeModulesHoldExactlyTheTabulatedCodewordsPlusRemainderBits()
    {
        Dictionary<int, int> remainder = [];
        foreach (string line in ThonkyLines)
        {
            string[] f = line.Split(' ');
            if (f[0] == "remainder")
            {
                remainder[int.Parse(f[1], CultureInfo.InvariantCulture)] = int.Parse(f[2], CultureInfo.InvariantCulture);
            }
        }

        for (int version = 1; version <= 40; version++)
        {
            int free = QrLayout.CreateGrid(version).CountFree();
            foreach (QrErrorCorrectionLevel level in Enum.GetValues<QrErrorCorrectionLevel>())
            {
                QrVersionFacts.GetBlocks(version, level).TotalCodewords.Should().Be(free / 8, $"version {version} {level}");
            }

            (free % 8).Should().Be(remainder[version], $"version {version}");
        }
    }

    [Theory]
    [InlineData(1, 36)]
    [InlineData(2, 80)]
    [InlineData(3, 132)]
    [InlineData(4, 192)]
    public void MicroQrFreeModulesMatchDataPlusCheckBits(int version, int bits)
    {
        MicroQrAssembler.CreateGrid(version).CountFree().Should().Be(bits);
        foreach (MicroQrErrorCorrectionLevel level in Enum.GetValues<MicroQrErrorCorrectionLevel>())
        {
            int data = MicroQrFacts.DataBits(version, level);
            if (data > 0)
            {
                (data + (8 * MicroQrFacts.CheckCodewords(version, level))).Should().Be(bits);
            }
        }
    }

    [Theory]
    [InlineData(441, 220, 0)] // exactly 50% (rounded down) → no penalty
    [InlineData(100, 45, 10)] // exactly 45% → one step
    [InlineData(100, 44, 10)]
    [InlineData(100, 40, 20)]
    [InlineData(100, 64, 20)]
    public void BalanceRuleCountsWholeFivePercentSteps(int modules, int dark, int expected) =>
        QrPenalty.BalanceScore(dark, modules).Should().Be(expected);
}
