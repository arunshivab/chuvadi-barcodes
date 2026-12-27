using System;
using System.Collections.Generic;
using System.IO;
using Chuvadi.Barcodes.Decoders;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Imaging;
using Chuvadi.Barcodes.Rendering;

namespace Chuvadi.Barcodes.AotSmoke;

/// <summary>Round trips through every library; exit code 0 when all pass. Arguments: optional JPEG files to read.</summary>
public static class Program
{
    /// <summary>Runs the smoke checks.</summary>
    /// <param name="args">JPEG files to read (optional).</param>
    /// <returns>0 when every check passes, otherwise 1.</returns>
    public static int Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        int failures = 0;
        failures += RoundTrip("QR, Latin-1", QrEncoder.Encode("SMOKE TEST 0123456789"), "SMOKE TEST 0123456789");
        failures += RoundTrip("QR, Kanji (CP932)", QrEncoder.Encode("漢字テスト", new QrEncodeOptions { CharacterSet = QrCharacterSet.ShiftJis }), "漢字テスト");
        failures += RoundTrip("QR, UTF-8 with ECI", QrEncoder.Encode("héllo €"), "héllo €");
        failures += RoundTrip("Micro QR", MicroQrEncoder.Encode("12345"), "12345");

        string svg = SvgRenderer.Render(QrEncoder.Encode("SVG"));
        failures += Check("SVG render", svg.StartsWith("<svg", StringComparison.Ordinal) || svg.StartsWith("<?xml", StringComparison.Ordinal));

        foreach (string path in args)
        {
            LuminanceImage jpeg = ImageReader.ReadLuminance(File.ReadAllBytes(path));
            failures += Check($"JPEG read {Path.GetFileName(path)} ({jpeg.Width}x{jpeg.Height})", jpeg.Width > 0 && jpeg.Height > 0);
        }

        Console.WriteLine(failures == 0 ? "smoke: all passed" : $"smoke: {failures} failed");
        return failures == 0 ? 0 : 1;
    }

    private static int RoundTrip(string name, MatrixSymbol symbol, string expected)
    {
        byte[] png = PngRenderer.Render(symbol, new PngRenderOptions { ModuleSize = 4 });
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(ImageReader.ReadLuminance(png));
        return Check(name, results.Count == 1 && results[0].Text == expected);
    }

    private static int Check(string name, bool ok)
    {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}");
        return ok ? 0 : 1;
    }
}
