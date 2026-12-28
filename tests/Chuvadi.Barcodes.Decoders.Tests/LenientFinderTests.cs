using System;
using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// A finder whose outer ring is broken where the centre line crosses it (glare, a fold, a
/// print gap), or with a fleck in its core, failed the run test and was lost, so the symbol
/// was not read. The lenient run test tries the lines either side and ignores one-pixel
/// specks, and is used only where the strict tests found nothing (0.2.0 T2-6, D-055).
/// </summary>
public sealed class LenientFinderTests
{
    private const int Module = 6;
    private const int Quiet = 4;
    private const string Text = "LENIENT FINDER";

    public enum Damage
    {
        /// <summary>A light gap, one module wide, in the bottom of the top-left finder's outer ring, on its centre column.</summary>
        BottomGap,

        /// <summary>A light gap, one module wide, in the right side of the top-left finder's outer ring, on its centre row.</summary>
        SideGap,

        /// <summary>A light fleck one pixel wide in the top-left finder's core, crossing the centre row.</summary>
        Fleck,

        /// <summary>A gap on the centre column and a fleck on the centre row together.</summary>
        GapAndFleck,
    }

    [Theory]
    [InlineData(Damage.BottomGap)]
    [InlineData(Damage.SideGap)]
    [InlineData(Damage.Fleck)]
    [InlineData(Damage.GapAndFleck)]
    public void ReadsAQrWithOneDamagedFinder(Damage damage)
    {
        LuminanceImage image = Damaged(damage, out _);

        BarcodeReader.Read(image).Should().ContainSingle().Which.Text.Should().Be(Text);
    }

    [Theory]
    [InlineData(Damage.BottomGap)]
    [InlineData(Damage.SideGap)]
    [InlineData(Damage.Fleck)]
    [InlineData(Damage.GapAndFleck)]
    public void FindsTheDamagedFinderAndRanksItAfterTheWholeOnes(Damage damage)
    {
        LuminanceImage image = Damaged(damage, out (double X, double Y) centre);
        GreyImage grey = GreyImage.From(image);

        List<FinderCandidate> found = FinderDetector.Find(grey, BlockThreshold.Compute(grey, true), false, ReadLimits.Default, default);

        found.Should().HaveCount(3);
        FinderCandidate damaged = found.Single(f => Math.Abs(f.X - centre.X) < Module && Math.Abs(f.Y - centre.Y) < Module);
        found.Where(f => f != damaged).Should().OnlyContain(f => f.Score < damaged.Score);
    }

    [Fact]
    public void AWholeFinderIsFoundExactlyAsBefore()
    {
        LuminanceImage image = Render(out byte[] _);
        GreyImage grey = GreyImage.From(image);

        List<FinderCandidate> found = FinderDetector.Find(grey, BlockThreshold.Compute(grey, true), false, ReadLimits.Default, default);

        // Strictly confirmed: no penalty in the score, centres on the finder centres.
        found.Should().HaveCount(3).And.OnlyContain(f => f.Score < 0.5);
        found.Should().Contain(f => Math.Abs(f.X - ((Quiet + 3.5) * Module)) < 1 && Math.Abs(f.Y - ((Quiet + 3.5) * Module)) < 1);
    }

    private static LuminanceImage Damaged(Damage damage, out (double X, double Y) centre)
    {
        LuminanceImage rendered = Render(out byte[] pixels);
        int width = rendered.Width;
        int cx = (int)((Quiet + 3.5) * Module);
        int cy = (int)((Quiet + 3.5) * Module);
        centre = (cx, cy);
        if (damage is Damage.BottomGap or Damage.GapAndFleck)
        {
            // Row 6 of the symbol, columns 3 (the centre column): the bottom of the outer ring.
            Fill(pixels, width, (Quiet + 3) * Module, (Quiet + 6) * Module, Module, Module);
        }

        if (damage is Damage.SideGap)
        {
            Fill(pixels, width, (Quiet + 6) * Module, (Quiet + 3) * Module, Module, Module);
        }

        if (damage is Damage.Fleck or Damage.GapAndFleck)
        {
            // One pixel wide, on both rows next to the centre, so whichever row the centroid
            // rounds to crosses it.
            pixels[((cy - 1) * width) + cx + 2] = 255;
            pixels[(cy * width) + cx + 2] = 255;
        }

        return LuminanceImage.FromGray8(pixels, width, rendered.Height, width);
    }

    private static LuminanceImage Render(out byte[] pixels)
    {
        LuminanceImage rendered = RasterRenderer.Render(QrEncoder.Encode(Text, new QrEncodeOptions { Version = 2, ErrorCorrection = QrErrorCorrectionLevel.M }), new RasterRenderOptions { ModuleSize = Module, QuietZone = Quiet });
        pixels = new byte[rendered.Width * rendered.Height];
        for (int y = 0; y < rendered.Height; y++)
        {
            rendered.Pixels.Span.Slice(y * rendered.Stride, rendered.Width).CopyTo(pixels.AsSpan(y * rendered.Width));
        }

        return LuminanceImage.FromGray8(pixels, rendered.Width, rendered.Height, rendered.Width);
    }

    private static void Fill(byte[] pixels, int width, int x0, int y0, int w, int h)
    {
        for (int y = y0; y < y0 + h; y++)
        {
            for (int x = x0; x < x0 + w; x++)
            {
                pixels[(y * width) + x] = 255;
            }
        }
    }
}
