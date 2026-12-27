using System;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.Geometry;
using Chuvadi.Barcodes.Decoders.QrFamily;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// T5-15 (a) (D-915): Micro QR timing tracking at small modules (4 px), starting from an affine map
/// whose scale is off by 15–25 %, as the scale search leaves it there (TRACE §15, T5f).
/// </summary>
public sealed class SmallModuleTrackingTests(ITestOutputHelper output)
{
    [Fact]
    public void TrackingRecoversTheGridWhenTheStartingScaleIsWrong()
    {
        int cases = 0;
        int tracked = 0;
        int onGrid = 0;
        foreach ((int version, double _, int _, LuminanceImage image, Homography truth) in PlacementRankingTests.Scenes())
        {
            int n = (2 * version) + 9;
            GreyImage grey = GreyImage.From(image);
            BlockThreshold threshold = BlockThreshold.Compute(grey, local: true);
            (double X, double Y) c = truth.Map(3.5, 3.5);
            (double X, double Y) eu = truth.Map(4.5, 3.5);
            (double X, double Y) ev = truth.Map(3.5, 4.5);
            double module = Distance(c, eu);
            foreach (double factor in new[] { 0.8, 0.85, 1.15, 1.2 })
            {
                cases++;
                Homography affine = Homography.Affine(
                    (3.5, 3.5), (4.5, 3.5), (3.5, 4.5),
                    c,
                    (c.X + ((eu.X - c.X) * factor), c.Y + ((eu.Y - c.Y) * factor)),
                    (c.X + ((ev.X - c.X) * factor), c.Y + ((ev.Y - c.Y) * factor)))!;
                if (MicroQrLocator.TrackTiming(grey, threshold, inverted: false, affine, n) is not Homography map)
                {
                    continue;
                }

                tracked++;
                double worst = 0;
                for (int k = 0; k < n; k++)
                {
                    worst = Math.Max(worst, Distance(truth.Map(k + 0.5, n - 0.5), map.Map(k + 0.5, n - 0.5)));
                    worst = Math.Max(worst, Distance(truth.Map(n - 0.5, k + 0.5), map.Map(n - 0.5, k + 0.5)));
                }

                if (worst < 0.5 * module)
                {
                    onGrid++;
                }
            }
        }

        output.WriteLine($"tracked {tracked}/{cases}, on the grid (far row and column within half a module) {onGrid}/{cases}");
        // Measured: before T5-15, 7 of 240 tracked and 4 on the grid; since T5-15, 199 tracked and 185
        // on the grid. The floor is a little below, for floating-point differences between platforms.
        tracked.Should().BeGreaterThanOrEqualTo(195);
        onGrid.Should().BeGreaterThanOrEqualTo(180);
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
