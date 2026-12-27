using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FsCheck;
using FsCheck.Fluent;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// Fuzzing (brief §5, T6). The encoders take any string and options and either succeed or fail
/// with a documented exception, and what they encode reads back byte for byte. The reader takes
/// noise and damaged codes without any exception and never returns a result that wasn't there.
/// CI runs about 4,000 cases here (the image readers' byte mutations are in the Imaging tests);
/// set <c>CHUVADI_FUZZ_SCALE</c> (for example 250) for a long run.
/// </summary>
public sealed class FuzzTests
{
    private static int Scale =>
        int.TryParse(Environment.GetEnvironmentVariable("CHUVADI_FUZZ_SCALE"), out int s) && s > 0 ? s : 1;

    /// <summary>Characters that trip encoders: lone and reversed surrogates, U+FFFD, NUL, Kanji, emoji, Latin-1.</summary>
    private static readonly string[] Awkward =
    [
        "\uD800", "\uDC00", "\uDC00\uD800", "\uFFFD", "\0", "漢", "字", "テ", "😀", "é", "ÿ", "€", "%", "\u001D", "A", "1", " ",
    ];

    private static Gen<string> Texts() =>
        Gen.Frequency(
            (3, ArbMap.Default.ArbFor<string>().Generator.Select(s => s ?? string.Empty)),
            (2, Gen.Elements(Awkward).ListOf().Select(parts => string.Concat(parts))),
            (1, Gen.Choose(0, 9).Select(d => (char)('0' + d)).ArrayOf().Select(c => new string(c))));

    private static Gen<QrEncodeOptions> QrOptions() =>
        from charset in Gen.Elements(QrCharacterSet.Auto, QrCharacterSet.Latin1, QrCharacterSet.Utf8, QrCharacterSet.ShiftJis)
        from level in Gen.Elements(QrErrorCorrectionLevel.L, QrErrorCorrectionLevel.M, QrErrorCorrectionLevel.Q, QrErrorCorrectionLevel.H)
        from fnc1 in Gen.Elements(QrFnc1Mode.None, QrFnc1Mode.None, QrFnc1Mode.Gs1, QrFnc1Mode.Aim)
        from indicator in Gen.Elements<string?>(null, "37", "A", "z", "100", string.Empty, "é")
        from version in Gen.Frequency((3, Gen.Constant<int?>(null)), (1, Gen.Choose(-1, 41).Select(v => (int?)v)))
        from mask in Gen.Frequency((3, Gen.Constant<int?>(null)), (1, Gen.Choose(-1, 8).Select(v => (int?)v)))
        from boost in Gen.Elements(false, true)
        select new QrEncodeOptions
        {
            CharacterSet = charset,
            ErrorCorrection = level,
            Fnc1 = fnc1,
            AimApplicationIndicator = indicator,
            Version = version,
            Mask = mask,
            BoostErrorCorrection = boost,
        };

    private static Gen<MicroQrEncodeOptions> MicroOptions() =>
        from charset in Gen.Elements(QrCharacterSet.Auto, QrCharacterSet.Latin1, QrCharacterSet.Utf8, QrCharacterSet.ShiftJis)
        from level in Gen.Elements(MicroQrErrorCorrectionLevel.L, MicroQrErrorCorrectionLevel.M, MicroQrErrorCorrectionLevel.Q)
        from version in Gen.Frequency((3, Gen.Constant<int?>(null)), (1, Gen.Choose(0, 5).Select(v => (int?)v)))
        from mask in Gen.Frequency((3, Gen.Constant<int?>(null)), (1, Gen.Choose(-1, 4).Select(v => (int?)v)))
        select new MicroQrEncodeOptions { CharacterSet = charset, ErrorCorrection = level, Version = version, Mask = mask };

    private static bool Documented(Exception e) =>
        e is BarcodeEncodingException or ArgumentException or BarcodeLimitExceededException;

    /// <summary>The bytes the Auto character set puts in a symbol: ISO-8859-1 when every character fits, else UTF-8 (D-020, D-431).</summary>
    private static byte[] AutoBytes(string text) =>
        text.All(c => c <= 0xFF) ? Encoding.Latin1.GetBytes(text) : Encoding.UTF8.GetBytes(text);

