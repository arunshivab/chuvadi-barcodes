using System;
using System.Collections.Generic;
using System.Threading;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// Blur can close a finder's light separator, so its dark ring joins neighbouring dark modules and
/// is no longer a ring; the 1:1:3:1:1 runs through the centre are still there (0.2.0 T2-1).
/// </summary>
public sealed class JoinedFinderTests
{
    private const string Payload = "JOINED FINDER RINGS 0123";

    [Theory]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(12)]
    public void ReadsWhenEveryFinderRingIsJoinedToItsNeighbours(int module)
    {
        LuminanceImage image = Joined(module, out int version);

        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(image);

        results.Should().ContainSingle().Which.Text.Should().Be(Payload);
        results[0].Qr!.Version.Should().Be(version);
    }

    [Fact]
    public void FindsAllThreeFindersFromTheirCores()
    {
        LuminanceImage image = Joined(8, out _);
        GreyImage grey = GreyImage.From(image);

        List<FinderCandidate> found = FinderDetector.Find(grey, BlockThreshold.Compute(grey, true), false, ReadLimits.Default, CancellationToken.None);

        found.Should().HaveCount(3);
    }

    [Fact]
    public void RingConfirmedFindersStillRankFirst()
    {
        // An unjoined code: every finder is found through its ring, so no candidate carries the core-led penalty.
        QrSymbol symbol = QrEncoder.Encode(Payload, new QrEncodeOptions { Version = 3, ErrorCorrection = QrErrorCorrectionLevel.H });
        GreyImage grey = GreyImage.From(RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 8 }));

        List<FinderCandidate> found = FinderDetector.Find(grey, BlockThreshold.Compute(grey, true), false, ReadLimits.Default, CancellationToken.None);

        found.Should().HaveCount(3).And.OnlyContain(c => c.Score < 0.5);
    }

    /// <summary>A version 3-H code with each finder's separator bridged to the next modules, away from the centre lines.</summary>
    private static LuminanceImage Joined(int module, out int version)
    {
        version = 3;
        QrSymbol symbol = QrEncoder.Encode(Payload, new QrEncodeOptions { Version = version, ErrorCorrection = QrErrorCorrectionLevel.H });
        const int Quiet = 4;
        LuminanceImage clean = RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = module, QuietZone = Quiet });
        byte[] pixels = new byte[clean.Width * clean.Height];
        ReadOnlySpan<byte> source = clean.Pixels.Span;
        for (int y = 0; y < clean.Height; y++)
        {
            source.Slice(y * clean.Stride, clean.Width).CopyTo(pixels.AsSpan(y * clean.Width, clean.Width));
        }

        int n = symbol.Matrix.Width;

        // (column, row, width, height) in modules: across the separator and one module beyond it,
        // next to a ring corner, never on the row or column through a finder's centre.
        (int C, int R, int W, int H)[] bridges =
        [
            (0, 7, 2, 2),         // top-left finder, below its bottom-left corner
            (7, 0, 2, 2),         // top-left finder, right of its top-right corner
            (n - 9, 5, 2, 2),     // top-right finder, left of its bottom-left corner
            (n - 2, 7, 2, 2),     // top-right finder, below its bottom-right corner
            (5, n - 9, 2, 2),     // bottom-left finder, above its top-right corner
            (7, n - 2, 2, 2),     // bottom-left finder, right of its bottom-right corner
        ];
        foreach ((int c, int r, int w, int h) in bridges)
        {
            for (int y = (Quiet + r) * module; y < (Quiet + r + h) * module; y++)
            {
                pixels.AsSpan((y * clean.Width) + ((Quiet + c) * module), w * module).Clear();
            }
        }

        return LuminanceImage.FromGray8(pixels, clean.Width, clean.Height, clean.Width);
    }
}
