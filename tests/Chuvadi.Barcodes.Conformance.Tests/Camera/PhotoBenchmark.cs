using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Decoders;
using Chuvadi.Barcodes.Imaging;
using FluentAssertions;
using Xunit;
using ZXing;
using ZXing.Common;

namespace Chuvadi.Barcodes.Conformance.Tests.Camera;

/// <summary>
/// The real-photo benchmark (T5; Rule 5 §5 "Reader real photos", owner T5a review A1-1), driven by
/// <c>tools/bench_photos.py</c>. With <c>CHUVADI_PHOTO_DIR=dir</c> it reads <c>photos-manifest.tsv</c>
/// there (file, expected texts as hex, structured-append message as hex), and
/// <c>photos-known.txt</c> (every code on the sheets, one hex text per line), and writes
/// <c>photos-dotnet.tsv</c>.
/// </summary>
/// <remarks>
/// Our reader runs its whole pipeline on each file: our JPEG decoder (so a phone file that hits a
/// B-70/B-70a error is counted, Rule 5 C-7), then the reader at its defaults. ZXing.Net (TryHarder,
/// QR only, several codes per image) gets the same decoded pixels. A result counts only when its
/// bytes equal an expected text. Any other result is either another code on the sheets (a
/// neighbour in frame, or a piece of a structured-append message) or a wrong read: bytes that
/// match no code on any sheet (T6, D-982).
/// </remarks>
public sealed class PhotoBenchmark
{
    [Fact]
    public void RunReaders()
    {
        string? dir = Environment.GetEnvironmentVariable("CHUVADI_PHOTO_DIR");
        if (dir is null)
        {
            // CI sample: a sheet page read through the same scoring code.
            string sheet = Path.Combine(AppContext.BaseDirectory, "Fixtures", "PhotoSheets", "sheet-D.png");
            if (File.Exists(sheet))
            {
                Score(File.ReadAllBytes(sheet), [], []).Error.Should().BeEmpty();
            }

            return;
        }

        string knownPath = Path.Combine(dir, "photos-known.txt");
        List<byte[]> known = File.Exists(knownPath) ? [.. File.ReadAllLines(knownPath).Where(l => l.Length > 0).Select(Convert.FromHexString)] : [];
        StringBuilder results = new("# file\terror\tours_hits\tours_wrong\tours_assembled\tzxing_net_hits\tours_ms\tzxing_net_ms\tours_other\n");
        foreach (string line in File.ReadAllLines(Path.Combine(dir, "photos-manifest.tsv")).Where(l => l.Length > 0 && l[0] != '#'))
        {
            string[] f = line.Split('\t');
            List<byte[]> expected = [.. f[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Convert.FromHexString)];
            byte[]? message = f.Length > 2 && f[2].Length > 0 ? Convert.FromHexString(f[2]) : null;
            (string error, int hits, int wrong, int other, bool assembled, int zxing, double oursMs, double zxingMs) = Score(File.ReadAllBytes(Path.Combine(dir, f[0])), expected, known, message);
            results.Append(string.Create(CultureInfo.InvariantCulture, $"{f[0]}\t{error}\t{hits}\t{wrong}\t{(assembled ? 1 : 0)}\t{zxing}\t{oursMs:F1}\t{zxingMs:F1}\t{other}\n"));
        }

        File.WriteAllText(Path.Combine(dir, "photos-dotnet.tsv"), results.ToString());
    }

    /// <summary>Whether the bytes are a code on the sheets, or a piece of one (a structured-append part).</summary>
    private static bool Known(ReadOnlySpan<byte> bytes, List<byte[]> known)
    {
        foreach (byte[] k in known)
        {
            if (k.AsSpan().IndexOf(bytes) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private static (string Error, int Hits, int Wrong, int Other, bool Assembled, int Zxing, double OursMs, double ZxingMs) Score(byte[] file, List<byte[]> expected, List<byte[]> known, byte[]? message = null)
    {
        Stopwatch watch = Stopwatch.StartNew();
        LuminanceImage image;
        try
        {
            image = ImageReader.ReadLuminance(file);
        }
        catch (ImageDecodingException e)
        {
            return ("decode:" + e.Reason, 0, 0, 0, false, 0, watch.Elapsed.TotalMilliseconds, 0);
        }

        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
        double oursMs = watch.Elapsed.TotalMilliseconds;
        HashSet<int> found = [];
        int wrong = 0;
        int other = 0;
        foreach (BarcodeResult r in results)
        {
            int at = expected.FindIndex(e => r.Bytes.Span.SequenceEqual(e));
            if (at >= 0)
            {
                found.Add(at);
            }
            else if (Known(r.Bytes.Span, known))
            {
                other++;
            }
            else
            {
                wrong++;
            }
        }

        bool assembled = message is not null && QrStructuredAppendAssembler.Assemble(results).Any(m => m.Complete && m.Bytes.Span.SequenceEqual(message));
        if (message is not null && !assembled)
        {
            // A complete message that is not the expected one, nor any code on the sheets, is a wrong read.
            wrong += QrStructuredAppendAssembler.Assemble(results).Count(m => m.Complete && !Known(m.Bytes.Span, known));
        }

        watch.Restart();
        int zxing = ReadZxing(image, expected);
        return ("", found.Count, wrong, other, assembled, zxing, oursMs, watch.Elapsed.TotalMilliseconds);
    }

    /// <summary>ZXing.Net 0.16.11, black box, TryHarder, QR only; several codes per image.</summary>
    private static int ReadZxing(LuminanceImage image, List<byte[]> expected)
    {
        byte[] gray = new byte[image.Width * image.Height];
        for (int y = 0; y < image.Height; y++)
        {
            image.Pixels.Span.Slice(y * image.Stride, image.Width).CopyTo(gray.AsSpan(y * image.Width));
        }

        BarcodeReaderGeneric reader = new() { Options = new DecodingOptions { TryHarder = true, PossibleFormats = [ZXing.BarcodeFormat.QR_CODE] } };
        RGBLuminanceSource source = new(gray, image.Width, image.Height, RGBLuminanceSource.BitmapFormat.Gray8);
        Result[] results = reader.DecodeMultiple(source) ?? (reader.Decode(source) is Result one ? [one] : []);
        HashSet<int> found = [];
        foreach (Result r in results)
        {
            // Our expected texts are ASCII, so ZXing.Net's text compares exactly.
            int at = expected.FindIndex(e => Encoding.ASCII.GetString(e) == r.Text);
            if (at >= 0)
            {
                found.Add(at);
            }
        }

        return found.Count;
    }
}
