using System;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>Rule 5 B-58, B-59, B-59a, B-60 and L-6/L-7: one broken rule per file.</summary>
public sealed class PngStructureTests
{
    private static readonly byte[] Grey2x2Data = PngBuilder.Deflate([0, 10, 20, 0, 30, 40]);

    [Fact]
    public void ReadsTheValidBaseFile()
    {
        PixelBuffer pixels = PngReader.Read(PngBuilder.Grey2x2().End().Build());
        Fixtures.Tight(pixels).Should().Equal(10, 20, 30, 40);
    }

    public static TheoryData<string, byte[], ImageDecodingFailure> Broken() => new()
    {
        { "width 0", new PngBuilder().Chunk("IHDR", PngBuilder.Header(0, 2, 8, 0)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "height 0", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 0, 8, 0)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "bit depth 3", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 3, 0)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "RGB 4-bit", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 4, 2)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "interlace 2", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0, 2)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "IHDR not first", new PngBuilder().Chunk("tEXt", [65, 0, 66]).Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "second IHDR", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "IHDR length 12", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)[..12]).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "FDICT set", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", WithHeader(Grey2x2Data, 0x78, 0xBB)).End().Build(), ImageDecodingFailure.CorruptCompressedData },
        { "zlib method 7", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", WithHeader(Grey2x2Data, 0x77, 0x85)).End().Build(), ImageDecodingFailure.CorruptCompressedData },
        { "zlib window 64K", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", WithHeader(Grey2x2Data, 0x88, 0x98)).End().Build(), ImageDecodingFailure.CorruptCompressedData },
        { "zlib check bits", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", WithHeader(Grey2x2Data, 0x78, 0x9D)).End().Build(), ImageDecodingFailure.CorruptCompressedData },
        { "corrupt deflate", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", [0x78, 0x9C, 0xFF, 0xFF, 0xFF, 0xFF]).End().Build(), ImageDecodingFailure.CorruptCompressedData },
        { "one byte too many", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", PngBuilder.Deflate([0, 10, 20, 0, 30, 40, 0])).End().Build(), ImageDecodingFailure.TrailingData },
        { "one byte too few", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", PngBuilder.Deflate([0, 10, 20, 0, 30])).End().Build(), ImageDecodingFailure.Truncated },
        { "filter type 5", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", PngBuilder.Deflate([5, 10, 20, 0, 30, 40])).End().Build(), ImageDecodingFailure.BadStructure },
        { "palette without PLTE", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 3)).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "PLTE in greyscale", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("PLTE", [1, 2, 3]).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "PLTE in grey+alpha", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 4)).Chunk("PLTE", [1, 2, 3]).Chunk("IDAT", PngBuilder.Deflate([0, 1, 2])).End().Build(), ImageDecodingFailure.BadStructure },
        { "PLTE length 4", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 3)).Chunk("PLTE", [1, 2, 3, 4]).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "PLTE empty", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 3)).Chunk("PLTE", []).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "PLTE over 2^depth", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 1, 3)).Chunk("PLTE", new byte[9]).Chunk("IDAT", PngBuilder.Deflate([0, 0])).End().Build(), ImageDecodingFailure.BadStructure },
        { "second PLTE", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 3)).Chunk("PLTE", new byte[3]).Chunk("PLTE", new byte[3]).Chunk("IDAT", PngBuilder.Deflate([0, 0])).End().Build(), ImageDecodingFailure.BadStructure },
        { "palette index outside PLTE", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 3)).Chunk("PLTE", new byte[3]).Chunk("IDAT", PngBuilder.Deflate([0, 1])).End().Build(), ImageDecodingFailure.BadStructure },
        { "tRNS longer than PLTE", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 3)).Chunk("PLTE", new byte[3]).Chunk("tRNS", [1, 2]).Chunk("IDAT", PngBuilder.Deflate([0, 0])).End().Build(), ImageDecodingFailure.BadStructure },
        { "tRNS in grey+alpha", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 4)).Chunk("tRNS", [0, 1]).Chunk("IDAT", PngBuilder.Deflate([0, 1, 2])).End().Build(), ImageDecodingFailure.BadStructure },
        { "tRNS in RGBA", new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 6)).Chunk("tRNS", new byte[6]).Chunk("IDAT", PngBuilder.Deflate([0, 1, 2, 3, 4])).End().Build(), ImageDecodingFailure.BadStructure },
        { "tRNS wrong length", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("tRNS", [0]).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "second tRNS", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("tRNS", [0, 1]).Chunk("tRNS", [0, 1]).Chunk("IDAT", Grey2x2Data).End().Build(), ImageDecodingFailure.BadStructure },
        { "IDAT not consecutive", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", Grey2x2Data[..4]).Chunk("tEXt", [65, 0, 66]).Chunk("IDAT", Grey2x2Data[4..]).End().Build(), ImageDecodingFailure.BadStructure },
        { "no IDAT", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).End().Build(), ImageDecodingFailure.BadStructure },
        { "no IEND", PngBuilder.Grey2x2().Build(), ImageDecodingFailure.Truncated },
        { "IEND with data", PngBuilder.Grey2x2().Chunk("IEND", [0]).Build(), ImageDecodingFailure.BadStructure },
        { "bytes after IEND", PngBuilder.Grey2x2().End().Raw(0).Build(), ImageDecodingFailure.TrailingData },
        { "second IEND", PngBuilder.Grey2x2().End().End().Build(), ImageDecodingFailure.TrailingData },
        { "IDAT after IEND", PngBuilder.Grey2x2().End().Chunk("IDAT", Grey2x2Data).Build(), ImageDecodingFailure.TrailingData },
        { "unknown critical chunk", PngBuilder.Grey2x2().Chunk("ABCD", []).End().Build(), ImageDecodingFailure.BadStructure },
        { "unknown ancillary, bad CRC", PngBuilder.Grey2x2().Chunk("abCd", [1, 2], badCrc: true).End().Build(), ImageDecodingFailure.BadChecksum },
        { "IDAT bad CRC", new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("IDAT", Grey2x2Data, badCrc: true).End().Build(), ImageDecodingFailure.BadChecksum },
        { "chunk type not letters", PngBuilder.Grey2x2().Chunk("ab1d", []).End().Build(), ImageDecodingFailure.BadStructure },
        { "length over 2^31 - 1", PngBuilder.Grey2x2().Raw(0x80, 0, 0, 0, (byte)'a', (byte)'b', (byte)'c', (byte)'d').Build(), ImageDecodingFailure.BadStructure },
        { "chunk cut short", PngBuilder.Grey2x2().Raw(0, 0, 0, 9, (byte)'a', (byte)'b').Build(), ImageDecodingFailure.Truncated },
        { "signature only", new PngBuilder().Build(), ImageDecodingFailure.Truncated },
    };

    [Theory]
    [MemberData(nameof(Broken))]
    public void RejectsEachBrokenRule(string why, byte[] file, ImageDecodingFailure reason)
    {
        _ = why;
        FluentActions.Invoking(() => PngReader.Read(file)).Should().Throw<ImageDecodingException>().Which.Reason.Should().Be(reason);
        FluentActions.Invoking(() => PngReader.ReadLuminance(file)).Should().Throw<ImageDecodingException>().Which.Reason.Should().Be(reason);
    }

    [Fact]
    public void SkipsUnknownAncillaryChunksWithAGoodCrc()
    {
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("abCd", [1, 2]).Chunk("IDAT", Grey2x2Data).Chunk("zzZz", [3]).End().Build();
        Fixtures.Tight(PngReader.Read(file)).Should().Equal(10, 20, 30, 40);
    }

    [Fact]
    public void IgnoresASuggestedPaletteInTruecolour()
    {
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(1, 1, 8, 2)).Chunk("PLTE", [9, 9, 9]).Chunk("IDAT", PngBuilder.Deflate([0, 1, 2, 3])).End().Build();
        PixelBuffer pixels = PngReader.Read(file);
        pixels.Format.Should().Be(PixelFormat.Rgb24);
        Fixtures.Tight(pixels).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void ReturnsTheDefaultImageOfAnAnimatedPng()
    {
        // acTL / fcTL / fdAT are ancillary: checked, then skipped (B-60).
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("acTL", new byte[8]).Chunk("fcTL", new byte[26])
            .Chunk("IDAT", Grey2x2Data).Chunk("fcTL", new byte[26]).Chunk("fdAT", new byte[8]).End().Build();
        Fixtures.Tight(PngReader.Read(file)).Should().Equal(10, 20, 30, 40);
    }

    [Fact]
    public void ComparesTransparencyOnSixteenBitValues()
    {
        // Two 16-bit grey samples that both reduce to 8-bit 0x12: only the exact tRNS match is clear (B-61).
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 1, 16, 0)).Chunk("tRNS", [0x12, 0x34])
            .Chunk("IDAT", PngBuilder.Deflate([0, 0x12, 0x34, 0x12, 0x35])).End().Build();
        PixelBuffer pixels = PngReader.Read(file);
        pixels.Format.Should().Be(PixelFormat.Rgba32);
        Fixtures.Tight(pixels).Should().Equal(0x12, 0x12, 0x12, 0, 0x12, 0x12, 0x12, 255);
        Fixtures.Tight(PngReader.ReadLuminance(file)).Should().Equal(255, 0x12);
    }

    [Fact]
    public void ReducesSixteenBitSamplesWithRounding()
    {
        // round(v × 255 / 65535): 0x0080 → 0 (0.498), 0x0081 → 1 (0.502), 0xFFFF → 255.
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(3, 1, 16, 0))
            .Chunk("IDAT", PngBuilder.Deflate([0, 0x00, 0x80, 0x00, 0x81, 0xFF, 0xFF])).End().Build();
        Fixtures.Tight(PngReader.Read(file)).Should().Equal(0, 1, 255);
    }

    [Fact]
    public void CompositesAlphaOverWhiteForLuminance()
    {
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(3, 1, 8, 4))
            .Chunk("IDAT", PngBuilder.Deflate([0, 0, 0, 0, 128, 0, 255])).End().Build();
        Fixtures.Tight(PngReader.ReadLuminance(file)).Should().Equal(255, 127, 0);
        Fixtures.Tight(PngReader.Read(file)).Should().Equal(0, 0, 0, 0, 0, 0, 0, 128, 0, 0, 0, 255);
    }

    [Fact]
    public void AppliesTheSizeLimitsBeforeDecoding()
    {
        byte[] wide = new PngBuilder().Chunk("IHDR", PngBuilder.Header(16_385, 1, 8, 0)).Chunk("IDAT", Grey2x2Data).End().Build();
        FluentActions.Invoking(() => PngReader.Read(wide)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWidth");
        byte[] big = new PngBuilder().Chunk("IHDR", PngBuilder.Header(10_000, 10_000, 8, 0)).Chunk("IDAT", Grey2x2Data).End().Build();
        FluentActions.Invoking(() => PngReader.ReadLuminance(big)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxPixels");
    }

    [Fact]
    public void AppliesTheWorkingMemoryLimit()
    {
        ReadLimits tight = ReadLimits.Default with { MaxWorkingBytes = 1000 };
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(40, 40, 8, 6)).Chunk("IDAT", Grey2x2Data).End().Build();
        FluentActions.Invoking(() => PngReader.Read(file, tight)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWorkingBytes");
    }

    [Fact]
    public void AppliesTheAncillaryChunkLimit()
    {
        ReadLimits tight = ReadLimits.Default with { MaxAncillaryChunkBytes = 4 };
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("tEXt", new byte[5]).Chunk("IDAT", Grey2x2Data).End().Build();
        FluentActions.Invoking(() => PngReader.Read(file, tight)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxAncillaryChunkBytes");
    }

    [Fact]
    public void ReadsExifOrientationFromEXifWithoutApplyingIt()
    {
        byte[] exif = [(byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 3, 0, 0, 0, 0, 0, 0];
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(2, 2, 8, 0)).Chunk("eXIf", exif).Chunk("IDAT", Grey2x2Data).End().Build();
        ImageInfo info = ImageReader.ReadInfo(file);
        info.Should().Be(new ImageInfo(ImageFileFormat.Png, 2, 2, 3, ExifStatus.Ok));
        Fixtures.Tight(PngReader.Read(file)).Should().Equal(10, 20, 30, 40);
    }

    [Fact]
    public void ReadInfoStopsAtTheFirstIdat()
    {
        // Everything after the first IDAT is garbage; ReadInfo must not look at it.
        byte[] head = new PngBuilder().Chunk("IHDR", PngBuilder.Header(7, 5, 8, 2)).Chunk("IDAT", Grey2x2Data).Raw(1, 2, 3).Build();
        ImageReader.ReadInfo(head).Should().Be(new ImageInfo(ImageFileFormat.Png, 7, 5, 1, ExifStatus.None));
    }

    [Fact]
    public void HonoursCancellation()
    {
        using System.Threading.CancellationTokenSource cancel = new();
        cancel.Cancel();
        byte[] file = PngBuilder.Grey2x2().End().Build();
        FluentActions.Invoking(() => PngReader.Read(file, null, cancel.Token)).Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void RejectsOtherFormats() =>
        FluentActions.Invoking(() => ImageReader.Read([1, 2, 3])).Should().Throw<ImageDecodingException>().Which.Reason.Should().Be(ImageDecodingFailure.UnsupportedFormat);

    private static byte[] WithHeader(byte[] zlib, byte cmf, byte flg)
    {
        byte[] copy = (byte[])zlib.Clone();
        copy[0] = cmf;
        copy[1] = flg;
        return copy;
    }
}
