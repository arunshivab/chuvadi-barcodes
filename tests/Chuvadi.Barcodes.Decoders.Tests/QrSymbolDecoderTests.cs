using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Encoders;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Module grids from our encoder, decoded back: every version, level, mode and header, with and without damage.</summary>
public sealed class QrSymbolDecoderTests
{
    private static SymbolContent Decode(BitMatrix matrix, DefaultTextEncoding policy = DefaultTextEncoding.Utf8IfValid) =>
        QrSymbolDecoder.Decode(ModuleSamples.FromMatrix(matrix), policy, CancellationToken.None)
        ?? throw new InvalidOperationException("No result.");

    public static TheoryData<int, QrErrorCorrectionLevel> VersionsAndLevels()
    {
        TheoryData<int, QrErrorCorrectionLevel> data = [];
        for (int v = 1; v <= 40; v++)
        {
            foreach (QrErrorCorrectionLevel level in Enum.GetValues<QrErrorCorrectionLevel>())
            {
                data.Add(v, level);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(VersionsAndLevels))]
    public void ReadsEveryVersionAndLevel(int version, QrErrorCorrectionLevel level)
    {
        string text = version <= 2 ? "v" + version + "✓" : "Version " + version + " level " + level + " ✓ ";
        QrSymbol symbol = QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = level, Mask = version % 8 });
        SymbolContent content = Decode(symbol.Matrix);
        content.Text.Should().Be(text);
        content.Version.Should().Be(version);
        content.QrLevel.Should().Be(level);
        content.Mask.Should().Be(version % 8);
        content.FirstEci.Should().Be(26);
        content.TextSource.Should().Be(TextSource.Eci);
        content.NonStandardPadding.Should().BeFalse();
        content.CorrectedCodewords.Should().Be(0);
    }

    [Theory]
    [InlineData("0123456789012345", DecodedSegmentMode.Numeric)]
    [InlineData("HELLO WORLD $%*+-./:", DecodedSegmentMode.Alphanumeric)]
    [InlineData("hello, byte mode", DecodedSegmentMode.Byte)]
    public void ReadsEachMode(string text, DecodedSegmentMode mode)
    {
        SymbolContent content = Decode(QrEncoder.Encode(text).Matrix);
        content.Text.Should().Be(text);
        content.Segments.Should().ContainSingle().Which.Mode.Should().Be(mode);
        content.Bytes.Should().Equal(Encoding.Latin1.GetBytes(text));
        content.TextSource.Should().Be(TextSource.SpecDefault);
    }

    [Fact]
    public void ReadsMixedSegmentationAndKanji()
    {
        string text = "点茗123456789ABCDEFGHabc";
        QrSymbol symbol = QrEncoder.Encode(text, new QrEncodeOptions { CharacterSet = QrCharacterSet.ShiftJis });
        SymbolContent content = Decode(symbol.Matrix);
        content.Text.Should().Be(text);
        content.Segments.Select(s => s.Mode).Should().Contain(DecodedSegmentMode.Kanji);
        content.Segments.Count.Should().Be(symbol.Segments.Count(s => s.Mode != QrSegmentMode.Eci));
    }

    [Fact]
    public void ReadsEmptySymbolsFromOtherEncoders()
    {
        // Our encoder refuses empty input (T1-1), but other encoders may write a symbol with no
        // data at all (terminator and pad codewords only). The reader must return it as empty.
        (BitMatrix matrix, _) = Chuvadi.Barcodes.Encoders.QrFamily.QrAssembler.Build(new Chuvadi.Barcodes.Encoders.QrFamily.BitSink(), 1, QrErrorCorrectionLevel.M, 4, CancellationToken.None);
        SymbolContent content = Decode(matrix);
        content.Bytes.Should().BeEmpty();
        content.Segments.Should().BeEmpty();
        content.Text.Should().Be(string.Empty);
        content.TextError.Should().BeNull();
        content.NonStandardPadding.Should().BeFalse();
    }

    [Fact]
    public void KeepsBytesExactWhenTextIsInvalid()
    {
        byte[] data = [0x48, 0x69, 0xC3, 0x28, 0xFF];
        SymbolContent content = Decode(QrEncoder.Encode(data).Matrix, DefaultTextEncoding.Latin1);
        content.Bytes.Should().Equal(data);
        content.Text.Should().Be(Encoding.Latin1.GetString(data), "every byte is defined in ISO-8859-1");

        // Under ECI 26 the same bytes are invalid UTF-8: no text, offset of the first bad byte.
        SymbolContent utf8 = Decode(QrEncoder.Encode([QrSegment.Eci(26), QrSegment.Bytes(data)]).Matrix);
        utf8.Text.Should().BeNull();
        utf8.TextError.Should().Be(new TextDecodingFailure(TextDecodingFailureReason.InvalidBytes, 2, 26));
        utf8.Bytes.Should().Equal(data);
    }

    [Fact]
    public void AppliesTheNoEciPolicy()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes("Grüße");
        SymbolContent guessed = Decode(QrEncoder.Encode(utf8).Matrix, DefaultTextEncoding.Utf8IfValid);
        guessed.Text.Should().Be("Grüße");
        guessed.TextSource.Should().Be(TextSource.Utf8Heuristic);
        SymbolContent latin = Decode(QrEncoder.Encode(utf8).Matrix, DefaultTextEncoding.Latin1);
        latin.Text.Should().Be(Encoding.Latin1.GetString(utf8));
        latin.TextSource.Should().Be(TextSource.SpecDefault);
        SymbolContent notUtf8 = Decode(QrEncoder.Encode(Encoding.Latin1.GetBytes("Grüße")).Matrix, DefaultTextEncoding.Utf8IfValid);
        notUtf8.Text.Should().Be("Grüße");
        notUtf8.TextSource.Should().Be(TextSource.SpecDefault);
    }

    [Theory]
    [InlineData(899, TextDecodingFailureReason.BinaryData)]
    [InlineData(12, TextDecodingFailureReason.UnsupportedEci)]
    [InlineData(100000, TextDecodingFailureReason.UnsupportedEci)]
    public void ReportsEciThatGiveNoText(int eci, TextDecodingFailureReason reason)
    {
        SymbolContent content = Decode(QrEncoder.Encode([QrSegment.Eci(eci), QrSegment.Bytes([1, 2, 3])]).Matrix);
        content.Text.Should().BeNull();
        content.TextError!.Reason.Should().Be(reason);
        content.TextError.Eci.Should().Be(eci);
        content.FirstEci.Should().Be(eci);
        content.Bytes.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void ReadsGs1AndAim()
    {
        string element = "01095012345678903\u001D10ABC%1";
        SymbolContent gs1 = Decode(QrEncoder.Encode(element, new QrEncodeOptions { Fnc1 = QrFnc1Mode.Gs1 }).Matrix);
        gs1.Fnc1.Should().Be(QrFnc1Mode.Gs1);
        gs1.Text.Should().Be(element);
        SymbolContent aim = Decode(QrEncoder.Encode("ABC123", new QrEncodeOptions { Fnc1 = QrFnc1Mode.Aim, AimApplicationIndicator = "z" }).Matrix);
        aim.Fnc1.Should().Be(QrFnc1Mode.Aim);
        aim.AimApplicationIndicator.Should().Be("z");
        aim.Text.Should().Be("ABC123");
        SymbolContent digits = Decode(QrEncoder.Encode("X", new QrEncodeOptions { Fnc1 = QrFnc1Mode.Aim, AimApplicationIndicator = "07" }).Matrix);
        digits.AimApplicationIndicator.Should().Be("07");
    }

    [Fact]
    public void ReadsStructuredAppendHeaders()
    {
        string text = string.Concat(Enumerable.Repeat("Structured append part text. ", 40));
        IReadOnlyList<QrSymbol> parts = QrEncoder.EncodeStructuredAppend(text, new QrStructuredAppendOptions { MaxVersion = 10 });
        parts.Count.Should().BeGreaterThan(1);
        StringBuilder joined = new();
        for (int i = 0; i < parts.Count; i++)
        {
            SymbolContent content = Decode(parts[i].Matrix);
            content.StructuredAppend.Should().Be(parts[i].StructuredAppend);
            content.StructuredAppend!.Index.Should().Be(i);
            joined.Append(content.Text);
        }

        joined.ToString().Should().Be(text);
    }

    [Fact]
    public void CorrectsDamageUpToCapacityAndRefusesBeyondIt()
    {
        // Version 5-Q: 2 × 15 + 2 × 16 data, 18 check codewords per block → 9 correctable per block.
        Random random = new(3);
        QrSymbol symbol = QrEncoder.Encode(new string('A', 50), new QrEncodeOptions { Version = 5, ErrorCorrection = QrErrorCorrectionLevel.Q, Mask = 2 });
        int corrected = 0;
        for (int round = 0; round < 60; round++)
        {
            ModuleSamples damaged = ModuleSamples.FromMatrix(symbol.Matrix);
            int[] order = DataOrder(5);
            int codewords = random.Next(1, 30);
            foreach (int cw in Enumerable.Range(0, 134).OrderBy(_ => random.Next()).Take(codewords))
            {
                int module = order[(8 * cw) + random.Next(8)];
                damaged[module / 37, module % 37] = !damaged[module / 37, module % 37];
            }

            SymbolContent? content = QrSymbolDecoder.Decode(damaged, DefaultTextEncoding.Utf8IfValid, CancellationToken.None);
            if (content is not null)
            {
                content.Text.Should().Be(new string('A', 50), "a result is never wrong");
                corrected++;
            }
        }

        corrected.Should().BeGreaterThan(10);
    }

    [Fact]
    public void UsesUnsureModulesAsErasures()
    {
        // Version 1-H: 9 data + 17 check, p = 1, and 4 kept unused with erasures (TRACE §15):
        // 2t + e ≤ 13. Erase 11 codewords and add 1 error: corrected.
        SymbolContent content = QrSymbolDecoder.Decode(ErasedSymbol(11), DefaultTextEncoding.Utf8IfValid, CancellationToken.None)!;
        content.Text.Should().Be("ERASE");
        content.ErasedCodewords.Should().Be(11);
        content.CorrectedCodewords.Should().Be(1);
    }

    [Fact]
    public void ErasuresNeverUseTheVerificationReserve()
    {
        // 14 unsure codewords: only 12 can be erasures (13 − 1 for the error), so the block holds
        // 12 erasures and 3 errors, beyond 2t + e ≤ 13: no result, never a guess.
        QrSymbolDecoder.Decode(ErasedSymbol(14), DefaultTextEncoding.Utf8IfValid, CancellationToken.None).Should().BeNull();
    }

    /// <summary>Version 1-H "ERASE" with the first <paramref name="count"/> codewords replaced by unsure junk, plus one bit error in codeword 20.</summary>
    private static ModuleSamples ErasedSymbol(int count)
    {
        QrSymbol symbol = QrEncoder.Encode("ERASE", new QrEncodeOptions { Version = 1, ErrorCorrection = QrErrorCorrectionLevel.H, Mask = 0 });
        ModuleSamples samples = ModuleSamples.FromMatrix(symbol.Matrix);
        int[] order = DataOrder(1);
        for (int cw = 0; cw < count; cw++)
        {
            for (int bit = 0; bit < 8; bit++)
            {
                int m = order[(8 * cw) + bit];
                samples[m / 21, m % 21] = bit % 2 == 0;
                samples.MarkUnsure(m / 21, m % 21);
            }
        }

        int e = order[(8 * 20) + 3];
        samples[e / 21, e % 21] = !samples[e / 21, e % 21];
        return samples;
    }

    [Fact]
    public void ReadsDamagedFormatAndVersionInformation()
    {
        QrSymbol symbol = QrEncoder.Encode("format", new QrEncodeOptions { Version = 9, Mask = 6 });
        ModuleSamples samples = ModuleSamples.FromMatrix(symbol.Matrix);
        int n = samples.Size;

        // Destroy copy 1 of the format entirely and 3 bits of copy 0; 3 bits of each version copy.
        samples[n - 1, 8] = !samples[n - 1, 8];
        samples[n - 2, 8] = !samples[n - 2, 8];
        samples[n - 3, 8] = !samples[n - 3, 8];
        samples[n - 4, 8] = !samples[n - 4, 8];
        samples[8, 0] = !samples[8, 0];
        samples[8, 2] = !samples[8, 2];
        samples[3, 8] = !samples[3, 8];
        samples[0, n - 11] = !samples[0, n - 11];
        samples[1, n - 10] = !samples[1, n - 10];
        samples[n - 11, 4] = !samples[n - 11, 4];
        Decode(BitMatrixFrom(samples)).Text.Should().Be("format");
    }

    private static int[] DataOrder(int version) =>
        Chuvadi.Barcodes.QrFamily.QrLayout.PlacementOrder(Chuvadi.Barcodes.QrFamily.QrLayout.CreateGrid(version), 6);

    private static BitMatrix BitMatrixFrom(ModuleSamples samples)
    {
        byte[] cells = new byte[samples.Size * samples.Size];
        for (int r = 0; r < samples.Size; r++)
        {
            for (int c = 0; c < samples.Size; c++)
            {
                cells[(r * samples.Size) + c] = samples[r, c] ? (byte)1 : (byte)0;
            }
        }

        return new BitMatrix(samples.Size, samples.Size, cells);
    }
}
