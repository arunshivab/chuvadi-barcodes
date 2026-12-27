using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Decoders;
using FluentAssertions;
using Xunit;
using ZXing;
using ZXing.Common;

namespace Chuvadi.Barcodes.Conformance.Tests.Camera;

/// <summary>
/// The camera benchmark (T5; Rule 5 §5 and Q-19), driven by <c>tools/bench_camera.py</c>:
/// <list type="number">
/// <item><c>CHUVADI_CORPUS_OUT=dir</c>: <see cref="WriteCorpus"/> writes every case as a PGM file plus <c>manifest.tsv</c>.</item>
/// <item>The script applies JPEG to the "jpeg" condition with Pillow and runs zxing-cpp.</item>
/// <item><c>CHUVADI_BENCH_DIR=dir</c>: <see cref="RunReaders"/> runs our reader and ZXing.Net on the same files and writes <c>dotnet.tsv</c>.</item>
/// </list>
/// Without those variables each test checks a small sample instead, so the code stays exercised in CI.
/// </summary>
public sealed class CameraBenchmark
{
    [Fact]
    public void WriteCorpus()
    {
        string? output = Environment.GetEnvironmentVariable("CHUVADI_CORPUS_OUT");
        List<CameraCase> cases = output is not null
            ? [.. CameraCorpus.Cases()]
            : [.. from family in new[] { "qr", "microqr" } from condition in CameraCorpus.Conditions from level in new[] { 0, 7 } select CameraCorpus.Describe(family, condition, level, 1)];
        StringBuilder manifest = new("# file\tfamily\tcondition\tlevel\tindex\tversion\tecl\ttext_hex\n");
        foreach (CameraCase c in cases)
        {
            LuminanceImage image = CameraCorpus.Render(c);
            string name = string.Create(CultureInfo.InvariantCulture, $"{c.Family}-{c.Condition}-{c.Level}-{c.Index:D3}.pgm");
            if (output is not null)
            {
                Directory.CreateDirectory(output);
                WritePgm(Path.Combine(output, name), image);
            }

            manifest.Append(string.Join('\t', name, c.Family, c.Condition, c.Level, c.Index, c.Version, c.Ecl, Convert.ToHexStringLower(Encoding.ASCII.GetBytes(c.Text)))).Append('\n');
        }

        if (output is not null)
        {
            File.WriteAllText(Path.Combine(output, "manifest.tsv"), manifest.ToString());
        }
        else
        {
            cases.Should().NotBeEmpty();
        }
    }

    [Fact]
    public void RunReaders()
    {
        string? dir = Environment.GetEnvironmentVariable("CHUVADI_BENCH_DIR");
        if (dir is null)
        {
            // CI sample: a clean-ish case of each family reads with both readers.
            foreach (CameraCase c in new[] { CameraCorpus.Describe("qr", "rotation", 0, 3), CameraCorpus.Describe("microqr", "rotation", 0, 3) })
            {
                LuminanceImage image = CameraCorpus.Render(c);
                (bool ours, _) = ReadOurs(image, c.Text);
                ours.Should().BeTrue();
                if (c.Family == "qr")
                {
                    ReadZxing(image, c.Text).Should().BeTrue();
                }
            }

            return;
        }

        StringBuilder results = new("# file\tours\tours_ms\tzxing_net\tzxing_net_ms\twrong_ours\n");
        foreach (string line in File.ReadAllLines(Path.Combine(dir, "manifest.tsv")).Where(l => l.Length > 0 && l[0] != '#'))
        {
            string[] f = line.Split('\t');
            string text = Encoding.ASCII.GetString(Convert.FromHexString(f[7]));
            LuminanceImage image = ReadPgm(Path.Combine(dir, f[0]));
            Stopwatch watch = Stopwatch.StartNew();
            (bool ours, bool wrong) = ReadOurs(image, text);
            double oursMs = watch.Elapsed.TotalMilliseconds;
            bool zxing = false;
            double zxingMs = 0;
            if (f[1] == "qr")
            {
                watch.Restart();
                zxing = ReadZxing(image, text);
                zxingMs = watch.Elapsed.TotalMilliseconds;
            }

            results.Append(string.Create(CultureInfo.InvariantCulture, $"{f[0]}\t{(ours ? 1 : 0)}\t{oursMs:F1}\t{(f[1] == "qr" ? (zxing ? "1" : "0") : "-")}\t{zxingMs:F1}\t{(wrong ? 1 : 0)}\n"));
        }

        File.WriteAllText(Path.Combine(dir, "dotnet.tsv"), results.ToString());
    }

    /// <summary>Our reader at its defaults (Normal effort). A result whose bytes differ from the expected text is a wrong read.</summary>
    private static (bool Read, bool Wrong) ReadOurs(LuminanceImage image, string text)
    {
        byte[] expected = Encoding.ASCII.GetBytes(text);
        bool read = false;
        bool wrong = false;
        foreach (BarcodeResult r in BarcodeReader.Read(image))
        {
            if (r.Bytes.Span.SequenceEqual(expected))
            {
                read = true;
            }
            else
            {
                wrong = true;
            }
        }

        return (read, wrong);
    }

    /// <summary>ZXing.Net 0.16.11, black box, at its strongest settings (TryHarder, QR only).</summary>
    private static bool ReadZxing(LuminanceImage image, string text)
    {
        byte[] gray = new byte[image.Width * image.Height];
        for (int y = 0; y < image.Height; y++)
        {
            image.Pixels.Span.Slice(y * image.Stride, image.Width).CopyTo(gray.AsSpan(y * image.Width));
        }

        BarcodeReaderGeneric reader = new()
        {
            Options = new DecodingOptions { TryHarder = true, PossibleFormats = [ZXing.BarcodeFormat.QR_CODE] },
        };
        Result? result = reader.Decode(new RGBLuminanceSource(gray, image.Width, image.Height, RGBLuminanceSource.BitmapFormat.Gray8));
        return result?.Text == text;
    }

    private static void WritePgm(string path, LuminanceImage image)
    {
        using FileStream file = File.Create(path);
        byte[] header = Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"P5\n{image.Width} {image.Height}\n255\n"));
        file.Write(header);
        for (int y = 0; y < image.Height; y++)
        {
            file.Write(image.Pixels.Span.Slice(y * image.Stride, image.Width));
        }
    }

    private static LuminanceImage ReadPgm(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        int position = 0;
        string[] fields = new string[4];
        for (int k = 0; k < 4; k++)
        {
            while (char.IsWhiteSpace((char)data[position]))
            {
                position++;
            }

            int start = position;
            while (!char.IsWhiteSpace((char)data[position]))
            {
                position++;
            }

            fields[k] = Encoding.ASCII.GetString(data, start, position - start);
        }

        position++;
        int width = int.Parse(fields[1], CultureInfo.InvariantCulture);
        int height = int.Parse(fields[2], CultureInfo.InvariantCulture);
        return LuminanceImage.FromGray8(data.AsMemory(position, width * height), width, height, width);
    }
}
