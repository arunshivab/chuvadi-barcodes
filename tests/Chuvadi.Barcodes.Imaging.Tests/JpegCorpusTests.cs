using System;
using System.IO;
using Chuvadi.Barcodes.Imaging.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>
/// The generated JPEG corpus (tools/gen_jpeg_fixtures.py) against djpeg / Pillow black-box output.
/// Tolerances (Rule 5 line T2-3, replacing the rev 3 test-plan row): against
/// `djpeg -dct float` (primary), Y identical (within ±1 for RGB-component files, whose luma
/// formulas differ) and RGB within ±1 with ≥ 95 % identical (colour-conversion rounding);
/// against `djpeg -dct int` (secondary), Y within ±1 with ≥ 97 % identical and RGB within ±3.
/// CMYK/YCCK: RGB identical to `djpeg -dct float`, and within ±2 of the documented formula on
/// Pillow's CMYK; luminance within ±3 of the B-69 formula on Pillow's CMYK.
/// </summary>
public sealed class JpegCorpusTests
{
    public static TheoryData<string, string> Cases()
    {
        TheoryData<string, string> data = [];
        foreach (string[] row in Fixtures.Tsv(Path.Combine(Fixtures.Jpeg, "MANIFEST.tsv")))
        {
            data.Add(row[0], row[1]);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void MatchesTheOracle(string name, string kind)
    {
        byte[] file = File.ReadAllBytes(Path.Combine(Fixtures.Jpeg, name + ".jpg"));
        if (kind == "unsupported")
        {
            FluentActions.Invoking(() => JpegReader.Read(file)).Should().Throw<ImageDecodingException>()
                .Which.Reason.Should().Be(ImageDecodingFailure.UnsupportedFeature);
            return;
        }

        if (kind == "cmyk")
        {
            CheckCmyk(name, file);
            return;
        }

        Pnm full = Pnm.Load(Path.Combine(Fixtures.Jpeg, name + ".expect.pnm"));
        Pnm fullInt = Pnm.Load(Path.Combine(Fixtures.Jpeg, name + ".int.pnm"));
        Pnm y = Pnm.Load(Path.Combine(Fixtures.Jpeg, name + ".y.pgm"));
        Pnm yInt = Pnm.Load(Path.Combine(Fixtures.Jpeg, name + ".y-int.pgm"));
        PixelBuffer pixels = ImageReader.Read(file);
        pixels.Width.Should().Be(full.Width);
        pixels.Height.Should().Be(full.Height);
        pixels.Format.Should().Be(full.Channels == 1 ? PixelFormat.Gray8 : PixelFormat.Rgb24);
        byte[] rgb = Fixtures.Tight(pixels);
        MaxDifference(rgb, full.Data).Should().BeLessThanOrEqualTo(1, "RGB within ±1 of djpeg -dct float");
        EqualShare(rgb, full.Data).Should().BeGreaterThanOrEqualTo(0.95);
        MaxDifference(rgb, fullInt.Data).Should().BeLessThanOrEqualTo(3, "RGB within ±3 of djpeg -dct int");

        byte[] luminance = Fixtures.Tight(ImageReader.ReadLuminance(file));
        if (name == "rgb-components")
        {
            MaxDifference(luminance, y.Data).Should().BeLessThanOrEqualTo(1, "luma of RGB within ±1 of djpeg");
        }
        else
        {
            luminance.Should().Equal(y.Data, "Y identical to djpeg -dct float");
        }

        MaxDifference(luminance, yInt.Data).Should().BeLessThanOrEqualTo(1, "Y within ±1 of djpeg -dct int");
        EqualShare(luminance, yInt.Data).Should().BeGreaterThanOrEqualTo(0.97);
    }

    private static void CheckCmyk(string name, byte[] file)
    {
        Pnm cmyk = Pnm.Load(Path.Combine(Fixtures.Jpeg, name + ".expect.pam"));
        int n = cmyk.Width * cmyk.Height;
        byte[] rgb = new byte[3 * n];
        byte[] lum = new byte[n];
        for (int i = 0; i < n; i++)
        {
            int c = cmyk.Data[4 * i], m = cmyk.Data[(4 * i) + 1], yy = cmyk.Data[(4 * i) + 2], k = cmyk.Data[(4 * i) + 3];
            rgb[3 * i] = (byte)((((255 - c) * (255 - k)) + 127) / 255);
            rgb[(3 * i) + 1] = (byte)((((255 - m) * (255 - k)) + 127) / 255);
            rgb[(3 * i) + 2] = (byte)((((255 - yy) * (255 - k)) + 127) / 255);
            int ink = (((299 * c) + (587 * m) + (114 * yy) + 500) / 1000) + k;
            lum[i] = (byte)(255 - Math.Min(255, ink));
        }

        PixelBuffer pixels = JpegReader.Read(file);
        pixels.Format.Should().Be(PixelFormat.Rgb24);
        Fixtures.Tight(pixels).Should().Equal(Pnm.Load(Path.Combine(Fixtures.Jpeg, name + ".expect.pnm")).Data, "identical to djpeg -dct float");
        MaxDifference(Fixtures.Tight(pixels), rgb).Should().BeLessThanOrEqualTo(2);
        MaxDifference(Fixtures.Tight(JpegReader.ReadLuminance(file)), lum).Should().BeLessThanOrEqualTo(3);
    }

    private static int MaxDifference(byte[] actual, byte[] expected)
    {
        actual.Length.Should().Be(expected.Length);
        int worst = 0;
        for (int i = 0; i < actual.Length; i++)
        {
            worst = Math.Max(worst, Math.Abs(actual[i] - expected[i]));
        }

        return worst;
    }

    private static double EqualShare(byte[] actual, byte[] expected)
    {
        int same = 0;
        for (int i = 0; i < actual.Length; i++)
        {
            same += actual[i] == expected[i] ? 1 : 0;
        }

        return (double)same / actual.Length;
    }
}
