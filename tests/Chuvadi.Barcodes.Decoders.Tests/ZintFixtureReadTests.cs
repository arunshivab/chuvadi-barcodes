using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Chuvadi.Barcodes.Decoders.QrFamily;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Every QR matrix Zint made (black box, committed fixtures) decodes to the data Zint was given.</summary>
public sealed class ZintFixtureReadTests
{
    private static string Root => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Zint");

    public static TheoryData<string> QrFixtures()
    {
        TheoryData<string> data = [];
        foreach (string folder in new[] { "qr", "qr-capacity", "qr-eci", "qr-gs1", "qr-mixed", "qr-sa" })
        {
            string dir = Path.Combine(Root, folder);
            if (!Directory.Exists(dir))
            {
                continue;
            }

            foreach (string path in Directory.GetFiles(dir, "*.txt").Order(StringComparer.Ordinal))
            {
                if (File.ReadAllText(path).Contains("\nmatrix:", StringComparison.Ordinal))
                {
                    data.Add(Path.GetRelativePath(Root, path).Replace('\\', '/'));
                }
            }
        }

        return data;
    }

    public static TheoryData<string> MicroQrFixtures()
    {
        TheoryData<string> data = [];
        foreach (string folder in new[] { "microqr", "microqr-capacity", "microqr-mixed" })
        {
            string dir = Path.Combine(Root, folder);
            foreach (string path in Directory.GetFiles(dir, "*.txt").Order(StringComparer.Ordinal))
            {
                if (File.ReadAllText(path).Contains("\nmatrix:", StringComparison.Ordinal))
                {
                    data.Add(Path.GetRelativePath(Root, path).Replace('\\', '/'));
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(MicroQrFixtures))]
    public void DecodesMicroQrToZintsInput(string fixture)
    {
        (Dictionary<string, string> fields, ModuleSamples samples) = Load(fixture);
        SymbolContent content = MicroQrSymbolDecoder.Decode(samples, DefaultTextEncoding.Latin1, CancellationToken.None)
            ?? throw new InvalidOperationException("No result for " + fixture);
        byte[] expected = Convert.FromHexString(fields["data-hex"]);
        if (!content.Bytes.SequenceEqual(expected))
        {
            content.Text.Should().Be(System.Text.Encoding.UTF8.GetString(expected));
        }

        if (fields.TryGetValue("mask", out string? mask) && mask != "auto")
        {
            content.Mask.ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be(mask);
        }

        content.CorrectedCodewords.Should().Be(0);
    }

    [Theory]
    [MemberData(nameof(QrFixtures))]
    public void DecodesToZintsInput(string fixture)
    {
        (Dictionary<string, string> fields, ModuleSamples samples) = Load(fixture);
        SymbolContent content = QrSymbolDecoder.Decode(samples, DefaultTextEncoding.Latin1, CancellationToken.None)
            ?? throw new InvalidOperationException("No result for " + fixture);
        byte[] expected = Convert.FromHexString(fields.TryGetValue("input-hex", out string? input) ? input : fields["data-hex"]);
        if (fields.ContainsKey("gs1"))
        {
            content.Fnc1.Should().Be(QrFnc1Mode.Gs1);
            content.Bytes.Should().Equal(expected);
        }
        else if (!content.Bytes.SequenceEqual(expected))
        {
            // data-hex is the UTF-8 input; the symbol holds it in another character set
            // (Shift JIS for Kanji, an ECI's code page), so the text must match instead.
            content.Text.Should().Be(System.Text.Encoding.UTF8.GetString(expected));
        }

        if (fields.TryGetValue("ecc", out string? ecc))
        {
            content.QrLevel.Should().Be(Enum.Parse<QrErrorCorrectionLevel>(ecc));
        }

        if (fields.TryGetValue("mask", out string? mask) && mask != "auto")
        {
            content.Mask.ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be(mask);
        }

        if (fields.TryGetValue("eci", out string? eci))
        {
            content.FirstEci.ToString(System.Globalization.CultureInfo.InvariantCulture).Should().Be(eci);
        }

        if (fields.TryGetValue("sa-index", out string? index))
        {
            content.StructuredAppend.Should().Be(new QrStructuredAppendInfo(
                int.Parse(index, System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(fields["sa-count"], System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(fields["sa-parity"], System.Globalization.CultureInfo.InvariantCulture)));
        }

        content.CorrectedCodewords.Should().Be(0);
    }

    private static (Dictionary<string, string> Fields, ModuleSamples Samples) Load(string fixture)
    {
        string[] lines = File.ReadAllLines(Path.Combine(Root, fixture));
        Dictionary<string, string> fields = new(StringComparer.Ordinal);
        List<string> rows = [];
        bool matrix = false;
        foreach (string line in lines)
        {
            if (matrix)
            {
                if (line.Length > 0)
                {
                    rows.Add(line);
                }
            }
            else if (line == "matrix:")
            {
                matrix = true;
            }
            else if (!line.StartsWith('#') && line.Contains(':', StringComparison.Ordinal))
            {
                int colon = line.IndexOf(':', StringComparison.Ordinal);
                fields[line[..colon]] = line[(colon + 1)..].Trim();
            }
        }

        ModuleSamples samples = new(rows.Count);
        for (int r = 0; r < rows.Count; r++)
        {
            for (int c = 0; c < rows.Count; c++)
            {
                samples[r, c] = rows[r][c] == '1';
            }
        }

        return (fields, samples);
    }
}
