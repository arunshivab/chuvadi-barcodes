using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Chuvadi.Barcodes;
using Chuvadi.Barcodes.Decoders;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Imaging;
using Chuvadi.Barcodes.Rendering;

// Command-line tool for visual checks and for the oracle scripts in tools/.
//   encode qr|microqr <text> <out.svg|out.png> [level=M] [version=N] [mask=N] [charset=Auto] [fnc1=gs1|aim:XX] [module=4]
//   encode-batch <cases.tsv> <outdir>   (tab-separated: id, format, level, charset, fnc1, data-hex(UTF-8))
//     writes <outdir>/<id>.png and prints "<id>\t<sha256 of the matrix text>" per case.
//   read <image.png|image.jpg>          prints every symbol found
//   bench <image.png|image.jpg> [runs]  times ReadLuminance, Read and both (median, p95, min; single thread)
//   bench-synthetic [runs]              times Read on a 4000 x 3000 synthetic image (no file needed)
if (args.Length == 2 && args[0] == "read")
{
    byte[] file = Load(args[1]);
    ImageInfo info = ImageReader.ReadInfo(file);
    Console.WriteLine($"{info.Format} {info.Width}x{info.Height} EXIF orientation {info.ExifOrientation} ({info.ExifStatus})");
    LuminanceImage image = ImageReader.ReadLuminance(file);
    foreach (ImageDecodeWarning w in image.Warnings)
    {
        Console.WriteLine($"warning: {w.Message}");
    }

    IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
    foreach (BarcodeResult r in results)
    {
        Console.WriteLine($"{r.Format} v{r.Qr!.Version} {r.Qr!.QrLevel?.ToString() ?? r.Qr!.MicroQrLevel?.ToString()} mask {r.Qr!.Mask} at ({r.Corners[0].X:F1}, {r.Corners[0].Y:F1}): {r.Text ?? "(no text: " + r.TextError + ")"}");
    }

    Console.WriteLine($"{results.Count} symbol(s)");
    return results.Count > 0 ? 0 : 1;
}

if (args.Length >= 2 && args[0] == "read-tsv")
{
    // read-tsv <image>...: one line per result: file, format, version, level, corrected, erased, inverted, mirrored, bytes as hex
    for (int a = 1; a < args.Length; a++)
    {
        byte[] file = Load(args[a]);
        foreach (BarcodeResult r in BarcodeReader.Read(ImageReader.ReadLuminance(file)))
        {
            string level = r.Qr!.QrLevel?.ToString() ?? r.Qr!.MicroQrLevel?.ToString() ?? "";
            Console.WriteLine(string.Join('\t', args[a], r.Format, r.Qr!.Version, level, r.Qr!.CorrectedCodewords, r.Qr!.ErasedCodewords, r.Inverted, r.Mirrored, Convert.ToHexStringLower(r.Bytes.Span)));
        }
    }

    return 0;
}

if (args.Length >= 2 && args[0] == "bench")
{
    byte[] file = Load(args[1]);
    int runs = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 15;
    Machine();
    ImageInfo info = ImageReader.ReadInfo(file);
    LuminanceImage image = ImageReader.ReadLuminance(file);
    int found = BarcodeReader.Read(image).Count;
    Console.WriteLine($"file: {args[1]} ({file.Length:N0} bytes), {info.Format} {info.Width}x{info.Height}, {found} symbol(s), {runs} runs after 2 warm-ups");
    Report("ReadLuminance", runs, () => ImageReader.ReadLuminance(file));
    Report("Read", runs, () => BarcodeReader.Read(image));
    Report("both", runs, () => BarcodeReader.Read(ImageReader.ReadLuminance(file)));
    return 0;
}

if (args.Length >= 1 && args[0] == "bench-synthetic")
{
    int runs = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 15;
    Machine();
    LuminanceImage image = Synthetic();
    Console.WriteLine($"synthetic 4000x3000, {BarcodeReader.Read(image).Count} symbol(s), {runs} runs after 2 warm-ups");
    Report("Read", runs, () => BarcodeReader.Read(image));
    return 0;
}

if (args.Length >= 1 && args[0] == "encode" && args.Length >= 4)
{
    Dictionary<string, string> opts = Options(args, 4);
    MatrixSymbol symbol = Build(args[1], args[2], opts);
    Write(symbol, args[3], int.Parse(Get(opts, "module", "4"), CultureInfo.InvariantCulture));
    Console.WriteLine($"{symbol.Format} {symbol.Matrix.Width}x{symbol.Matrix.Height} -> {args[3]}");
    return 0;
}

if (args.Length == 3 && args[0] == "encode-batch")
{
    Directory.CreateDirectory(args[2]);
    foreach (string line in File.ReadAllLines(args[1]))
    {
        if (line.Length == 0 || line[0] == '#')
        {
            continue;
        }

        string[] f = line.Split('\t');
        Dictionary<string, string> opts = new(StringComparer.Ordinal)
        {
            ["level"] = f[2],
            ["charset"] = f[3],
        };
        if (f[4].Length > 0)
        {
            opts["fnc1"] = f[4];
        }

        string text = Encoding.UTF8.GetString(Convert.FromHexString(f[5]));
        MatrixSymbol symbol = Build(f[1], text, opts);
        Write(symbol, Path.Combine(args[2], f[0] + ".png"), 4);
        Console.WriteLine($"{f[0]}\t{MatrixHash(symbol.Matrix)}");
    }

    return 0;
}

