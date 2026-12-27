using System;
using System.Text;
using System.Threading;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.QrFamily;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Micro QR grids from our encoder, decoded back: every version, level and mask, every mode, damage.</summary>
public sealed class MicroQrSymbolDecoderTests
{
    public static TheoryData<int, MicroQrErrorCorrectionLevel, int> Symbols()
    {
        TheoryData<int, MicroQrErrorCorrectionLevel, int> data = [];
        (int, MicroQrErrorCorrectionLevel)[] symbols =
        [
            (1, MicroQrErrorCorrectionLevel.DetectionOnly), (2, MicroQrErrorCorrectionLevel.L), (2, MicroQrErrorCorrectionLevel.M),
            (3, MicroQrErrorCorrectionLevel.L), (3, MicroQrErrorCorrectionLevel.M), (4, MicroQrErrorCorrectionLevel.L),
            (4, MicroQrErrorCorrectionLevel.M), (4, MicroQrErrorCorrectionLevel.Q),
        ];
        foreach ((int v, MicroQrErrorCorrectionLevel level) in symbols)
        {
            for (int mask = 0; mask < 4; mask++)
            {
                data.Add(v, level, mask);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Symbols))]
    public void ReadsEveryVersionLevelAndMask(int version, MicroQrErrorCorrectionLevel level, int mask)
    {
        string text = version <= 2 ? "123" + version : "AB" + version + mask;
        MicroQrSymbol symbol = MicroQrEncoder.Encode(text, new MicroQrEncodeOptions { Version = version, ErrorCorrection = level, Mask = mask });
        SymbolContent content = MicroQrSymbolDecoder.Decode(ModuleSamples.FromMatrix(symbol.Matrix), DefaultTextEncoding.Utf8IfValid, CancellationToken.None)!;
        content.Text.Should().Be(text);
        content.Version.Should().Be(version);
        content.MicroQrLevel.Should().Be(level);
        content.Mask.Should().Be(mask);
        content.NonStandardPadding.Should().BeFalse();
    }

    [Theory]
    [InlineData("12345678901234567890123456789012345", 4)]
    [InlineData("MICRO QR $%*+-./:", 4)]
    [InlineData("bytes!", 3)]
    [InlineData("点茗", 3)]
    [InlineData("12345", 2)]
    public void ReadsEachMode(string text, int version)
    {
        MicroQrSymbol symbol = MicroQrEncoder.Encode(text, new MicroQrEncodeOptions { Version = version, CharacterSet = QrCharacterSet.ShiftJis });
        SymbolContent content = MicroQrSymbolDecoder.Decode(ModuleSamples.FromMatrix(symbol.Matrix), DefaultTextEncoding.Latin1, CancellationToken.None)!;
        content.Text.Should().Be(text);
    }

    [Fact]
    public void CorrectsWithinTheAcceptanceRuleAndNeverMisreads()
    {
        // M4-Q: 14 check codewords, p = 3 → up to 5 errors.
        MicroQrSymbol symbol = MicroQrEncoder.Encode("DAMAGE 12", new MicroQrEncodeOptions { Version = 4, ErrorCorrection = MicroQrErrorCorrectionLevel.Q, Mask = 1 });
        int[] order = MicroQrStructure.DataModuleOrder(4);
        Random random = new(4);
        int read = 0;
        for (int round = 0; round < 400; round++)
        {
            ModuleSamples samples = ModuleSamples.FromMatrix(symbol.Matrix);
            int flips = random.Next(1, 40);
            for (int f = 0; f < flips; f++)
            {
                int m = order[random.Next(order.Length)];
                samples[m / 17, m % 17] = !samples[m / 17, m % 17];
            }

            SymbolContent? content = MicroQrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None);
            (content?.Text ?? "DAMAGE 12").Should().Be("DAMAGE 12");
            read += content is null ? 0 : 1;
        }

        read.Should().BeGreaterThan(40);
    }

    [Fact]
    public void M1AcceptsNoErrors()
    {
        MicroQrSymbol symbol = MicroQrEncoder.Encode("12345", new MicroQrEncodeOptions { Version = 1, ErrorCorrection = MicroQrErrorCorrectionLevel.DetectionOnly, Mask = 0 });
        ModuleSamples samples = ModuleSamples.FromMatrix(symbol.Matrix);
        int m = MicroQrStructure.DataModuleOrder(1)[3];
        samples[m / 11, m % 11] = !samples[m / 11, m % 11];
        MicroQrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None).Should().BeNull();
    }

    [Fact]
    public void NoiseNeverDecodes()
    {
        Random random = new(5);
        int accepted = 0;
        foreach (int version in new[] { 2, 3, 4 })
        {
            MicroQrSymbol template = MicroQrEncoder.Encode("1", new MicroQrEncodeOptions { Version = version, ErrorCorrection = MicroQrErrorCorrectionLevel.L });
            int n = template.Matrix.Width;
            int[] order = MicroQrStructure.DataModuleOrder(version);
            ModuleSamples samples = ModuleSamples.FromMatrix(template.Matrix);
            for (int round = 0; round < 20_000; round++)
            {
                foreach (int m in order)
                {
                    samples[m / n, m % n] = random.Next(2) == 1;
                }

                accepted += MicroQrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None) is null ? 0 : 1;
            }
        }

        accepted.Should().Be(0);
    }

    [Fact]
    public void EncodesLatin1Bytes()
    {
        MicroQrSymbol symbol = MicroQrEncoder.Encode("Grüße", new MicroQrEncodeOptions { Version = 4 });
        SymbolContent content = MicroQrSymbolDecoder.Decode(ModuleSamples.FromMatrix(symbol.Matrix), DefaultTextEncoding.Utf8IfValid, CancellationToken.None)!;
        content.Bytes.Should().Equal(Encoding.Latin1.GetBytes("Grüße"));
        content.Text.Should().Be("Grüße");
    }
}
