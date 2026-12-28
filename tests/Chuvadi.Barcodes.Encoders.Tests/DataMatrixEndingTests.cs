using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;
using Options = Chuvadi.Barcodes.Encoders.DataMatrixEncodeOptions;
using Segment = Chuvadi.Barcodes.Encoders.DataMatrixSegment;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>The shorter endings at the end of a symbol: DM-2 7.2.5.3, DM-3 5.2.7.2, and CLEANROOM.md G-15, G-17, G-18.</summary>
public sealed class DataMatrixEndingTests
{
    private static readonly byte[] Alphabet = [(byte)'A', (byte)'a', (byte)'7', (byte)'*', 13, (byte)'%', 0xE9];

    // By hand from "AIM" = 91 11 (DM-1) and A B 0 = 89 217. The sizes hold 5 and 8 codewords.
    [Theory]
    [InlineData(DataMatrixSegmentMode.C40, "AIMAIM", "", new byte[] { 230, 91, 11, 91, 11 })] // a)
    [InlineData(DataMatrixSegmentMode.C40, "AIMAB", "", new byte[] { 230, 91, 11, 89, 217 })] // b)
    [InlineData(DataMatrixSegmentMode.C40, "AIMAIMAIM", "A", new byte[] { 230, 91, 11, 91, 11, 91, 11, 66 })] // d)
    [InlineData(DataMatrixSegmentMode.Text, "aimaim", "", new byte[] { 239, 91, 11, 91, 11 })]
    [InlineData(DataMatrixSegmentMode.X12, "AIMAIM", "", new byte[] { 238, 91, 11, 91, 11 })]
    [InlineData(DataMatrixSegmentMode.X12, "AIMAIMAIM", "77", new byte[] { 238, 91, 11, 91, 11, 91, 11, 207 })]
    [InlineData(DataMatrixSegmentMode.Edifact, "ABCDABCD", "7", new byte[] { 240, 4, 32, 196, 4, 32, 196, 56 })]
    public void AnExactFitLeavesTheRunOpen(DataMatrixSegmentMode mode, string text, string ascii, byte[] expected)
    {
        ArgumentNullException.ThrowIfNull(ascii);
        List<Segment> segments = [Make(mode, text)];
        if (ascii.Length > 0)
        {
            segments.Add(Segment.AsciiMode(ascii));
        }

        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(segments);
        Data(symbol).Should().Equal(expected);
        symbol.Segments.Should().Equal(segments);
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be(text + ascii);
    }

    // One codeword more or less of room, and the same data needs its unlatch.
    [Fact]
    public void WithRoomLeftTheRunIsClosed()
    {
        Data(DataMatrixEncoder.Encode([Segment.C40Mode("AIM")], new Options { Size = DataMatrixSize.Find(14, 14) }))[..4].Should().Equal(230, 91, 11, 254);

        // Rule c): two codewords left and one value.
        Data(DataMatrixEncoder.Encode([Segment.C40Mode("AIMAIM"), Segment.AsciiMode("A")], new Options { Size = DataMatrixSize.Find(14, 14) }))
            .Should().Equal(230, 91, 11, 91, 11, 254, 66, 129);
    }

    // Rule d) is for a character of one value; "a" has two in C40.
    [Fact]
    public void ACharacterOfTwoValuesDoesNotFollowAnOpenRun()
    {
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode([Segment.C40Mode("AIMAIMAIM"), Segment.AsciiMode("a")]);
        symbol.Size.DataCodewords.Should().Be(12);
        Data(symbol)[..9].Should().Equal(230, 91, 11, 91, 11, 91, 11, 254, 98);
    }

    // Chosen by the planner, one codeword over the size when closed: 1 + 6 + 1 in 8, and 1 + 15 + 2 in 18.
    [Theory]
    [InlineData("A*>A*>A*>a", 8, DataMatrixSegmentMode.X12)]
    [InlineData("A*>A*>A*>%", 8, DataMatrixSegmentMode.X12)]
    [InlineData("%&/()=.,:+%&/()=.,:+\u00E9", 18, DataMatrixSegmentMode.Edifact)]
    [InlineData("%&/()=.,:+%&/()=.,:+a%", 18, DataMatrixSegmentMode.Edifact)]
    public void ThePlannerUsesAsciiAfterAnOpenRun(string text, int codewords, DataMatrixSegmentMode mode)
    {
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(text);
        symbol.Size.DataCodewords.Should().Be(codewords);
        symbol.Segments.Select(s => s.Mode).Should().Equal(mode, DataMatrixSegmentMode.Ascii);
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be(text);
    }

