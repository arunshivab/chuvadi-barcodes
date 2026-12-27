using System;
using System.IO;
using System.Linq;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>Rule 5 B-64a, B-65, B-66, B-70, B-70a, L-11: structural edits of corpus files, one rule each.</summary>
public sealed class JpegStructureTests
{
    private static byte[] Load(string name) => File.ReadAllBytes(Path.Combine(Fixtures.Jpeg, name + ".jpg"));

    private static byte[] Baseline => Load("baseline-420");

    private static byte[] Edited(string name, Func<JpegSegments, JpegSegments> edit) => edit(JpegSegments.Parse(Load(name))).Build();

    public static TheoryData<string, byte[], ImageDecodingFailure> Broken()
    {
        byte[] b = Baseline;
        int scanEnd = JpegSegments.Parse(b).Parts.TakeWhile(p => p.Marker != 0xD9).Sum(p => p.Bytes.Length);
        return new()
        {
            { "cut inside the scan", b[..(scanEnd - 40)], ImageDecodingFailure.Truncated },
            { "no EOI", b[..^2], ImageDecodingFailure.Truncated },
            { "SOI again", Edited("baseline-420", s => s.Insert(2, [0xFF, 0xD8])), ImageDecodingFailure.BadStructure },
            { "second SOF", Edited("baseline-420", s => s.Insert(s.IndexOf(0xC0) + 1, s.Parts[s.IndexOf(0xC0)].Bytes)), ImageDecodingFailure.BadStructure },
            { "SOS before SOF", Edited("baseline-420", s => s.Insert(s.IndexOf(0xC0), s.Parts[s.IndexOf(0xDA)].Bytes)), ImageDecodingFailure.BadStructure },
            { "EOI before scan", Edited("baseline-420", s => s.Insert(s.IndexOf(0xDA), [0xFF, 0xD9])), ImageDecodingFailure.BadStructure },
            { "repeated component id", Edited("baseline-420", s => s.Edit(0xC0, f => f[13] = f[10])), ImageDecodingFailure.BadStructure },
            { "sampling factor 5", Edited("baseline-420", s => s.Edit(0xC0, f => f[11] = 0x51)), ImageDecodingFailure.BadStructure },
            { "MCU of 18 blocks", Edited("baseline-420", s => s.Edit(0xC0, f => f[11] = 0x44)), ImageDecodingFailure.BadStructure },
            { "4 quantisation tables over", Edited("baseline-420", s => s.Edit(0xC0, f => f[12] = 4)), ImageDecodingFailure.BadStructure },
            { "DQT destination 4", Edited("baseline-420", s => s.Edit(0xDB, f => f[4] = 0x04)), ImageDecodingFailure.BadStructure },
            { "DQT precision 2", Edited("baseline-420", s => s.Edit(0xDB, f => f[4] = 0x20)), ImageDecodingFailure.BadStructure },
            { "DQT entry 0", Edited("baseline-420", s => s.Edit(0xDB, f => f[5] = 0)), ImageDecodingFailure.BadStructure },
            { "DHT class 2", Edited("baseline-420", s => s.Edit(0xC4, f => f[4] = 0x20)), ImageDecodingFailure.BadHuffmanTable },
            { "DHT over-subscribed", Edited("baseline-420", s => s.Replace(s.IndexOf(0xC4), OverSubscribedDht())), ImageDecodingFailure.BadHuffmanTable },
            { "DHT count past segment", Edited("baseline-420", s => s.Edit(0xC4, f => f[20] = 200)), ImageDecodingFailure.BadHuffmanTable },
            { "scan names unknown component", Edited("baseline-420", s => s.Edit(0xDA, f => f[5] = 99)), ImageDecodingFailure.BadStructure },
            { "scan uses undefined table", Edited("baseline-420", s => s.Edit(0xDA, f => f[6] = 0x33)), ImageDecodingFailure.BadHuffmanTable },
            { "baseline scan with Ss 1", Edited("baseline-420", s => s.Edit(0xDA, f => f[5 + (2 * f[4])] = 1)), ImageDecodingFailure.BadStructure },
            { "restart out of sequence", RestartsSwapped(), ImageDecodingFailure.CorruptCompressedData },
            { "segment length 1", Edited("baseline-420", s => s.Edit(0xDB, f => f[3] = 1)), ImageDecodingFailure.BadStructure },
            { "unknown marker", Edited("baseline-420", s => s.Insert(2, [0xFF, 0x02, 0, 2])), ImageDecodingFailure.BadStructure },
            { "12-bit precision", Edited("baseline-420", s => s.Edit(0xC0, f => f[4] = 12)), ImageDecodingFailure.UnsupportedFeature },
            { "lossless SOF3", Edited("baseline-420", s => s.Edit(0xC0, f => f[1] = 0xC3)), ImageDecodingFailure.UnsupportedFeature },
            { "hierarchical SOF5", Edited("baseline-420", s => s.Edit(0xC0, f => f[1] = 0xC5)), ImageDecodingFailure.UnsupportedFeature },
            { "arithmetic DAC", Edited("baseline-420", s => s.Insert(2, [0xFF, 0xCC, 0, 4, 0, 0x10])), ImageDecodingFailure.UnsupportedFeature },
            { "DNL height 0", Edited("dnl-baseline", s => s.Edit(0xDC, f => f[5] = f[4] = 0)), ImageDecodingFailure.BadStructure },
            { "height 0 and no DNL", Edited("baseline-420", s => s.Edit(0xC0, f => f[5] = f[6] = 0)), ImageDecodingFailure.BadStructure },
            { "width 0", Edited("baseline-420", s => s.Edit(0xC0, f => f[7] = f[8] = 0)), ImageDecodingFailure.BadStructure },
            { "no SOI", b[2..], ImageDecodingFailure.BadSignature },
        };
    }

