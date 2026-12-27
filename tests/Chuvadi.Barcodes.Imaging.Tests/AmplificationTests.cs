using System;
using System.IO;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>
/// Owner review A1-1 (Rule 5 line T4-A1): a tiny file that declares a huge image is refused as
/// <c>Truncated</c> before any large allocation. Bar: under 1 MB allocated per call (the
/// owner's probes allocated 34–137 MB before this check).
/// </summary>
public sealed class AmplificationTests
{
    private const long Bar = 1024 * 1024;

    [Fact]
    public void TinyPngDeclaringALargeImage()
    {
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(6000, 6000, 8, 6))
            .Chunk("IDAT", PngBuilder.Deflate(new byte[] { 0, 1, 2, 3, 4 })).End().Build();
        file.Length.Should().BeLessThan(100);
        Measure(() => PngReader.Read(file)).Should().BeLessThan(Bar);
        Measure(() => PngReader.ReadLuminance(file)).Should().BeLessThan(Bar);
    }

    [Fact]
    public void ValidHighlyCompressedPngIsStillRead()
    {
        // 2,000 × 2,000 grey, all zero: compresses about 1000:1, which the bound must allow.
        byte[] raw = new byte[2000 * 2001];
        byte[] file = new PngBuilder().Chunk("IHDR", PngBuilder.Header(2000, 2000, 8, 0)).Chunk("IDAT", PngBuilder.Deflate(raw)).End().Build();
        PngReader.ReadLuminance(file).Width.Should().Be(2000);
    }

    [Theory]
    [InlineData("progressive-420", true)]
    [InlineData("baseline-420", false)]
    [InlineData("baseline-420", true)]
    [InlineData("noninterleaved", false)]
    public void TinyJpegDeclaringALargeImage(string name, bool cutAfterScanHeader)
    {
        JpegSegments s = JpegSegments.Parse(File.ReadAllBytes(Path.Combine(Fixtures.Jpeg, name + ".jpg")));
        s.Edit(s.Parts.Find(p => p.Marker is 0xC0 or 0xC2).Marker, f =>
        {
            f[5] = 0x17;
            f[6] = 0x70;
            f[7] = 0x17;
            f[8] = 0x70;
        });
        byte[] file = s.Build();
        if (cutAfterScanHeader)
        {
            int sos = s.IndexOf(0xDA);
            int start = 0;
            for (int i = 0; i < sos; i++)
            {
                start += s.Parts[i].Bytes.Length;
            }

            byte[] header = s.Parts[sos].Bytes;
            int headerLength = 2 + ((header[2] << 8) | header[3]);
            file = file[..(start + headerLength + 4)];
        }

        Measure(() => JpegReader.Read(file)).Should().BeLessThan(Bar);
        Measure(() => JpegReader.ReadLuminance(file)).Should().BeLessThan(Bar);
    }

    private static long Measure(Func<object> read)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        ImageDecodingException error = FluentActions.Invoking(read).Should().Throw<ImageDecodingException>().Which;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        error.Reason.Should().Be(ImageDecodingFailure.Truncated);
        return allocated;
    }
}