    // A length above 249 takes two codewords, but one (0) when the field fills the symbol.
    [Fact]
    public void ALongFieldThatFillsTheSymbolSavesACodeword()
    {
        byte[] data = [.. Enumerable.Range(0, 278).Select(i => (byte)(0x80 | (i * 37)))];
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(data);
        symbol.Size.ToString().Should().Be("64x64");
        symbol.Size.DataCodewords.Should().Be(280);
        Data(symbol)[..2].Should().Equal(231, 44);
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be(Encoding.Latin1.GetString(data));
    }

    // "E" and the return code would be the last two of 8 codewords, where a reader is already back in ASCII.
    [Fact]
    public void AnEdifactCharacterThatWouldBeMisreadIsNeverWrittenThatWay()
    {
        Segment[] segments = [Segment.AsciiMode("xy"), Segment.EdifactMode("ABCDE")];

        // As given it needs the next size; with that size ruled out it is refused.
        DataMatrixSymbol asGiven = DataMatrixEncoder.Encode(segments);
        asGiven.Size.DataCodewords.Should().Be(12);
        asGiven.Segments.Should().Equal(segments);
        ZxingOracle.DecodeDataMatrix(asGiven.Matrix)!.Text.Should().Be("xyABCDE");
        BarcodeEncodingException error = ((Action)(() => DataMatrixEncoder.Encode(segments, new Options { Size = DataMatrixSize.Find(14, 14) })))
            .Should().Throw<BarcodeEncodingException>().Which;
        (error.Reason, error.Position).Should().Be((BarcodeEncodingFailure.InvalidSegmentContent, 1));

        // Asked for, "E" goes in ASCII and the smaller size does.
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(segments, new Options { LeftoverHandling = DataMatrixLeftoverHandling.WriteInAscii });
        Data(symbol).Should().Equal(121, 122, 240, 4, 32, 196, 70, 129);
        symbol.Segments.Select(s => (s.Mode, s.Text)).Should().Equal((DataMatrixSegmentMode.Ascii, "xy"), (DataMatrixSegmentMode.Edifact, "ABCD"), (DataMatrixSegmentMode.Ascii, "E"));
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be("xyABCDE");
    }

    // A header of 0, 1 or 2 codewords moves the end; every string of up to four characters, four sizes.
    [Fact]
    public void EveryShortStringFitsExactlyWhereItCan()
    {
        for (int length = 1; length <= 4; length++)
        {
            byte[] data = new byte[length];
            for (int number = (int)Math.Pow(Alphabet.Length, length) - 1; number >= 0; number--)
            {
                int rest = number;
                for (int i = 0; i < length; i++)
                {
                    (rest, int letter) = Math.DivRem(rest, Alphabet.Length);
                    data[i] = Alphabet[letter];
                }

                CheckFit(data, 0);
                CheckFit(data, 1);
            }
        }
    }