    [Theory]
    [MemberData(nameof(Broken))]
    public void RejectsEachBrokenRule(string why, byte[] file, ImageDecodingFailure reason)
    {
        _ = why;
        FluentActions.Invoking(() => JpegReader.Read(file)).Should().Throw<ImageDecodingException>().Which.Reason.Should().Be(reason);
        FluentActions.Invoking(() => JpegReader.ReadLuminance(file)).Should().Throw<ImageDecodingException>().Which.Reason.Should().Be(reason);
    }

    [Fact]
    public void SkipsFillBytesBeforeMarkers()
    {
        JpegSegments s = JpegSegments.Parse(Baseline);
        int i = s.IndexOf(0xDB);
        byte[] filled = [0xFF, 0xFF, 0xFF, .. s.Parts[i].Bytes];
        Fixtures.Tight(JpegReader.Read(s.Replace(i, filled).Build())).Should().Equal(Fixtures.Tight(JpegReader.Read(Baseline)));
    }

    [Fact]
    public void SkipsApplicationAndCommentSegmentsBetweenScans()
    {
        byte[] file = Edited("progressive-420", s => s.Insert(s.IndexOf(0xDA, 2), [0xFF, 0xFE, 0, 5, 1, 2, 3]).Insert(s.IndexOf(0xDA, 4), [0xFF, 0xE5, 0, 3, 9]));
        Fixtures.Tight(JpegReader.Read(file)).Should().Equal(Fixtures.Tight(JpegReader.Read(Load("progressive-420"))));
    }

    [Fact]
    public void AcceptsDriZeroAndAChangedIntervalBetweenScans()
    {
        // DRI 0 before the only scan of a file without restarts: restarts stay off.
        byte[] off = Edited("baseline-420", s => s.Insert(s.IndexOf(0xDA), [0xFF, 0xDD, 0, 4, 0, 0]));
        Fixtures.Tight(JpegReader.Read(off)).Should().Equal(Fixtures.Tight(JpegReader.Read(Baseline)));

        // A progressive file with restarts every 2 MCUs: a DRI 2 repeated before each scan is harmless.
        JpegSegments p = JpegSegments.Parse(Load("progressive-restart"));
        int scans = p.Parts.Count(x => x.Marker == 0xDA);
        for (int k = scans - 1; k >= 1; k--)
        {
            p.Insert(p.IndexOf(0xDA, k), [0xFF, 0xDD, 0, 4, 0, 2]);
        }

        Fixtures.Tight(JpegReader.Read(p.Build())).Should().Equal(Fixtures.Tight(JpegReader.Read(Load("progressive-restart"))));
    }

    [Fact]
    public void ReadsTwoComponentImagesFromTheFirstComponent()
    {
        // The non-interleaved file minus component 3 (its SOF entry and its scan) is a valid 2-component image.
        JpegSegments s = JpegSegments.Parse(Load("noninterleaved"));
        s.Edit(0xC0, f =>
        {
            f[3] -= 3;
            f[9] = 2;
        });
        int sof = s.IndexOf(0xC0);
        byte[] frame = s.Parts[sof].Bytes;
        s.Replace(sof, frame[..^3]);
        s.Remove(s.IndexOf(0xDA, 2));
        byte[] file = s.Build();
        PixelBuffer pixels = JpegReader.Read(file);
        pixels.Format.Should().Be(PixelFormat.Gray8);
        byte[] y = Fixtures.Tight(JpegReader.ReadLuminance(Load("noninterleaved")));
        Fixtures.Tight(pixels).Should().Equal(y);
        Fixtures.Tight(JpegReader.ReadLuminance(file)).Should().Equal(y);
    }

    [Fact]
    public void ReadsTheHeader()
    {
        JpegReader.ReadInfo(Baseline).Should().Be(new ImageInfo(ImageFileFormat.Jpeg, 61, 45, 1, ExifStatus.None));
        ImageReader.ReadInfo(Load("dnl-baseline")).Height.Should().Be(0, "the height arrives in DNL");
        JpegReader.Read(Load("dnl-baseline")).Height.Should().Be(45);
    }

