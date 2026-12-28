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

        failures += Check("Data Matrix, worked example", DataMatrixEncoder.Encode("123456").Matrix.ToString() == DataMatrixExample);
        DataMatrixSymbol gs1 = DataMatrixEncoder.Encode("10ABCDEFGHIJKL\u001D2112", new DataMatrixEncodeOptions { Fnc1 = DataMatrixFnc1Mode.Gs1, Shape = DataMatrixShape.Rectangle });
        failures += Check("Data Matrix, rectangle with GS1", !gs1.Size.IsSquare && DataMatrixEncoder.Encode(gs1.Segments, new DataMatrixEncodeOptions { Fnc1 = DataMatrixFnc1Mode.Gs1, Size = gs1.Size }).Matrix.Equals(gs1.Matrix));
        failures += Check("Data Matrix, UTF-8 with ECI, PNG", PngRenderer.Render(DataMatrixEncoder.Encode("தமிழ்")).Length > 0);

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

    // "123456" in a 10 x 10 symbol, from the GS1 DataMatrix Guideline 2.4.0, A.7 (there is no Data Matrix reader to round-trip with).
    private const string DataMatrixExample = "1010101010\n1100101101\n1100000100\n1100011101\n1100001000\n1000001111\n1110110000\n1111011001\n1001110100\n1111111111";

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
