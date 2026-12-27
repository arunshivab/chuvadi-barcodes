using System.IO;
using System.Linq;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>Every PngSuite file against pypng's black-box decode plus our documented conversions (tools/gen_png_expectations.py).</summary>
public sealed class PngSuiteTests
{
    public static TheoryData<string> GoodFiles() => Names(error: false);

    public static TheoryData<string> BadFiles() => Names(error: true);

    [Theory]
    [MemberData(nameof(GoodFiles))]
    public void DecodesPixelsExactly(string name)
    {
        string[] expected = Expectation(name);
        byte[] file = File.ReadAllBytes(Path.Combine(Fixtures.PngSuite, name));
        PixelBuffer pixels = PngReader.Read(file);
        pixels.Format.ToString().Should().Be(expected[1]);
        pixels.Width.Should().Be(int.Parse(expected[2], System.Globalization.CultureInfo.InvariantCulture));
        pixels.Height.Should().Be(int.Parse(expected[3], System.Globalization.CultureInfo.InvariantCulture));
        Fixtures.Sha256(Fixtures.Tight(pixels)).Should().Be(expected[4]);
    }

    [Theory]
    [MemberData(nameof(GoodFiles))]
    public void DecodesLuminanceExactly(string name)
    {
        string[] expected = Expectation(name);
        byte[] file = File.ReadAllBytes(Path.Combine(Fixtures.PngSuite, name));
        LuminanceImage image = ImageReader.ReadLuminance(file);
        Fixtures.Sha256(Fixtures.Tight(image)).Should().Be(expected[5]);
        Fixtures.Tight(LuminanceImage.FromPixels(PngReader.Read(file))).Should().Equal(Fixtures.Tight(image), "both routes use the same conversion");
    }

    [Theory]
    [MemberData(nameof(GoodFiles))]
    public void ReadsTheHeader(string name)
    {
        string[] expected = Expectation(name);
        ImageInfo info = ImageReader.ReadInfo(File.ReadAllBytes(Path.Combine(Fixtures.PngSuite, name)));
        info.Format.Should().Be(ImageFileFormat.Png);
        info.Width.Should().Be(int.Parse(expected[2], System.Globalization.CultureInfo.InvariantCulture));
        info.Height.Should().Be(int.Parse(expected[3], System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [MemberData(nameof(BadFiles))]
    public void RejectsCorruptFiles(string name)
    {
        byte[] file = File.ReadAllBytes(Path.Combine(Fixtures.PngSuite, name));
        ImageDecodingFailure reason = name[..3] switch
        {
            "xs1" or "xs2" or "xs4" or "xs7" or "xcr" or "xlf" => ImageDecodingFailure.BadSignature,
            "xhd" or "xcs" => ImageDecodingFailure.BadChecksum,
            _ => ImageDecodingFailure.BadStructure,
        };
        FluentActions.Invoking(() => PngReader.Read(file)).Should().Throw<ImageDecodingException>().Which.Reason.Should().Be(reason);
    }

    private static string[] Expectation(string name) =>
        Fixtures.Tsv(Fixtures.Oracle("pngsuite-pypng.tsv")).Single(row => row[0] == name);

    private static TheoryData<string> Names(bool error)
    {
        TheoryData<string> data = [];
        foreach (string[] row in Fixtures.Tsv(Fixtures.Oracle("pngsuite-pypng.tsv")))
        {
            if ((row[1] == "error") == error)
            {
                data.Add(row[0]);
            }
        }

        return data;
    }
}
