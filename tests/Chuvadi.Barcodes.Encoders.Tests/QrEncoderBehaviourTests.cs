using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Behaviour from the approved Rule 5 list (rev 3, D-431).</summary>
public sealed class QrEncoderBehaviourTests
{
    // Written as {XXXX} placeholders: xUnit can't carry lone surrogates through test discovery.
    [Theory]
    [InlineData("ab{D800}cd", 2)]       // lone high surrogate
    [InlineData("ab{DC00}cd", 2)]       // lone low surrogate
    [InlineData("a{DC00}{D800}b", 1)]   // reversed pair
    [InlineData("abc{D83D}", 3)]        // high surrogate at the end
    public void LoneSurrogatesAreRejectedWithTheirIndex(string pattern, int index)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        string text = System.Text.RegularExpressions.Regex.Replace(pattern, "\\{([0-9A-F]{4})\\}", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
        Action encode = () => QrEncoder.Encode(text);
        BarcodeEncodingException error = encode.Should().Throw<BarcodeEncodingException>().Which;
        error.Reason.Should().Be(BarcodeEncodingFailure.LoneSurrogate);
        error.Position.Should().Be(index);
    }

    [Fact]
    public void RealReplacementCharacterAndNulAreEncodedAsGiven()
    {
        QrSymbol symbol = QrEncoder.Encode("A�B\0C");
        symbol.Segments.Should().Contain(s => s.Mode == QrSegmentMode.Eci && s.EciAssignment == 26);
        byte[] payload = [.. symbol.Segments.Where(s => s.Mode == QrSegmentMode.Byte).SelectMany(s => s.Data.ToArray())];
        Encoding.UTF8.GetString(payload).Should().Contain("�").And.Contain("\0");
    }

