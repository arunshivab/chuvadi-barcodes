using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;
using Options = Chuvadi.Barcodes.Encoders.DataMatrixEncodeOptions;
using Segment = Chuvadi.Barcodes.Encoders.DataMatrixSegment;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>The public Data Matrix encoder: every option, every failure, every cell of the conflict table (API shape revision 2, section 4.3).</summary>
public sealed class DataMatrixEncoderTests
{
    private static readonly Options Gs1 = new() { Fnc1 = DataMatrixFnc1Mode.Gs1 };
    private static readonly Options Aim = new() { Fnc1 = DataMatrixFnc1Mode.Aim, AimApplicationIndicator = "37" };
    private static readonly Options Macro = new() { Macro = DataMatrixMacro.Macro05 };
    private static readonly Options InAscii = new() { LeftoverHandling = DataMatrixLeftoverHandling.WriteInAscii };
    private static readonly Options Programming = new() { ReaderProgramming = true };

    // DM-6 A.7: "123456" fills a 10 x 10 symbol with 142 164 186.
    [Fact]
    public void TheWorkedExampleComesOutOfThePublicApi()
    {
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode("123456");
        symbol.Format.Should().Be(BarcodeFormat.DataMatrix);
        symbol.QuietZoneModules.Should().Be(1);
        symbol.Size.Should().Be(DataMatrixSize.Find(10, 10));
        DataMatrixGrid.Codewords(symbol).Should().Equal(142, 164, 186, 114, 25, 5, 88, 102);
        symbol.Segments.Should().ContainSingle().Which.Text.Should().Be("123456");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" leading, double  and trailing ")]
    [InlineData("\0\u001D\r\n\u007F")]
    [InlineData("Caf\u00E9 \u00FF")]
    [InlineData("\uFFFD real replacement character")]
    [InlineData("e\u0301 and \u00E9 stay different")]
    [InlineData("தமிழ் உரை 12")]
    [InlineData("😀 A")]
    public void TextComesBackExactly(string text)
    {
        ZxingOracle.DecodeDataMatrix(DataMatrixEncoder.Encode(text).Matrix)!.Text.Should().Be(text);
    }

    [Fact]
    public void AutoUsesLatin1WithoutEciOrUtf8WithEci26()
    {
        DataMatrixEncoder.Encode("Caf\u00E9").Segments.Should().NotContain(s => s.Mode == DataMatrixSegmentMode.Eci);
        DataMatrixEncoder.Encode("Ω").Segments[0].EciAssignment.Should().Be(26);
        DataMatrixEncoder.Encode("A", new Options { CharacterSet = DataMatrixCharacterSet.Utf8 }).Segments[0].EciAssignment.Should().Be(26);
    }

    [Fact]
    public void Latin1ReportsTheFirstUnencodableCharacter() =>
        Failure(() => DataMatrixEncoder.Encode("abcΩ", new Options { CharacterSet = DataMatrixCharacterSet.Latin1 }), BarcodeEncodingFailure.UnencodableCharacter, 3);

    // In code, not in attributes: an attribute cannot hold a lone surrogate.
    [Fact]
    public void LoneSurrogatesAreRejectedWithTheirIndex()
    {
        Failure(() => DataMatrixEncoder.Encode("ab\uD800"), BarcodeEncodingFailure.LoneSurrogate, 2);
        Failure(() => DataMatrixEncoder.Encode("\uDC00"), BarcodeEncodingFailure.LoneSurrogate, 0);
        Failure(() => DataMatrixEncoder.Encode("\uD83D\uDE00\uD800x"), BarcodeEncodingFailure.LoneSurrogate, 2);
    }

    [Fact]
    public void EveryByteIsCarriedWithoutAnEci()
    {
        byte[] data = [.. Enumerable.Range(0, 256).Select(i => (byte)i)];
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(data);
        symbol.Segments.SelectMany(s => s.Mode == DataMatrixSegmentMode.Base256 ? s.Data.ToArray() : Encoding.Latin1.GetBytes(s.Text!)).Should().Equal(data);
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be(Encoding.Latin1.GetString(data));
    }

    [Fact]
    public void ShapeDecidesWhichSizesAreUsed()
    {
        // 13 codewords: squares 18x18 (324 modules); rectangles 12x26 (312).
        const string Text = "abc!DEF?ghi=J";
        Size(new Options()).Should().Be("18x18");
        Size(new Options { Shape = DataMatrixShape.Rectangle }).Should().Be("12x26");
        Size(new Options { Shape = DataMatrixShape.Any }).Should().Be("12x26");

        static string Size(Options options) => DataMatrixEncoder.Encode(Text, options).Size.ToString();
    }

    [Fact]
    public void SizeDecidesAloneAndTheCapacityLimitsWork()
    {
        DataMatrixSize wide = DataMatrixSize.Find(16, 48);
        DataMatrixEncoder.Encode("A", new Options { Size = wide }).Size.Should().Be(wide);
        DataMatrixEncoder.Encode("A", new Options { MinSize = wide }).Size.ToString().Should().Be("32x32");
        DataMatrixEncoder.Encode("A", new Options { MinSize = wide, Shape = DataMatrixShape.Rectangle }).Size.Should().Be(wide);
        DataMatrixEncoder.Encode(new string('7', 88), new Options { MaxSize = DataMatrixSize.Find(26, 26) }).Size.ToString().Should().Be("26x26");
        Failure(() => DataMatrixEncoder.Encode(new string('7', 90), new Options { MaxSize = DataMatrixSize.Find(26, 26) }), BarcodeEncodingFailure.DataTooLong, -1);
        Failure(() => DataMatrixEncoder.Encode(new string('7', 90), new Options { Size = DataMatrixSize.Find(26, 26) }), BarcodeEncodingFailure.DataTooLong, -1);
        Failure(() => DataMatrixEncoder.Encode(new string('7', 100), new Options { Shape = DataMatrixShape.Rectangle }), BarcodeEncodingFailure.DataTooLong, -1);
        Failure(() => DataMatrixEncoder.Encode("A", new Options { Shape = DataMatrixShape.Rectangle, MinSize = DataMatrixSize.Find(32, 32) }), BarcodeEncodingFailure.DataTooLong, -1);
    }

    public static IEnumerable<object[]> InvalidOptions =>
    [
        [new Options { Shape = (DataMatrixShape)9 }],
        [new Options { CharacterSet = (DataMatrixCharacterSet)9 }],
        [new Options { Fnc1 = (DataMatrixFnc1Mode)9 }],
        [new Options { LeftoverHandling = (DataMatrixLeftoverHandling)9 }],
        [new Options { Macro = (DataMatrixMacro)9 }],
        [new Options { Size = DataMatrixSize.All[0], MinSize = DataMatrixSize.All[0] }],
        [new Options { Size = DataMatrixSize.All[0], MaxSize = DataMatrixSize.All[0] }],
        [new Options { MinSize = DataMatrixSize.All[5], MaxSize = DataMatrixSize.All[1] }],
        [new Options { AimApplicationIndicator = "12" }],
        [Gs1 with { AimApplicationIndicator = "12" }],
        [Aim with { AimApplicationIndicator = null }],
        [Aim with { AimApplicationIndicator = "" }],
        [Aim with { AimApplicationIndicator = "1" }],
        [Aim with { AimApplicationIndicator = "123" }],
        [Aim with { AimApplicationIndicator = "AB" }],
        [Aim with { AimApplicationIndicator = "\u00E9" }],

        // The "Arg" cells of the conflict table.
        [Gs1 with { Macro = DataMatrixMacro.Macro05 }],
        [Aim with { Macro = DataMatrixMacro.Macro06 }],
        [Gs1 with { ReaderProgramming = true }],
        [Aim with { ReaderProgramming = true }],
        [Macro with { ReaderProgramming = true }],
    ];

    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void InvalidOptionsAreArgumentErrors(DataMatrixEncodeOptions options)
    {
        ((Action)(() => DataMatrixEncoder.Encode("HELLO", options))).Should().Throw<ArgumentException>();
        ((Action)(() => DataMatrixEncoder.Encode([1, 2], options))).Should().Throw<ArgumentException>();
        ((Action)(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A")], options))).Should().Throw<ArgumentException>();
    }

    // The "FNA" cells: an ECI with a macro or with reader programming.
    [Fact]
    public void AnEciGoesWithNeitherMacroNorReaderProgramming()
    {
        foreach (Options options in new[] { Macro, Programming })
        {
            Failure(() => DataMatrixEncoder.Encode("Ω", options), BarcodeEncodingFailure.FeatureNotAllowed, -1);
            Failure(() => DataMatrixEncoder.Encode("A", options with { CharacterSet = DataMatrixCharacterSet.Utf8 }), BarcodeEncodingFailure.FeatureNotAllowed, -1);
            Failure(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A"), Segment.Eci(3)], options), BarcodeEncodingFailure.FeatureNotAllowed, 1);
        }
    }

    // The "OK" cells: GS1 or AIM with an ECI; header codewords from DM-1's table.
    [Fact]
    public void HeadersComeFirstInTheirOrder()
    {
        Start("1212", new Options()).Should().Equal(142, 142);
        Start("1212", Gs1).Should().Equal(232, 142, 142);
        Start("1212", Aim).Should().Equal(167, 232, 142, 142);
        Start("1212", Aim with { AimApplicationIndicator = "z" }).Should().Equal(123, 232, 142, 142);
        Start("1212", Macro).Should().Equal(236, 142, 142);
        Start("1212", new Options { Macro = DataMatrixMacro.Macro06 }).Should().Equal(237, 142, 142);
        Start("1212", Programming).Should().Equal(234, 142, 142);
        Start("1212", Gs1 with { CharacterSet = DataMatrixCharacterSet.Utf8 }).Should().Equal(232, 241, 27, 142, 142);
        Start("1212", Aim with { CharacterSet = DataMatrixCharacterSet.Utf8 }).Should().Equal(167, 232, 241, 27, 142, 142);

        static byte[] Start(string text, Options options)
        {
            DataMatrixSymbol symbol = DataMatrixEncoder.Encode(text, options);
            (symbol.Fnc1, symbol.Macro, symbol.ReaderProgramming).Should().Be((options.Fnc1, options.Macro, options.ReaderProgramming));
            return [.. DataMatrixGrid.Codewords(symbol).Take(symbol.Size.DataCodewords).TakeWhile(c => c != 129)];
        }
    }

    [Fact]
    public void Gs1SeparatorsAreFnc1AndNeverALiteralGs()
    {
        const string Data = "10ABC\u001D2112";
        DataMatrixSymbol fromText = DataMatrixEncoder.Encode(Data, Gs1);
        fromText.Segments.Select(s => s.Mode).Should().Equal(DataMatrixSegmentMode.Ascii, DataMatrixSegmentMode.Fnc1, DataMatrixSegmentMode.Ascii);
        DataMatrixGrid.Codewords(fromText).Take(8).Should().Equal(232, 140, 66, 67, 68, 232, 151, 142);
        DataMatrixEncoder.Encode(Encoding.ASCII.GetBytes(Data), Gs1).Matrix.Should().Be(fromText.Matrix);
        DataMatrixEncoder.Encode([Segment.AsciiMode("10ABC"), Segment.Fnc1(), Segment.AsciiMode("2112")], Gs1).Matrix.Should().Be(fromText.Matrix);

        // Without GS1 it is ordinary data: ASCII 29 is codeword 30.
        DataMatrixGrid.Codewords(DataMatrixEncoder.Encode(Data)).Take(7).Should().Equal(140, 66, 67, 68, 30, 151, 142);
    }

    [Fact]
    public void SeparatorsInSegmentsFollowTheGs1Option()
    {
        ((Action)(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A"), Segment.Fnc1()]))).Should().Throw<ArgumentException>();
        Failure(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A"), Segment.C40Mode("AB\u001D")], Gs1), BarcodeEncodingFailure.InvalidSegmentContent, 1);
        Failure(() => DataMatrixEncoder.Encode([Segment.Base256Mode([0x1D])], Gs1), BarcodeEncodingFailure.InvalidSegmentContent, 0);
    }

    [Fact]
    public void SegmentFactoriesValidateContentAndCopyBytes()
    {
        byte[] source = [1, 2];
        Segment segment = Segment.Base256Mode(source);
        source[0] = 9;
        segment.Data.ToArray().Should().Equal(1, 2);
        (segment.Text, segment.EciAssignment, segment.Mode).Should().Be((null, -1, DataMatrixSegmentMode.Base256));

        Segment text = Segment.TextMode("abc");
        (text.Text, text.Data.Length, text.Mode).Should().Be(("abc", 0, DataMatrixSegmentMode.Text));
        Segment.Eci(999_999).EciAssignment.Should().Be(999_999);

        Action[] wrong =
        [
            () => Segment.AsciiMode(""), () => Segment.AsciiMode("\u0100"), () => Segment.AsciiMode(null!),
            () => Segment.C40Mode("Ω"), () => Segment.TextMode("Ω"), () => Segment.X12Mode("a"), () => Segment.X12Mode("\u0141"),
            () => Segment.EdifactMode("a"), () => Segment.EdifactMode("_"), () => Segment.Base256Mode([]),
            () => Segment.Eci(-1), () => Segment.Eci(1_000_000),
        ];
        foreach (Action action in wrong)
        {
            action.Should().Throw<ArgumentException>();
        }
    }

    [Fact]
    public void WholeGroupsAreEncodedAsGiven()
    {
        Segment[] segments = [Segment.TextMode("ABC"), Segment.EdifactMode("ABC"), Segment.X12Mode("ABC"), Segment.Base256Mode([65]), Segment.AsciiMode("12")];
        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(segments);
        symbol.Segments.Should().Equal(segments);
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be("ABCABCABCA12");
    }

    // Values per character: C40 A = 1, a = 2, É = 3 (high bit, then I).
    [Theory]
    [InlineData(DataMatrixSegmentMode.C40, "ABCD", "ABC", "D")]
    [InlineData(DataMatrixSegmentMode.C40, "ABCDE", "ABC", "DE")]
    [InlineData(DataMatrixSegmentMode.C40, "ABCaa", "ABC", "aa")]
    [InlineData(DataMatrixSegmentMode.C40, "A", "", "A")]
    [InlineData(DataMatrixSegmentMode.C40, "A\u00C9\u00C9\u00C9", "", "A\u00C9\u00C9\u00C9")]
    [InlineData(DataMatrixSegmentMode.Text, "abcd", "abc", "d")]
    [InlineData(DataMatrixSegmentMode.X12, "ABCDE", "ABC", "DE")]
    public void LeftoversAreRefusedOrWrittenInAsciiWhenAsked(DataMatrixSegmentMode mode, string text, string kept, string leftover)
    {
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(leftover);
        Segment segment = mode switch
        {
            DataMatrixSegmentMode.C40 => Segment.C40Mode(text),
            DataMatrixSegmentMode.Text => Segment.TextMode(text),
            _ => Segment.X12Mode(text),
        };
        Segment[] segments = [Segment.AsciiMode("x"), segment, Segment.AsciiMode("7")];
        Failure(() => DataMatrixEncoder.Encode(segments), BarcodeEncodingFailure.InvalidSegmentContent, 1);

        DataMatrixSymbol symbol = DataMatrixEncoder.Encode(segments, InAscii);
        (DataMatrixSegmentMode, string?)[] expected = kept.Length == 0
            ? [(DataMatrixSegmentMode.Ascii, "x"), (DataMatrixSegmentMode.Ascii, leftover), (DataMatrixSegmentMode.Ascii, "7")]
            : [(DataMatrixSegmentMode.Ascii, "x"), (mode, kept), (DataMatrixSegmentMode.Ascii, leftover), (DataMatrixSegmentMode.Ascii, "7")];
        symbol.Segments.Select(s => (s.Mode, s.Text)).Should().Equal(expected);
        ZxingOracle.DecodeDataMatrix(symbol.Matrix)!.Text.Should().Be("x" + text + "7");
    }

    // The last segment may end part way through a triplet only where the symbol ends too.
    [Fact]
    public void LeftoversOfTheLastSegmentAreRefusedUnlessTheSymbolEndsThere()
    {
        Segment[] two = [Segment.C40Mode("AIMAB")];
        DataMatrixEncoder.Encode(two).Segments.Should().Equal(two);
        Failure(() => DataMatrixEncoder.Encode(two, new Options { Size = DataMatrixSize.Find(14, 14) }), BarcodeEncodingFailure.InvalidSegmentContent, 0);
        Failure(() => DataMatrixEncoder.Encode([Segment.C40Mode("AIMA")]), BarcodeEncodingFailure.InvalidSegmentContent, 0);
        ((Func<object>)(() => DataMatrixEncoder.Encode([Segment.C40Mode("AIMA")]))).Should().Throw<BarcodeEncodingException>().WithMessage("*last 1 character*segment 0*");
    }

    // "aa1" is five values: with the latch, exactly the 5 codewords of 12x12. In ASCII it would take 3.
    [Fact]
    public void ASegmentThatFitsAsGivenIsNeverMovedToAscii()
    {
        Segment[] segments = [Segment.C40Mode("aa1")];
        DataMatrixEncoder.Encode(segments, InAscii with { Size = DataMatrixSize.Find(12, 12) }).Segments.Should().Equal(segments);
    }

    // The size is the problem when the data would not fit with its leftovers in ASCII either.
    [Fact]
    public void DataThatIsTooLongIsNotBlamedOnItsLeftovers()
    {
        Segment[] segments = [Segment.C40Mode("AIMAIMAIMA")];
        Options small = new() { Size = DataMatrixSize.Find(10, 10) };
        Failure(() => DataMatrixEncoder.Encode(segments, small), BarcodeEncodingFailure.DataTooLong, -1);
        Failure(() => DataMatrixEncoder.Encode(segments, small with { LeftoverHandling = DataMatrixLeftoverHandling.WriteInAscii }), BarcodeEncodingFailure.DataTooLong, -1);
    }

    [Fact]
    public void LeftoverHandlingDoesNotAffectTextAndBytes()
    {
        const string Text = "ABCDEFGHIJKLMN%&/()=ab";
        DataMatrixEncoder.Encode(Text, InAscii).Matrix.Should().Be(DataMatrixEncoder.Encode(Text).Matrix);
        DataMatrixEncoder.Encode(Encoding.ASCII.GetBytes(Text), InAscii).Matrix.Should().Be(DataMatrixEncoder.Encode(Text).Matrix);
    }

    [Fact]
    public void ReportedSegmentsEncodeToTheSameSymbol()
    {
        (string Text, Options Options)[] cases =
        [
            ("ABCDEFGHIJKLMNO123 abcdefghijkl 4567890", new Options()),
            ("தமிழ் ABCDEFGHIJKL", new Options()),
            ("01095011010209171719050810ABCD1234\u001D2110", Gs1),
            ("Payload 123456 PAYLOAD AAAA", Aim),
            ("ABCDEFGHIJKL", Macro),
        ];
        foreach ((string text, Options options) in cases)
        {
            DataMatrixSymbol symbol = DataMatrixEncoder.Encode(text, options);
            DataMatrixSymbol again = DataMatrixEncoder.Encode(symbol.Segments, options);
            again.Matrix.Should().Be(symbol.Matrix, text);
        }
    }

    [Fact]
    public void SegmentProblemsAreReportedByIndex()
    {
        ((Action)(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A"), null!]))).Should().Throw<ArgumentException>().WithMessage("*1*");
        ((Action)(() => DataMatrixEncoder.Encode((IReadOnlyList<Segment>)null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => DataMatrixEncoder.Encode((string)null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => DataMatrixEncoder.Encode("A", new Options { CharacterSet = DataMatrixCharacterSet.Utf8, Size = null }))).Should().NotThrow();
        ((Action)(() => DataMatrixEncoder.Encode([1], new Options { CharacterSet = DataMatrixCharacterSet.Utf8 }))).Should().Throw<ArgumentException>();
        ((Action)(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A")], new Options { CharacterSet = DataMatrixCharacterSet.Latin1 }))).Should().Throw<ArgumentException>();
        Failure(() => DataMatrixEncoder.Encode([Segment.Base256Mode(new byte[2000])]), BarcodeEncodingFailure.DataTooLong, -1);
    }

    // Interim (CLEANROOM.md 7b): refused, never guessed, until a source settles them.
    [Fact]
    public void WhatHasNoSourceYetIsRefused()
    {
        Failure(() => DataMatrixEncoder.Encode("A", new Options { Size = DataMatrixSize.Find(144, 144) }), BarcodeEncodingFailure.FeatureNotAllowed, -1);
        Failure(() => DataMatrixEncoder.Encode(new string('7', 3000)), BarcodeEncodingFailure.FeatureNotAllowed, -1);
        Failure(() => DataMatrixEncoder.Encode(new string('7', 3117)), BarcodeEncodingFailure.DataTooLong, -1);
    }

    [Fact]
    public void HugeInputIsRejectedBeforeAnyWork()
    {
        string text = new('A', 50_000_000);
        ((Action)(() => DataMatrixEncoder.Encode(text))).Should().Throw<BarcodeEncodingException>();
        long before = GC.GetAllocatedBytesForCurrentThread();
        try
        {
            DataMatrixEncoder.Encode(text);
        }
        catch (BarcodeEncodingException error) when (error.Reason == BarcodeEncodingFailure.DataTooLong)
        {
        }

        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThanOrEqualTo(1024);
    }

    // 3,000 characters pass the length check but make 9,000 UTF-8 bytes, and a codeword carries two bytes at most.
    [Fact]
    public void LongUtf8IsRejectedBeforePlanning()
    {
        string text = new('\u0BA4', 3000);
        ((Action)(() => DataMatrixEncoder.Encode(text))).Should().Throw<BarcodeEncodingException>();
        long before = GC.GetAllocatedBytesForCurrentThread();
        Failure(() => DataMatrixEncoder.Encode(text), BarcodeEncodingFailure.DataTooLong, -1);
        (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(100_000);
    }

    [Fact]
    public void CancelledTokenStopsEveryOverload()
    {
        CancellationToken cancelled = new(true);
        ((Action)(() => DataMatrixEncoder.Encode("A", null, cancelled))).Should().Throw<OperationCanceledException>();
        ((Action)(() => DataMatrixEncoder.Encode([1], null, cancelled))).Should().Throw<OperationCanceledException>();
        ((Action)(() => DataMatrixEncoder.Encode([Segment.AsciiMode("A")], null, cancelled))).Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void OutputIsIdenticalAcrossThreads()
    {
        const string Text = "Determinism 0123456789 ABCDEFGHIJKL \u00E9\u00E8";
        BitMatrix expected = DataMatrixEncoder.Encode(Text).Matrix;
        Parallel.For(0, 64, _ => DataMatrixEncoder.Encode(Text).Matrix.Should().Be(expected));
    }

    [Fact]
    public void SizesAreFoundComparedAndOrdered()
    {
        DataMatrixSize.Find(24, 24).ToString().Should().Be("24x24");
        (DataMatrixSize.Find(24, 24).DataCodewords, DataMatrixSize.Find(24, 24).ErrorCorrectionCodewords, DataMatrixSize.Find(24, 24).IsSquare).Should().Be((36, 24, true));
        DataMatrixSize.Find(8, 18).IsSquare.Should().BeFalse();
        DataMatrixSize.TryFind(18, 8, out DataMatrixSize? none).Should().BeFalse();
        none.Should().BeNull();
        ((Action)(() => DataMatrixSize.Find(13, 13))).Should().Throw<ArgumentException>();
        DataMatrixSize.Find(8, 32).Equals((object)DataMatrixSize.Find(8, 32)).Should().BeTrue();
        DataMatrixSize.Find(8, 32).Equals(null).Should().BeFalse();
        DataMatrixSize.All.Should().Equal(DataMatrixSize.All.OrderBy(s => s.DataCodewords).ThenBy(s => s.Rows));
    }

    // Every rectangle through all three renderers: true width and height, 1-module quiet zone.
    [Fact]
    public void RectanglesRenderAtTheirTrueSize()
    {
        foreach (DataMatrixSize size in DataMatrixSize.All.Where(s => !s.IsSquare))
        {
            DataMatrixSymbol symbol = DataMatrixEncoder.Encode("12345", new Options { Size = size });
            LuminanceImage image = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 3 });
            (image.Width, image.Height).Should().Be(((size.Columns + 2) * 3, (size.Rows + 2) * 3));
            PngRenderer.Render(symbol).Should().NotBeEmpty();
            SvgRenderer.Render(symbol).Should().Contain("<svg");
        }
    }

    private static void Failure(Func<DataMatrixSymbol> encode, BarcodeEncodingFailure reason, int position)
    {
        BarcodeEncodingException error = encode.Should().Throw<BarcodeEncodingException>().Which;
        (error.Reason, error.Position).Should().Be((reason, position));
    }
}