    [Theory]
    [InlineData("exif-6-le", 6)]
    [InlineData("exif-8-be", 8)]
    public void ReportsExifOrientationWithoutApplyingIt(string name, int orientation)
    {
        byte[] file = Load(name);
        ImageReader.ReadInfo(file).Should().Be(new ImageInfo(ImageFileFormat.Jpeg, 61, 45, orientation, ExifStatus.Ok));
        Fixtures.Tight(JpegReader.Read(file)).Should().Equal(Fixtures.Tight(JpegReader.Read(Baseline)));
    }

    public static TheoryData<string, byte[]> HostileExif() => new()
    {
        { "bad byte order", Tiff(t => t[0] = (byte)'X') },
        { "bad magic", Tiff(t => t[3] = 43) },
        { "IFD offset outside", Tiff(t => t[7] = 200) },
        { "entry count too big", Tiff(t => t[9] = 50) },
        { "orientation as LONG", Tiff(t => t[13] = 4) },
        { "orientation count 2", Tiff(t => t[17] = 2) },
        { "orientation 9", Tiff(t => t[18] = 9) },
        { "orientation 0", Tiff(t => t[18] = 0) },
        { "orientation high byte set", Tiff(t => t[19] = 1) },
        { "header cut short", [(byte)'I', (byte)'I', 42] },
        { "empty", [] },
    };

    [Theory]
    [MemberData(nameof(HostileExif))]
    public void TreatsBadExifAsMalformedButReadsTheImage(string why, byte[] tiff)
    {
        _ = why;
        byte[] file = Edited("baseline-420", s => s.Insert(1, App1(tiff)));
        ImageReader.ReadInfo(file).Should().Be(new ImageInfo(ImageFileFormat.Jpeg, 61, 45, 1, ExifStatus.Malformed));
        Fixtures.Tight(JpegReader.Read(file)).Should().Equal(Fixtures.Tight(JpegReader.Read(Baseline)));
    }

    [Fact]
    public void SurvivesAnExifIfdLoop()
    {
        // IFD0 has no orientation and its next-IFD pointer points back at itself.
        byte[] tiff = [(byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0, 1, 0, 0x1A, 0x01, 5, 0, 1, 0, 0, 0, 0, 0, 0, 0, 8, 0, 0, 0];
        byte[] file = Edited("baseline-420", s => s.Insert(1, App1(tiff)));
        ImageReader.ReadInfo(file).Should().Be(new ImageInfo(ImageFileFormat.Jpeg, 61, 45, 1, ExifStatus.Malformed));
    }

    [Fact]
    public void AppliesTheSizeLimitsFromTheFrameHeader()
    {
        byte[] wide = Edited("baseline-420", s => s.Edit(0xC0, f =>
        {
            f[7] = 0x40;
            f[8] = 0x01;
        }));
        FluentActions.Invoking(() => JpegReader.ReadLuminance(wide)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWidth");
        ReadLimits small = ReadLimits.Default with { MaxPixels = 1000 };
        FluentActions.Invoking(() => JpegReader.Read(Load("dnl-baseline"), small)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxPixels");
    }

    [Fact]
    public void AppliesTheWorkingMemoryLimitBeforeAllocating()
    {
        ReadLimits tight = ReadLimits.Default with { MaxWorkingBytes = 5000 };
        FluentActions.Invoking(() => JpegReader.Read(Baseline, tight)).Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxWorkingBytes");
    }

    [Fact]
    public void HonoursCancellation()
    {
        using System.Threading.CancellationTokenSource cancel = new();
        cancel.Cancel();
        FluentActions.Invoking(() => JpegReader.Read(Baseline, null, cancel.Token)).Should().Throw<OperationCanceledException>();
    }

    private static byte[] OverSubscribedDht()
    {
        // Class 0, id 0: three codes of length 1 cannot exist.
        byte[] counts = new byte[16];
        counts[0] = 3;
        return [0xFF, 0xC4, 0, 2 + 1 + 16 + 3, 0x00, .. counts, 1, 2, 3];
    }

    private static byte[] RestartsSwapped()
    {
        byte[] file = Load("restart-1mcu-grey");
        int first = -1;
        for (int i = 0; i + 1 < file.Length; i++)
        {
            if (file[i] == 0xFF && file[i + 1] == 0xD0)
            {
                first = i;
                break;
            }
        }

        file[first + 1] = 0xD1;
        return file;
    }

    // Little-endian TIFF: header, IFD0 with one SHORT Orientation entry (value 6), next IFD 0.
    private static byte[] Tiff(Action<byte[]> edit)
    {
        byte[] t = [(byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0];
        edit(t);
        return t;
    }

    private static byte[] App1(byte[] tiff)
    {
        int length = 2 + 6 + tiff.Length;
        return [0xFF, 0xE1, (byte)(length >> 8), (byte)length, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0, .. tiff];
    }
}