    // Longer ones, from fewer kinds of character so that every run and ending comes up.
    [Fact]
    public void SeededStringsFitExactlyWhereTheyCan()
    {
        string[] kinds = ["AB7", "ab7", "A*7", "A%B7", "%&7", "A%a", "\u00E9A7", "\u00E9\u0080a"];
        Random random = new(1149);
        for (int round = 0; round < 400; round++)
        {
            string kind = kinds[round % kinds.Length];
            byte[] data = new byte[random.Next(5, 7)];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (byte)kind[random.Next(kind.Length)];
            }

            CheckFit(data, round % 3);
        }
    }

    // All sizes near their limit, planned: read by our reader and by ZXing.Net, never a size larger than closed runs need.
    [Fact]
    public void PlannedDataNearEveryCapacityReadsBack()
    {
        string[] kinds = ["ABCDEFGH01", "abcdefgh01", "AB*C>\r", "A%B/C(D)", "\u00E9\u00C8\u0081", "Ab1%\u00E9*"];
        Random random = new(16022);
        foreach (DataMatrixSize size in DataMatrixSize.All.Where(s => s.Rows != 144))
        {
            foreach (string kind in kinds)
            {
                // Doubling, then halving, finds the longest prefix that fits; the last four lengths are read.
                char[] all = [.. Enumerable.Range(0, 3000).Select(_ => kind[random.Next(kind.Length)])];
                int longest = 0;
                for (int step = 1024; step > 0; step /= 2)
                {
                    longest += Try(all[..(longest + step)], size) is null ? 0 : step;
                }

                for (int length = Math.Max(1, longest - 3); length <= longest; length++)
                {
                    char[] text = all[..length];
                    DataMatrixSymbol symbol = Try(text, size)!;
                    DataMatrixStreamReader.Read(Data(symbol)).Should().Equal(Encoding.Latin1.GetBytes(text));
                    ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be(new string(text));
                }
            }
        }
    }

    [Theory]
    [InlineData(127)]
    [InlineData(16383)]
    [InlineData(999999)]
    public void LongEciNumbersAreWritten(int assignment)
    {
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode([Segment.Eci(assignment), Segment.AsciiMode("A")]);
        Data(symbol)[0].Should().Be(241);
        symbol.Segments[0].EciAssignment.Should().Be(assignment);
    }

    // The separator after an EDIFACT run at the end: with two codewords left no return code is written.
    [Fact]
    public void AGs1SeparatorMayFollowAnOpenEdifactRun()
    {
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode([Segment.AsciiMode("7"), Segment.EdifactMode("ABCD"), Segment.Fnc1(), Segment.AsciiMode("7")], new Options { Fnc1 = DataMatrixFnc1Mode.Gs1 });
        Data(symbol).Should().Equal(232, 56, 240, 4, 32, 196, 232, 56);
    }

    private static void CheckFit(byte[] data, int header)
    {
        foreach (int side in new[] { 10, 12, 14, 16 })
        {
            Options options = new()
            {
                Size = DataMatrixSize.Find(side, side),
                ReaderProgramming = header == 1,
                Fnc1 = header == 2 ? DataMatrixFnc1Mode.Aim : DataMatrixFnc1Mode.None,
                AimApplicationIndicator = header == 2 ? "A" : null,
            };
            DataMatrixSymbol? symbol = Try(Encoding.Latin1.GetString(data).ToCharArray(), options.Size, options);
            bool fits = EndingSearch.Fits(data, header, options.Size.DataCodewords);
            string because = $"{Convert.ToHexString(data)} after {header} in {side}";
            Assert.True(fits == (symbol is not null), because);
            if (symbol is not null)
            {
                // The header codewords have no plain meaning, so the reader sees "!" in their place.
                byte[] codewords = Data(symbol);
                codewords.AsSpan(0, header).Fill((byte)('!' + 1));
                Assert.True(data.SequenceEqual(DataMatrixStreamReader.Read(codewords)![header..]), because);
                return;
            }
        }
    }

    private static DataMatrixSymbol? Try(char[] text, DataMatrixSize size, Options? options = null)
    {
        try
        {
            return DataMatrixEncoder.Encode(new string(text), options ?? new Options { Size = size });
        }
        catch (BarcodeEncodingException error) when (error.Reason == BarcodeEncodingFailure.DataTooLong)
        {
            return null;
        }
    }

    private static Segment Make(DataMatrixSegmentMode mode, string text) => mode switch
    {
        DataMatrixSegmentMode.C40 => Segment.C40Mode(text),
        DataMatrixSegmentMode.Text => Segment.TextMode(text),
        DataMatrixSegmentMode.X12 => Segment.X12Mode(text),
        _ => Segment.EdifactMode(text),
    };

    private static byte[] Data(DataMatrixSymbol symbol) => [.. DataMatrixGrid.Codewords(symbol).Take(symbol.Size.DataCodewords)];
}
