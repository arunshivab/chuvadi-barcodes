using System;
using Chuvadi.Barcodes.Encoders;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Rendering.Tests;

/// <summary>Owner review A1-2: RenderLimits follows the ReadLimits pattern.</summary>
public sealed class RenderLimitsTests
{
    [Fact]
    public void CustomisesWithWith()
    {
        RenderLimits small = RenderLimits.Default with { MaxPixels = 10_000 };
        small.MaxPixels.Should().Be(10_000);
        small.MaxSvgModuleSize.Should().Be(1000);
        RenderLimits.Default.MaxPixels.Should().Be(16_777_216, "with makes a copy");
        QrSymbol symbol = QrEncoder.Encode("limits");
        FluentActions.Invoking(() => PngRenderer.Render(symbol, new PngRenderOptions { ModuleSize = 10, Limits = small }))
            .Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxPixels");
        PngRenderer.Render(symbol, new PngRenderOptions { ModuleSize = 2, Limits = small }).Should().NotBeEmpty();
    }

    [Fact]
    public void RejectsValuesBelowOneNamingTheLimit()
    {
        FluentActions.Invoking(() => RenderLimits.Default with { MaxPixels = 0 }).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("MaxPixels");
        FluentActions.Invoking(() => RenderLimits.Default with { MaxSvgModuleSize = -1 }).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("MaxSvgModuleSize");
    }
}