    private static bool ReadsBack(MatrixSymbol symbol, string text)
    {
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 2 }));
        return results.Count == 1 && results[0].Bytes.Span.SequenceEqual(AutoBytes(text));
    }

    [Fact]
    public void QrEncoderOnlyFailsWithDocumentedExceptionsAndRoundTrips()
    {
        int roundTrips = 0;
        Prop.ForAll(Gen.Zip(Texts(), QrOptions()).ToArbitrary(), pair =>
        {
            (string text, QrEncodeOptions options) = pair;
            QrSymbol symbol;
            try
            {
                symbol = QrEncoder.Encode(text, options);
            }
            catch (Exception e) when (Documented(e))
            {
                return true;
            }

            if (options.CharacterSet != QrCharacterSet.Auto || options.Fnc1 != QrFnc1Mode.None || text.Length == 0 || roundTrips++ % 4 != 0)
            {
                return true;
            }

            return ReadsBack(symbol, text);
        }).Check(Config.QuickThrowOnFailure.WithMaxTest(1500 * Scale).WithQuietOnSuccess(true));
    }

    [Fact]
    public void MicroQrEncoderOnlyFailsWithDocumentedExceptionsAndRoundTrips()
    {
        Prop.ForAll(Gen.Zip(Texts(), MicroOptions()).ToArbitrary(), pair =>
        {
            (string text, MicroQrEncodeOptions options) = pair;
            MicroQrSymbol symbol;
            try
            {
                symbol = MicroQrEncoder.Encode(text, options);
            }
            catch (Exception e) when (Documented(e))
            {
                return true;
            }

            return options.CharacterSet != QrCharacterSet.Auto || text.Length == 0 || ReadsBack(symbol, text);
        }).Check(Config.QuickThrowOnFailure.WithMaxTest(800 * Scale).WithQuietOnSuccess(true));
    }

    [Fact]
    public void ReaderReturnsNothingFromNoiseAndModuleTextures()
    {
        Random random = new(20261227);
        for (int i = 0; i < 1000 * Scale; i++)
        {
            int w = random.Next(1, 260);
            int h = random.Next(1, 260);
            byte[] pixels = new byte[w * h];
            if (random.Next(2) == 0)
            {
                random.NextBytes(pixels);
            }
            else
            {
                // Random dark and light square cells: a texture at module scale, the kind of input
                // most likely to look like a finder or a grid.
                int cell = random.Next(1, 8);
                int cw = (w + cell - 1) / cell;
                bool[] dark = new bool[cw * ((h + cell - 1) / cell)];
                for (int k = 0; k < dark.Length; k++)
                {
                    dark[k] = random.Next(2) == 0;
                }

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        pixels[(y * w) + x] = dark[((y / cell) * cw) + (x / cell)] ? (byte)0 : (byte)255;
                    }
                }
            }

            BarcodeReader.Read(LuminanceImage.FromGray8(pixels, w, h, w)).Should().BeEmpty($"case {i} ({w}x{h}) holds no code");
        }
    }

    [Fact]
    public void ReaderNeverReturnsAResultThatWasNotThereFromDamagedCodes()
    {
        Random random = new(1227);
        for (int i = 0; i < 700 * Scale; i++)
        {
            string text = "Damage " + i;
            bool micro = i % 3 == 0;
            MatrixSymbol symbol = micro
                ? MicroQrEncoder.Encode(text)
                : QrEncoder.Encode(text, new QrEncodeOptions { MinVersion = 1 + random.Next(6), ErrorCorrection = (QrErrorCorrectionLevel)random.Next(4) });
            LuminanceImage clean = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 3 });
            byte[] pixels = clean.Pixels.ToArray();
            int w = clean.Width;
            int h = clean.Height;
            int damage = random.Next(1, 6);
            for (int d = 0; d < damage; d++)
            {
                int rw = random.Next(1, w / 2);
                int rh = random.Next(1, h / 2);
                int rx = random.Next(w - rw);
                int ry = random.Next(h - rh);
                int kind = random.Next(3);
                for (int y = ry; y < ry + rh; y++)
                {
                    for (int x = rx; x < rx + rw; x++)
                    {
                        int at = (y * clean.Stride) + x;
                        pixels[at] = kind switch
                        {
                            0 => 0,
                            1 => 255,
                            _ => (byte)random.Next(256),
                        };
                    }
                }
            }

            IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(LuminanceImage.FromGray8(pixels, w, h, clean.Stride));
            results.Where(r => r.Text != text).Should().BeEmpty($"case {i}: damage may lose the code, never change it");
        }
    }
}
