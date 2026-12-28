using System.Linq;
using Chuvadi.Barcodes.Decoders;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Conformance.Tests.Camera;

/// <summary>
/// Camera-corpus cases (synthetic, from <see cref="CameraCorpus"/>) that c8 did not read (0.2.0
/// T2-11): under strong perspective only one timing walk counted the size and the edge corner
/// missed, so the cheap gate failed at the right version (D-067); or a hard shadow edge crossed
/// the symbol, so no one threshold fitted both sides (D-068, and for small symbols D-069).
/// </summary>
public sealed class OneWalkAndShadowTests
{
    [Theory]
    [InlineData(5, 9)]
    [InlineData(5, 48)]
    [InlineData(6, 11)]
    [InlineData(6, 33)]
    [InlineData(7, 18)]
    [InlineData(7, 42)]
    public void ReadsAStrongPerspectiveWithOneTimingWalk(int level, int index)
    {
        CameraCase c = CameraCorpus.Describe("qr", "perspective", level, index);

        BarcodeReader.Read(CameraCorpus.Render(c)).Select(r => r.Text).Should().Contain(c.Text);
    }

    [Theory]
    [InlineData("light", 6, 41)]
    [InlineData("light", 7, 1)]
    [InlineData("light", 7, 5)]
    [InlineData("light", 7, 20)]
    [InlineData("light", 7, 50)]
    [InlineData("noise", 4, 19)]
    public void ReadsAcrossAHardShadowEdge(string condition, int level, int index)
    {
        CameraCase c = CameraCorpus.Describe("qr", condition, level, index);

        BarcodeReader.Read(CameraCorpus.Render(c)).Select(r => r.Text).Should().Contain(c.Text);
    }

    // D-069: small symbols whose map was a fraction of a pixel off for the shadow split.
    [Theory]
    [InlineData(6, 1)]
    [InlineData(6, 40)]
    [InlineData(7, 40)]
    public void ReadsASmallSymbolAcrossAHardShadowEdgeWithTheMapMoved(int level, int index)
    {
        CameraCase c = CameraCorpus.Describe("qr", "light", level, index);

        BarcodeReader.Read(CameraCorpus.Render(c)).Select(r => r.Text).Should().Contain(c.Text);
    }
}
