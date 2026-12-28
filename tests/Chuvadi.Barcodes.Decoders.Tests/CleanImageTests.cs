using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Clean renders of our own symbols, read back from pixels.</summary>
public sealed class CleanImageTests
{
    public static TheoryData<int, int> VersionsAndModuleSizes()
    {
        TheoryData<int, int> data = [];
        for (int v = 1; v <= 40; v++)
        {
            // Two different module sizes per version. Where the second formula gives the first size
            // again (v 2, 7, 11, 16, 21, 30, 35, 40), take the next size up, so no row is a duplicate
            // that xUnit would skip.
            int first = v <= 10 ? 4 : v <= 25 ? 3 : 2;
            int second = (v % 5) + 2;
            data.Add(v, first);
            data.Add(v, second == first ? first + 1 : second);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(VersionsAndModuleSizes))]
    public void ReadsEveryVersion(int version, int moduleSize)
    {
        string text = version <= 2 ? "v" + version : "Clean image, version " + version + ".";
        QrSymbol symbol = QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = QrErrorCorrectionLevel.L });
        LuminanceImage image = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = moduleSize });
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
        results.Should().ContainSingle();
        BarcodeResult r = results[0];
        r.Text.Should().Be(text);
        r.Qr!.Version.Should().Be(version);
        r.Format.Should().Be(BarcodeFormat.QrCode);
        r.Corners[0].X.Should().BeApproximately(4 * moduleSize, moduleSize);
        r.Corners[0].Y.Should().BeApproximately(4 * moduleSize, moduleSize);
    }

    public static TheoryData<int> Versions() => [.. Enumerable.Range(1, 40)];

    /// <summary>
    /// Owner T3 review A1-1: a perfect render must decode exactly, with no codeword corrected and
    /// none erased, at every version, level and 2–8 px per module. Error correction is the
    /// margin for blur, glare and damage; a clean image must not use any of it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Versions))]
    public void CleanRendersNeedNoErrorCorrection(int version)
    {
        List<string> failures = [];
        foreach (QrErrorCorrectionLevel level in new[] { QrErrorCorrectionLevel.L, QrErrorCorrectionLevel.M, QrErrorCorrectionLevel.Q, QrErrorCorrectionLevel.H })
        {
            string text = "V" + version + "-" + level;
            QrSymbol symbol = QrEncoder.Encode(text, new QrEncodeOptions { Version = version, ErrorCorrection = level });
            for (int moduleSize = 2; moduleSize <= 8; moduleSize++)
            {
                IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = moduleSize }));
                if (results.Count != 1 || results[0].Text != text || results[0].Qr!.CorrectedCodewords != 0 || results[0].Qr!.ErasedCodewords != 0)
                {
                    string got = results.Count == 1 ? $"{results[0].Qr!.CorrectedCodewords}+{results[0].Qr!.ErasedCodewords}" : $"{results.Count} results";
                    failures.Add($"{level} {moduleSize}px: {got}");
                }
            }
        }

        failures.Should().BeEmpty();
    }

    [Fact]
    public void CleanStructuredAppendPartsNeedNoErrorCorrection()
    {
        string text = string.Concat(Enumerable.Repeat("Structured append, clean parts. ", 60));
        IReadOnlyList<QrSymbol> parts = QrEncoder.EncodeStructuredAppend(text, new QrStructuredAppendOptions { MaxVersion = 21 });
        foreach (QrSymbol part in parts)
        {
            BarcodeResult r = BarcodeReader.Read(RasterRenderer.Render(part, new RasterRenderOptions { ModuleSize = 2 })).Should().ContainSingle().Subject;
            r.Qr!.CorrectedCodewords.Should().Be(0);
            r.Qr!.ErasedCodewords.Should().Be(0);
        }
    }
}
