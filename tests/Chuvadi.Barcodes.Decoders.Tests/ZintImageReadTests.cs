using System;
using System.IO;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Imaging;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>PNG images rendered by Zint (black box, tools/gen_zint_images.py) read through our own PNG reader and our reader.</summary>
public sealed class ZintImageReadTests
{
    private static string Root => Path.Combine(AppContext.BaseDirectory, "Fixtures", "ZintImages");

    public static TheoryData<string, string, string> Cases()
    {
        TheoryData<string, string, string> data = [];
        foreach (string line in File.ReadAllLines(Path.Combine(Root, "MANIFEST.tsv")).Where(l => l.Length > 0 && l[0] != '#'))
        {
            string[] f = line.Split('\t');
            data.Add(f[0], f[1], f[2]);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReadsZintRenders(string name, string format, string dataHex)
    {
        byte[] png = File.ReadAllBytes(Path.Combine(Root, name + ".png"));
        BarcodeResult r = BarcodeReader.Read(ImageReader.ReadLuminance(png)).Should().ContainSingle().Subject;
        r.Format.ToString().Should().Be(format);
        r.Text.Should().Be(Encoding.UTF8.GetString(Convert.FromHexString(dataHex)));
    }
}
