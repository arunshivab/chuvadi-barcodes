using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chuvadi.Barcodes.Imaging;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// The printable photo-corpus sheets (<c>corpus/photo-sheets</c>, made by
/// <c>tools/gen_photo_sheets.py</c>) read back exactly, as page images: every code on a page,
/// several per image, Micro QR next to QR, inverted codes next to normal ones (T5).
/// </summary>
public sealed class PhotoSheetTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "PhotoSheets");

    public static TheoryData<string> Pages() => ["A1", "A2", "B", "C", "D"];

    [Theory]
    [MemberData(nameof(Pages))]
    public void EveryCodeOnAPageReadsExactly(string page)
    {
        ArgumentNullException.ThrowIfNull(page);
        Dictionary<string, byte[]> texts = [];
        foreach (string line in File.ReadAllLines(Path.Combine(Root, "manifest.tsv")).Where(l => l.Length > 0 && l[0] != '#'))
        {
            string[] f = line.Split('\t');
            if (f[6].Length > 0)
            {
                texts[f[0]] = Convert.FromHexString(f[6]);
            }
        }

        string prefix = page[..1];
        IEnumerable<string> expected = texts.Keys.Where(id => id.StartsWith(prefix, StringComparison.Ordinal) && id != "C00");
        if (page.Length == 2)
        {
            int first = page == "A1" ? 1 : 13;
            expected = expected.Where(id => int.Parse(id[1..], System.Globalization.CultureInfo.InvariantCulture) is int n && n >= first && n < first + 12);
        }

        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(ImageReader.ReadLuminance(File.ReadAllBytes(Path.Combine(Root, "sheet-" + page + ".png"))));
        List<byte[]> read = [.. results.Select(r => r.Bytes.ToArray())];
        foreach (string id in expected)
        {
            read.Should().ContainEquivalentOf(texts[id], id + " must read exactly");
        }

        if (page == "C")
        {
            // The four structured-append parts assemble to the whole message.
            AssembledMessage message = QrStructuredAppendAssembler.Assemble(results).Should().ContainSingle().Subject;
            message.Complete.Should().BeTrue();
            message.Bytes.ToArray().Should().Equal(texts["C00"]);
        }

        foreach (BarcodeResult r in results.Where(r => r.StructuredAppend is null))
        {
            byte[] bytes = r.Bytes.ToArray();
            texts.Values.Should().Contain(t => t.SequenceEqual(bytes), "no result may hold text that isn't on the sheet");
        }
    }

    /// <summary>300 dpi: pixels per millimetre.</summary>
    private const double PixelsPerMm = 300 / 25.4;

    /// <summary>
    /// Owner request of 30 Nov 2026: on every page, every label, the scale bar and every code's
    /// full quiet zone (the dark surround of an inverted code included) end at least 10 mm from
    /// every edge, so office printers print all of it at actual size.
    /// </summary>
    [Theory]
    [MemberData(nameof(Pages))]
    public void EverythingStaysTenMillimetresFromTheEdges(string page)
    {
        ArgumentNullException.ThrowIfNull(page);
        LuminanceImage image = ImageReader.ReadLuminance(File.ReadAllBytes(Path.Combine(Root, "sheet-" + page + ".png")));
        double margin = 10 * PixelsPerMm;

        // Labels, scale bar, dark modules: no ink inside the margin.
        ReadOnlySpan<byte> pixels = image.Pixels.Span;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (pixels[(y * image.Stride) + x] < 250)
                {
                    bool inside = x >= margin && y >= margin && image.Width - (x + 1) >= margin && image.Height - (y + 1) >= margin;
                    inside.Should().BeTrue($"ink at ({x}, {y}) is within 10 mm of an edge of page {page}");
                }
            }
        }

        // Quiet zones: each code's outline grown by its quiet zone stays inside the margin too.
        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);
        results.Should().NotBeEmpty();
        foreach (BarcodeResult r in results)
        {
            int size = r.Format == BarcodeFormat.QrCode ? (4 * r.Qr!.Version) + 17 : (2 * r.Qr!.Version) + 9;
            int quiet = r.Format == BarcodeFormat.QrCode ? 4 : 2;
            double minX = r.Corners.Min(c => c.X);
            double maxX = r.Corners.Max(c => c.X);
            double minY = r.Corners.Min(c => c.Y);
            double maxY = r.Corners.Max(c => c.Y);
            double module = Math.Max(maxX - minX, maxY - minY) / size;
            double reach = quiet * module;
            (minX - reach).Should().BeGreaterThanOrEqualTo(margin - 1, page);
            (minY - reach).Should().BeGreaterThanOrEqualTo(margin - 1, page);
            (image.Width - (maxX + reach)).Should().BeGreaterThanOrEqualTo(margin - 1, page);
            (image.Height - (maxY + reach)).Should().BeGreaterThanOrEqualTo(margin - 1, page);
        }
    }
}