    [Fact]
    public void FiftyMillionCharactersAreRejectedBeforeAnyWork()
    {
        string huge = new('1', 50_000_000);
        QrEncoder.Encode("warm up");
        FluentActions.Invoking(() => QrEncoder.Encode(huge)).Should().Throw<BarcodeEncodingException>();
        BarcodeEncodingFailure? reason = null;
        long before = GC.GetAllocatedBytesForCurrentThread();
        try
        {
            QrEncoder.Encode(huge);
        }
        catch (BarcodeEncodingException error)
        {
            reason = error.Reason;
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        reason.Should().Be(BarcodeEncodingFailure.DataTooLong);

        // What is measured (owner review A1-6): every byte this thread allocates for the whole
        // call, the thrown BarcodeEncodingException and its message included, after one warm-up
        // call so one-time runtime costs (type loading, the first throw) aren't counted. About
        // 300 bytes, and nothing scales with the input. Bar (rev 3 §5): ≤ 1 KB. A cold first
        // call measured from outside, as in the owner's probe, also pays those one-time costs
        // (about 1.4 KB there).
        allocated.Should().BeLessThanOrEqualTo(1024, "only the exception and its message may be allocated");
    }

    [Fact]
    public void Latin1ReportsTheFirstUnencodableCharacter()
    {
        Action encode = () => QrEncoder.Encode("abcΩ", new QrEncodeOptions { CharacterSet = QrCharacterSet.Latin1 });
        BarcodeEncodingException error = encode.Should().Throw<BarcodeEncodingException>().Which;
        error.Reason.Should().Be(BarcodeEncodingFailure.UnencodableCharacter);
        error.Position.Should().Be(3);
    }

    [Fact]
    public void AutoUsesLatin1WithoutEciOrUtf8WithEci26()
    {
        QrEncoder.Encode("Café").Segments.Should().NotContain(s => s.Mode == QrSegmentMode.Eci);
        QrEncoder.Encode("Ω").Segments[0].EciAssignment.Should().Be(26);
    }

    [Fact]
    public void MaxVersionCapsTheSymbolSize()
    {
        string text = new('a', 300);
        QrEncoder.Encode(text).Version.Should().BeGreaterThan(10);
        Action capped = () => QrEncoder.Encode(text, new QrEncodeOptions { MaxVersion = 10 });
        capped.Should().Throw<BarcodeEncodingException>().Which.Reason.Should().Be(BarcodeEncodingFailure.DataTooLong);
        QrEncoder.Encode("HELLO", new QrEncodeOptions { MinVersion = 5 }).Version.Should().Be(5);
    }

    public static IEnumerable<object[]> InvalidOptions =>
    [
        [new QrEncodeOptions { Version = 0 }],
        [new QrEncodeOptions { Version = 41 }],
        [new QrEncodeOptions { Version = 3, MinVersion = 2 }],
        [new QrEncodeOptions { Version = 3, MaxVersion = 4 }],
        [new QrEncodeOptions { MinVersion = 9, MaxVersion = 8 }],
        [new QrEncodeOptions { Mask = 8 }],
        [new QrEncodeOptions { Mask = -1 }],
        [new QrEncodeOptions { Fnc1 = QrFnc1Mode.Aim }],
        [new QrEncodeOptions { Fnc1 = QrFnc1Mode.Aim, AimApplicationIndicator = "123" }],
        [new QrEncodeOptions { Fnc1 = QrFnc1Mode.Aim, AimApplicationIndicator = "%" }],
        [new QrEncodeOptions { Fnc1 = QrFnc1Mode.Gs1, AimApplicationIndicator = "12" }],
        [new QrEncodeOptions { ErrorCorrection = (QrErrorCorrectionLevel)9 }],
        [new QrEncodeOptions { CharacterSet = (QrCharacterSet)9 }],
    ];

    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void InvalidOptionsAreArgumentErrors(QrEncodeOptions options)
    {
        Action encode = () => QrEncoder.Encode("HELLO", options);
        encode.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CharacterSetApplies_OnlyToText()
    {
        Action bytes = () => QrEncoder.Encode([1, 2, 3], new QrEncodeOptions { CharacterSet = QrCharacterSet.Utf8 });
        bytes.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SegmentsCopyTheirBytes()
    {
        byte[] source = [1, 2, 3];
        QrSegment segment = QrSegment.Bytes(source);
        source[0] = 99;
        segment.Data.ToArray().Should().Equal(1, 2, 3);
    }

    [Fact]
    public void SegmentFactoriesValidateContent()
    {
        ((Action)(() => QrSegment.Numeric("12a"))).Should().Throw<ArgumentException>();
        ((Action)(() => QrSegment.Alphanumeric("abc"))).Should().Throw<ArgumentException>();
        ((Action)(() => QrSegment.Kanji("A"))).Should().Throw<ArgumentException>();
        ((Action)(() => QrSegment.Eci(1_000_000))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => QrSegment.Bytes([]))).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ExplicitSegmentsAreEncodedAsGiven()
    {
        QrSegment[] segments = [QrSegment.Eci(4), QrSegment.Bytes([0xA1, 0xB2]), QrSegment.Numeric("2026")];
        QrSymbol symbol = QrEncoder.Encode(segments);
        symbol.Segments.Select(s => s.Mode).Should().Equal(QrSegmentMode.Eci, QrSegmentMode.Byte, QrSegmentMode.Numeric);
    }

    [Fact]
    public void BoostRaisesTheLevelOnlyWhenTheSizeStaysTheSame()
    {
        QrEncoder.Encode("HI", new QrEncodeOptions { ErrorCorrection = QrErrorCorrectionLevel.L }).ErrorCorrection.Should().Be(QrErrorCorrectionLevel.L);
        QrSymbol boosted = QrEncoder.Encode("HI", new QrEncodeOptions { ErrorCorrection = QrErrorCorrectionLevel.L, BoostErrorCorrection = true });
        boosted.ErrorCorrection.Should().Be(QrErrorCorrectionLevel.H);
        boosted.Version.Should().Be(1);
    }

    [Fact]
    public void CancelledTokenStopsTheCall()
    {
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();
        Action encode = () => QrEncoder.Encode("HELLO", null, cancelled.Token);
        encode.Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void OutputIsIdenticalAcrossThreads()
    {
        string text = "Determinism 0123456789 தமிழ் " + new string('x', 200);
        string expected = QrEncoder.Encode(text).Matrix.ToString();
        string[] results = new string[16];
        Parallel.For(0, 16, i => results[i] = QrEncoder.Encode(text).Matrix.ToString());
        results.Should().AllBe(expected);
    }

    [Fact]
    public void StructuredAppendHonoursAFixedCountAndRejectsTooShortMessages()
    {
        QrEncoder.EncodeStructuredAppend("ABCDEFGHIJ", new QrStructuredAppendOptions { Count = 4 }).Should().HaveCount(4);
        Action tooShort = () => QrEncoder.EncodeStructuredAppend("A", new QrStructuredAppendOptions { Count = 2 });
        tooShort.Should().Throw<BarcodeEncodingException>();
        Action badCount = () => QrEncoder.EncodeStructuredAppend("ABCDEF", new QrStructuredAppendOptions { Count = 17 });
        badCount.Should().Throw<ArgumentException>();
    }
}
