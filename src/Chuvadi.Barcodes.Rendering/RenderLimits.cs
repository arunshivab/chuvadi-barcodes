using System;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>
/// Safety limits for rendering. <see cref="Default"/> is used unless a caller passes another
/// instance; <see cref="ForTrustedInput"/> lifts them. Single limits are changed with
/// <c>with</c>, e.g. <c>RenderLimits.Default with { MaxPixels = 4_000_000 }</c>; every value must
/// be 1 or more (the same pattern as <see cref="ReadLimits"/>).
/// </summary>
public sealed record RenderLimits
{
    private long _maxPixels;
    private int _maxSvgModuleSize;

    private RenderLimits(long maxPixels, int maxSvgModuleSize)
    {
        MaxPixels = maxPixels;
        MaxSvgModuleSize = maxSvgModuleSize;
    }

    /// <summary>Gets the default limits: at most 16,777,216 output pixels, SVG module size at most 1,000.</summary>
    public static RenderLimits Default { get; } = new(16_777_216, 1000);

    /// <summary>Gets the largest raster output allowed, in pixels.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
    public long MaxPixels
    {
        get => _maxPixels;
        init => _maxPixels = value >= 1 ? value : throw new ArgumentOutOfRangeException(nameof(MaxPixels), value, "Limits must be 1 or more.");
    }

    /// <summary>Gets the largest SVG module size allowed, in user units.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
    public int MaxSvgModuleSize
    {
        get => _maxSvgModuleSize;
        init => _maxSvgModuleSize = value >= 1 ? value : throw new ArgumentOutOfRangeException(nameof(MaxSvgModuleSize), value, "Limits must be 1 or more.");
    }

    /// <summary>Returns limits with no cap, for input the caller trusts.</summary>
    /// <returns>The unlimited instance.</returns>
    public static RenderLimits ForTrustedInput() => new(long.MaxValue, int.MaxValue);
}
