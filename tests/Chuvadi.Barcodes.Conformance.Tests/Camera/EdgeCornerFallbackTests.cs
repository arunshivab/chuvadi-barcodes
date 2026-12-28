using System.Linq;
using Chuvadi.Barcodes.Decoders;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Conformance.Tests.Camera;

/// <summary>
/// Camera-corpus cases (synthetic, from <see cref="CameraCorpus"/>) where a hard shadow or heavy
/// noise pulled the finder-edge corner off, so the cheap timing gate failed at the right version
/// although the affine map fitted it, and nothing was read (0.2.0 T2-9, D-059).
/// </summary>
public sealed class EdgeCornerFallbackTests
{
    [Theory]
    [InlineData("light", 5, 11)]
    [InlineData("light", 6, 0)]
    [InlineData("light", 6, 49)]
    [InlineData("light", 7, 18)]
    [InlineData("noise", 3, 8)]
    [InlineData("noise", 3, 27)]
    [InlineData("noise", 4, 3)]
    [InlineData("noise", 4, 18)]
    [InlineData("scale", 0, 29)]
    public void ReadsTheCase(string condition, int level, int index)
    {
        CameraCase c = CameraCorpus.Describe("qr", condition, level, index);

        BarcodeReader.Read(CameraCorpus.Render(c)).Select(r => r.Text).Should().Contain(c.Text);
    }
}
