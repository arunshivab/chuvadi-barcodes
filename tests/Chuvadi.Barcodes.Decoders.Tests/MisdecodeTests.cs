using System;
using System.Threading;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.QrFamily;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// Rule 5 B-47a/B-47b: random codewords in a valid grid with valid format information must
/// never give a result, and symbols damaged beyond capacity − p must never give wrong text.
/// CI runs 20,000 noise symbols per version and level for v1–v3; the long run is Arun's.
/// </summary>
public sealed class MisdecodeTests
{
    public static TheoryData<int, QrErrorCorrectionLevel> SmallSymbols()
    {
        TheoryData<int, QrErrorCorrectionLevel> data = [];
        for (int v = 1; v <= 3; v++)
        {
            foreach (QrErrorCorrectionLevel level in Enum.GetValues<QrErrorCorrectionLevel>())
            {
                data.Add(v, level);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(SmallSymbols))]
    public void NoiseNeverDecodes(int version, QrErrorCorrectionLevel level)
    {
        QrSymbol template = QrEncoder.Encode("x", new QrEncodeOptions { Version = version, ErrorCorrection = level, Mask = 3 });
        int n = template.Matrix.Width;
        int[] order = QrLayout.PlacementOrder(QrLayout.CreateGrid(version), 6);
        Random random = new((version * 10) + (int)level);
        ModuleSamples samples = ModuleSamples.FromMatrix(template.Matrix);
        int accepted = 0;
        for (int round = 0; round < 20_000; round++)
        {
            foreach (int m in order)
            {
                samples[m / n, m % n] = random.Next(2) == 1;
            }

            accepted += QrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None) is null ? 0 : 1;
        }

        accepted.Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(SmallSymbols))]
    public void DamageBeyondTheAcceptanceRuleGivesNoResult(int version, QrErrorCorrectionLevel level)
    {
        QrSymbol symbol = QrEncoder.Encode("MISDECODE", new QrEncodeOptions { Version = version, ErrorCorrection = level, Mask = 1 });
        int n = symbol.Matrix.Width;
        int[] order = QrLayout.PlacementOrder(QrLayout.CreateGrid(version), 6);
        BlockLayout blocks = QrVersionFacts.GetBlocks(version, level);
        int limit = (blocks.CheckPerBlock - QrSymbolDecoder.Reserved(version, level)) / 2;
        Random random = new(version + (7 * (int)level));
        for (int round = 0; round < 500; round++)
        {
            ModuleSamples samples = ModuleSamples.FromMatrix(symbol.Matrix);

            // Corrupt limit + 1 .. limit + 4 whole codewords of block 0's interleaved positions.
            int damaged = limit + 1 + random.Next(4);
            int stride = blocks.BlockCount;
            for (int k = 0; k < damaged && k * stride < blocks.TotalCodewords; k++)
            {
                int codeword = k * stride;
                for (int bit = 0; bit < 8; bit++)
                {
                    int m = order[(8 * codeword) + bit];
                    if (random.Next(2) == 1)
                    {
                        samples[m / n, m % n] = !samples[m / n, m % n];
                    }
                }

                int forced = order[(8 * codeword) + random.Next(8)];
                samples[forced / n, forced % n] = !samples[forced / n, forced % n];
            }

            SymbolContent? content = QrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None);
            (content?.Text ?? "MISDECODE").Should().Be("MISDECODE", "a result is never wrong");
        }
    }
}
