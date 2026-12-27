using System.IO;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>
/// Rule 5 T5-16 (D-918): a JPEG with data after its EOI is decoded, the trailing bytes are ignored,
/// and the result carries a warning with their offset, count and kind. The trailers below are built
/// from the structure seen on real phone photos (a second, embedded JPEG; a vendor block ending in
/// "SEFT"), around our own corpus file; no photo bytes are used.
/// </summary>
public sealed class JpegTrailingDataTests
{
    private static byte[] Baseline => File.ReadAllBytes(Path.Combine(Fixtures.Jpeg, "baseline-420.jpg"));

    private static byte[] VendorBlock(int filler)
    {
        byte[] body = [.. Enumerable.Range(0, filler).Select(i => (byte)(i * 37))];
        return [.. body, .. Encoding.ASCII.GetBytes("SEFH"), 1, 0, 0, 0, 2, 0, 0, 0, .. Encoding.ASCII.GetBytes("SEFT")];
    }

    public static TheoryData<string, byte[], ImageTrailerContent> Trailers()
    {
        byte[] b = Baseline;
        return new()
        {
            { "one zero byte", [0], ImageTrailerContent.Unknown },
            { "zero padding", new byte[64], ImageTrailerContent.Unknown },
            { "an embedded JPEG", b, ImageTrailerContent.EmbeddedJpeg },
            { "a vendor block ending in SEFT", VendorBlock(40), ImageTrailerContent.VendorTrailer },
            { "an embedded JPEG, then a vendor block ending in SEFT", [.. b, .. VendorBlock(200)], ImageTrailerContent.EmbeddedJpeg | ImageTrailerContent.VendorTrailer },
        };
    }

    [Theory]
    [MemberData(nameof(Trailers))]
    public void TrailingDataIsIgnoredWithAWarning(string name, byte[] trailer, ImageTrailerContent content)
    {
        System.ArgumentNullException.ThrowIfNull(trailer);
        byte[] plain = Baseline;
        byte[] file = [.. plain, .. trailer];

        LuminanceImage expected = JpegReader.ReadLuminance(plain);
        foreach (LuminanceImage image in new[] { JpegReader.ReadLuminance(file), ImageReader.ReadLuminance(file) })
        {
            image.Pixels.ToArray().Should().Equal(expected.Pixels.ToArray(), name);
            Check(image.Warnings, plain.Length, trailer.Length, content);
        }

        PixelBuffer expectedPixels = JpegReader.Read(plain);
        foreach (PixelBuffer pixels in new[] { JpegReader.Read(file), ImageReader.Read(file) })
        {
            pixels.Pixels.ToArray().Should().Equal(expectedPixels.Pixels.ToArray(), name);
            Check(pixels.Warnings, plain.Length, trailer.Length, content);

            // Converting keeps the warning: nothing is dropped on the way to the reader.
            Check(LuminanceImage.FromPixels(pixels).Warnings, plain.Length, trailer.Length, content);
        }
    }

    [Fact]
    public void AFileWithoutTrailingDataHasNoWarnings()
    {
        byte[] plain = Baseline;
        JpegReader.ReadLuminance(plain).Warnings.Should().BeEmpty();
        JpegReader.Read(plain).Warnings.Should().BeEmpty();
        LuminanceImage.FromPixels(JpegReader.Read(plain)).Warnings.Should().BeEmpty();
    }

    [Fact]
    public void ImagesMadeByTheCallerHaveNoWarnings()
    {
        LuminanceImage.FromGray8(new byte[4], 2, 2, 2).Warnings.Should().BeEmpty();
    }

    private static void Check(System.Collections.Generic.IReadOnlyList<ImageDecodeWarning> warnings, int offset, int length, ImageTrailerContent content)
    {
        warnings.Should().ContainSingle();
        ImageDecodeWarning w = warnings[0];
        w.Kind.Should().Be(ImageDecodeWarningKind.TrailingDataIgnored);
        w.Offset.Should().Be(offset);
        w.Length.Should().Be(length);
        w.Trailer.Should().Be(content);
        w.Message.Should().Contain(length.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
