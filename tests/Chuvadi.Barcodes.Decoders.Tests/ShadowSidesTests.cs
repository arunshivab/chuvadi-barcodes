using System;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.Geometry;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// Finding a straight shadow edge across a symbol from its quiet zone, so each side gets its own
/// threshold (0.2.0 T2-11, D-068).
/// </summary>
public sealed class ShadowSidesTests
{
    private const int Version = 3;
    private const int Module = 6;
    private const int Quiet = 4;
    private const int N = (4 * Version) + 17;

    [Fact]
    public void FindsAHardShadowEdgeAndSplitsTheModulesAlongIt()
    {
        // The shadow covers everything below the line from module (−4, 10) to (N + 4, 22).
        GreyImage image = Scene((u, v) => v > 10 + ((u + 4) * 12.0 / (N + 8)) ? 0.5 : 1.0);

        bool[]? sides = QrSampler.ShadowSides(image, false, Map(), N);

        sides.Should().NotBeNull();
        int disagreements = 0;
        bool shadowSide = sides![(N - 1) * N];
        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                bool shaded = r + 0.5 > 10 + ((c + 0.5 + 4) * 12.0 / (N + 8));
                disagreements += sides[(r * N) + c] == (shaded ? shadowSide : !shadowSide) ? 0 : 1;
            }
        }

        // The crossings are found to within a module or so, so only modules next to the line may differ.
        disagreements.Should().BeLessThanOrEqualTo(2 * N);
    }

    [Fact]
    public void EvenLightHasNoShadowEdge()
    {
        QrSampler.ShadowSides(Scene((_, _) => 1.0), false, Map(), N).Should().BeNull();
    }

    [Fact]
    public void ASmoothGradientIsNotAShadowEdge()
    {
        // Light falling from full to 45 % across the whole scene, with no step.
        QrSampler.ShadowSides(Scene((u, _) => 1.0 - (0.55 * (u + Quiet) / (N + (2 * Quiet)))), false, Map(), N).Should().BeNull();
    }

    // The symbol at 6 px a module with a 4-module quiet zone, each pixel scaled by the light at its
    // module position (u, v), then a small blur.
    private static GreyImage Scene(Func<double, double, double> light)
    {
        LuminanceImage flat = RasterRenderer.Render(QrEncoder.Encode("SHADOW EDGE", new QrEncodeOptions { Version = Version, ErrorCorrection = QrErrorCorrectionLevel.M }), new RasterRenderOptions { ModuleSize = Module, QuietZone = Quiet });
        int w = flat.Width;
        int h = flat.Height;
        byte[] lit = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double u = ((x + 0.5) / Module) - Quiet;
                double v = ((y + 0.5) / Module) - Quiet;
                int value = flat.Pixels.Span[(y * flat.Stride) + x] == 0 ? 30 : 220;
                lit[(y * w) + x] = (byte)Math.Round(value * light(u, v));
            }
        }

        byte[] blurred = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int sum = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        sum += lit[(Math.Clamp(y + dy, 0, h - 1) * w) + Math.Clamp(x + dx, 0, w - 1)];
                    }
                }

                blurred[(y * w) + x] = (byte)(sum / 9);
            }
        }

        return GreyImage.From(LuminanceImage.FromGray8(blurred, w, h, w));
    }

    private static Homography Map()
    {
        static (double X, double Y) Px(double u, double v) => ((u + Quiet) * Module, (v + Quiet) * Module);
        return Homography.Affine((3.5, 3.5), (N - 3.5, 3.5), (3.5, N - 3.5), Px(3.5, 3.5), Px(N - 3.5, 3.5), Px(3.5, N - 3.5))!;
    }
}
