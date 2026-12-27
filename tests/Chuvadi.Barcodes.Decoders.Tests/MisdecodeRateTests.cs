using System;
using System.Threading;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.QrFamily;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// The long misdecode run behind the worst-case statement in the reader design note (owner T3
/// review, T3-10/T3-11): one million noise grids per QR v1 level, ten million per Micro QR version. Set
/// <c>CHUVADI_LONG=1</c> to run it (about six minutes); otherwise each case runs 20,000 grids.
/// </summary>
public sealed class MisdecodeRateTests
{
    private static int Rounds => Environment.GetEnvironmentVariable("CHUVADI_LONG") == "1" ? 1_000_000 : 20_000;

    /// <summary>
    /// Micro QR has the larger worst case (25,088 decodes per image), so its long run is ten times
    /// longer: 10,000,000 grids per version, 40,000,000 in all, enough to bound a false result at
    /// about 0.19 % per worst-case image (owner T4-fix review, F-4).
    /// </summary>
    private static int MicroRounds => Environment.GetEnvironmentVariable("CHUVADI_LONG") == "1" ? 10_000_000 : 20_000;

    [Theory]
    [InlineData(QrErrorCorrectionLevel.L)]
    [InlineData(QrErrorCorrectionLevel.M)]
    [InlineData(QrErrorCorrectionLevel.Q)]
    [InlineData(QrErrorCorrectionLevel.H)]
    public void QrVersion1NoiseNeverDecodes(QrErrorCorrectionLevel level)
    {
        QrSymbol template = QrEncoder.Encode("x", new QrEncodeOptions { Version = 1, ErrorCorrection = level, Mask = 3 });
        int n = template.Matrix.Width;
        int[] order = QrLayout.PlacementOrder(QrLayout.CreateGrid(1), 6);
        ModuleSamples samples = ModuleSamples.FromMatrix(template.Matrix);
        Random random = new(100 + (int)level);
        int accepted = 0;
        for (int round = 0; round < Rounds; round++)
        {
            foreach (int m in order)
            {
                samples[m / n, m % n] = random.Next(2) == 1;
            }

            accepted += QrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None) is null ? 0 : 1;
        }

        accepted.Should().Be(0);
    }

    /// <summary>Random format area as well as random data, so every symbol number and level is tried.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void MicroQrNoiseNeverDecodes(int version)
    {
        MicroQrSymbol template = MicroQrEncoder.Encode("1", new MicroQrEncodeOptions { Version = version, ErrorCorrection = version == 1 ? MicroQrErrorCorrectionLevel.DetectionOnly : MicroQrErrorCorrectionLevel.L });
        int n = template.Matrix.Width;
        ModuleGrid grid = MicroQrStructure.CreateGrid(version);
        ModuleSamples samples = ModuleSamples.FromMatrix(template.Matrix);
        Random random = new(200 + version);
        int accepted = 0;
        for (int round = 0; round < MicroRounds; round++)
        {
            for (int row = 0; row < n; row++)
            {
                for (int col = 0; col < n; col++)
                {
                    bool format = (row == 8 && col >= 1 && col <= 8) || (col == 8 && row >= 1 && row <= 8);
                    if (format || !grid.IsReserved(row, col))
                    {
                        samples[row, col] = random.Next(2) == 1;
                    }
                }
            }

            accepted += MicroQrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None) is null ? 0 : 1;
        }

        // M1 is detection only (two check codewords, no correction), so a random grid whose format
        // reads as M1 can pass: measured 1 in 10,000,000 (TRACE §15). The reader keeps M1's decodes
        // few for that reason (T5-7). Every other version: none.
        accepted.Should().BeLessThanOrEqualTo(version == 1 ? MicroRounds / 5_000_000 : 0);
    }

    /// <summary>
    /// The erasure path (T5, TRACE §15): random data with random modules marked unsure, so blocks
    /// carry many erasures. Version 4-L has p = 0, so before the erasure reserve its blocks could
    /// be "solved" with every check codeword spent on erasures.
    /// </summary>
    [Theory]
    [InlineData(1, QrErrorCorrectionLevel.L)]
    [InlineData(1, QrErrorCorrectionLevel.H)]
    [InlineData(4, QrErrorCorrectionLevel.L)]
    [InlineData(7, QrErrorCorrectionLevel.L)]
    public void QrNoiseWithErasuresNeverDecodes(int version, QrErrorCorrectionLevel level)
    {
        QrSymbol template = QrEncoder.Encode("x", new QrEncodeOptions { Version = version, ErrorCorrection = level, Mask = 3 });
        int n = template.Matrix.Width;
        int[] order = QrLayout.PlacementOrder(QrLayout.CreateGrid(version), 6);
        Random random = new((version * 10) + (int)level);
        int accepted = 0;
        for (int round = 0; round < Rounds / 4; round++)
        {
            ModuleSamples samples = ModuleSamples.FromMatrix(template.Matrix);
            double unsure = 0.1 + (0.5 * random.NextDouble());
            foreach (int m in order)
            {
                samples[m / n, m % n] = random.Next(2) == 1;
                if (random.NextDouble() < unsure)
                {
                    samples.MarkUnsure(m / n, m % n);
                }
            }

            accepted += QrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None) is null ? 0 : 1;
        }

        accepted.Should().Be(0);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void MicroQrNoiseWithErasuresNeverDecodes(int version)
    {
        MicroQrSymbol template = MicroQrEncoder.Encode("1", new MicroQrEncodeOptions { Version = version, ErrorCorrection = MicroQrErrorCorrectionLevel.L });
        int n = template.Matrix.Width;
        ModuleGrid grid = MicroQrStructure.CreateGrid(version);
        Random random = new(300 + version);
        int accepted = 0;
        for (int round = 0; round < Rounds / 4; round++)
        {
            ModuleSamples samples = ModuleSamples.FromMatrix(template.Matrix);
            double unsure = 0.1 + (0.5 * random.NextDouble());
            for (int row = 0; row < n; row++)
            {
                for (int col = 0; col < n; col++)
                {
                    if (!grid.IsReserved(row, col))
                    {
                        samples[row, col] = random.Next(2) == 1;
                        if (random.NextDouble() < unsure)
                        {
                            samples.MarkUnsure(row, col);
                        }
                    }
                }
            }

            accepted += MicroQrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None) is null ? 0 : 1;
        }

        accepted.Should().Be(0);
    }
}
