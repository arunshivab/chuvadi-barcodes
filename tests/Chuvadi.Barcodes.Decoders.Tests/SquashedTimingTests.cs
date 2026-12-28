using System;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// A symbol seen at a steep angle is squashed: its modules are much longer along one axis than
/// across it. The finders' module size is measured over their area, so along the long axis every
/// timing run looked like more than 1.6 modules and the walk failed (tuning photo A03). The runs
/// are now judged against their own median when they fail against the finders' size (0.2.0 T2-7,
/// D-056).
/// </summary>
public sealed class SquashedTimingTests
{
    private const int Version = 3;
    private const int N = (4 * Version) + 17;
    private const double Left = 60;
    private const double Top = 60;

    [Theory]
    [InlineData(12.0, 4.0)]
    [InlineData(4.0, 12.0)]
    [InlineData(10.0, 4.0)]
    public void TheWalkCountsASquashedTimingPattern(double along, double across)
    {
        // along: module length along the row; across: along the column.
        (GreyImage image, BlockThreshold threshold) = Squashed(along, across);
        double area = Math.Sqrt(along * across);
        double y = Top + (6.5 * across);

        TimingWalk? walk = QrSampler.WalkTiming(image, threshold, false, (Left + (3.5 * along), y), (Left + ((N - 3.5) * along), y), area, area);

        walk.Should().NotBeNull();
        walk!.Size.Should().Be(N);
        for (int k = 0; k < walk.Centres.Length; k++)
        {
            Math.Abs(walk.Centres[k].X - (Left + ((k + 7.5) * along))).Should().BeLessThan(0.35 * along, $"module {k + 7}");
        }
    }

    [Fact]
    public void ARunTwiceAsLongAsTheRestStillFails()
    {
        // One timing module darkened to join its neighbours: the median is one module, so the
        // three-module run is refused, as before.
        (GreyImage image, BlockThreshold threshold) = Squashed(12, 4, joinModule: 11);
        double area = Math.Sqrt(12.0 * 4.0);
        double y = Top + (6.5 * 4);

        QrSampler.WalkTiming(image, threshold, false, (Left + (3.5 * 12), y), (Left + ((N - 3.5) * 12), y), area, area).Should().BeNull();
    }

    private static (GreyImage Image, BlockThreshold Threshold) Squashed(double along, double across, int joinModule = -1)
    {
        LuminanceImage flat = RasterRenderer.Render(QrEncoder.Encode("SQUASHED", new QrEncodeOptions { Version = Version, ErrorCorrection = QrErrorCorrectionLevel.M }), new RasterRenderOptions { ModuleSize = 1, QuietZone = 0 });
        double w = N * along;
        double h = N * across;
        (double X, double Y)[] corners = [(Left, Top), (Left + w, Top), (Left + w, Top + h), (Left, Top + h)];
        Scene scene = new Scene((int)(w + (2 * Left)), (int)(h + (2 * Top))).Place(flat, corners);
        LuminanceImage image = scene.ToImage();
        if (joinModule >= 0)
        {
            byte[] pixels = new byte[image.Width * image.Height];
            for (int row = 0; row < image.Height; row++)
            {
                image.Pixels.Span.Slice(row * image.Stride, image.Width).CopyTo(pixels.AsSpan(row * image.Width));
            }

            // Timing module joinModule on row 6 (light when odd) made dark.
            for (int py = (int)(Top + (6 * across)); py < (int)(Top + (7 * across)); py++)
            {
                for (int px = (int)(Left + (joinModule * along)) - 1; px < (int)(Left + ((joinModule + 1) * along)) + 1; px++)
                {
                    pixels[(py * image.Width) + px] = 0;
                }
            }

            image = LuminanceImage.FromGray8(pixels, image.Width, image.Height, image.Width);
        }

        GreyImage grey = GreyImage.From(image);
        return (grey, BlockThreshold.Compute(grey, true));
    }
}