if (args.Length == 4 && args[0] == "encode-structured")
{
    // encode-structured <text> <maxVersion> <outprefix>: one PNG per part, <outprefix>-<index>.png
    IReadOnlyList<QrSymbol> parts = QrEncoder.EncodeStructuredAppend(args[1], new QrStructuredAppendOptions { MaxVersion = int.Parse(args[2], CultureInfo.InvariantCulture) });
    foreach (QrSymbol part in parts)
    {
        string path = args[3] + "-" + (part.StructuredAppend!.Index + 1).ToString(CultureInfo.InvariantCulture) + ".png";
        Write(part, path, 4);
        Console.WriteLine($"{path}\tv{part.Version}\t{part.StructuredAppend.Index}/{part.StructuredAppend.Count}");
    }

    return 0;
}

Console.Error.WriteLine("usage: encode qr|microqr <text> <out.svg|out.png> [key=value...] | encode-batch <cases.tsv> <outdir> | encode-structured <text> <maxVersion> <outprefix> | read <image> | read-tsv <image>... | bench <image> [runs] | bench-synthetic [runs]");
return 2;

static MatrixSymbol Build(string format, string text, Dictionary<string, string> opts)
{
    QrCharacterSet charset = Enum.Parse<QrCharacterSet>(Get(opts, "charset", "Auto"));
    int? version = opts.TryGetValue("version", out string? v) ? int.Parse(v, CultureInfo.InvariantCulture) : null;
    int? mask = opts.TryGetValue("mask", out string? m) ? int.Parse(m, CultureInfo.InvariantCulture) : null;
    if (format == "microqr")
    {
        return MicroQrEncoder.Encode(text, new MicroQrEncodeOptions
        {
            ErrorCorrection = Enum.Parse<MicroQrErrorCorrectionLevel>(Get(opts, "level", "L")),
            Version = version,
            Mask = mask,
            CharacterSet = charset,
        });
    }

    QrFnc1Mode fnc1 = QrFnc1Mode.None;
    string? ai = null;
    if (opts.TryGetValue("fnc1", out string? f))
    {
        fnc1 = f == "gs1" ? QrFnc1Mode.Gs1 : QrFnc1Mode.Aim;
        ai = f.StartsWith("aim:", StringComparison.Ordinal) ? f[4..] : null;
    }

    return QrEncoder.Encode(text, new QrEncodeOptions
    {
        ErrorCorrection = Enum.Parse<QrErrorCorrectionLevel>(Get(opts, "level", "M")),
        Version = version,
        Mask = mask,
        CharacterSet = charset,
        Fnc1 = fnc1,
        AimApplicationIndicator = ai,
    });
}

static void Write(MatrixSymbol symbol, string path, int module)
{
    if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
    {
        File.WriteAllText(path, SvgRenderer.Render(symbol, new SvgRenderOptions { ModuleSize = module }));
    }
    else
    {
        File.WriteAllBytes(path, PngRenderer.Render(symbol, new PngRenderOptions { ModuleSize = module }));
    }
}

static string MatrixHash(BitMatrix matrix) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(matrix.ToString())));

static Dictionary<string, string> Options(string[] args, int start)
{
    Dictionary<string, string> opts = new(StringComparer.Ordinal);
    for (int i = start; i < args.Length; i++)
    {
        int eq = args[i].IndexOf('=', StringComparison.Ordinal);
        opts[args[i][..eq]] = args[i][(eq + 1)..];
    }

    return opts;
}

static string Get(Dictionary<string, string> opts, string key, string fallback) => opts.TryGetValue(key, out string? value) ? value : fallback;

static void Machine() =>
    Console.WriteLine($"machine: {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}, {Environment.ProcessorCount} logical processors, .NET {Environment.Version}");

static void Report(string label, int runs, Func<object> work)
{
    work();
    work();
    double[] times = new double[runs];
    for (int i = 0; i < runs; i++)
    {
        Stopwatch watch = Stopwatch.StartNew();
        work();
        times[i] = watch.Elapsed.TotalMilliseconds;
    }

    Array.Sort(times);
    double p95 = times[Math.Min(runs - 1, (int)Math.Ceiling(0.95 * runs) - 1)];
    Console.WriteLine($"  {label,-14} median {times[runs / 2],8:F1} ms   p95 {p95,8:F1} ms   min {times[0],8:F1} ms");
}

// A 12 MP grey image: mid-grey noise with one code at 12 px per module, placed off-centre.
static LuminanceImage Synthetic()
{
    const int Width = 4000;
    const int Height = 3000;
    byte[] pixels = new byte[Width * Height];
    Random random = new(1);
    for (int i = 0; i < pixels.Length; i++)
    {
        pixels[i] = (byte)(150 + random.Next(60));
    }

    QrSymbol symbol = QrEncoder.Encode("https://example.org/benchmark/synthetic-12mp", new QrEncodeOptions());
    int module = 12;
    int size = (symbol.Matrix.Width + 8) * module;
    int left = 2300;
    int top = 1400;
    for (int y = 0; y < size; y++)
    {
        for (int x = 0; x < size; x++)
        {
            int mx = (x / module) - 4;
            int my = (y / module) - 4;
            bool dark = mx >= 0 && my >= 0 && mx < symbol.Matrix.Width && my < symbol.Matrix.Height && symbol.Matrix[mx, my];
            pixels[((top + y) * Width) + left + x] = dark ? (byte)40 : (byte)225;
        }
    }

    return LuminanceImage.FromGray8(pixels, Width, Height, Width);
}

// A missing or unreadable input file is a one-line error with exit code 2, not a stack trace.
static byte[] Load(string path)
{
    try
    {
        return File.ReadAllBytes(path);
    }
    catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine($"cannot read {path}: {e.Message}");
        Environment.Exit(2);
        throw;
    }
}
