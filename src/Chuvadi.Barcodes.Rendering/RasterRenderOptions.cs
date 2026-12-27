namespace Chuvadi.Barcodes.Rendering;

/// <summary>Options for <see cref="RasterRenderer"/>. Immutable.</summary>
public sealed record RasterRenderOptions
{
    /// <summary>Gets the default options.</summary>
    public static RasterRenderOptions Default { get; } = new();

    /// <summary>Gets the size of one module in pixels. Default 4.</summary>
    public int ModuleSize { get; init; } = 4;

    /// <summary>Gets the quiet zone in modules (0–64), or <see langword="null"/> for the symbol's own.</summary>
    public int? QuietZone { get; init; }

    /// <summary>Gets the safety limits. Default <see cref="RenderLimits.Default"/>.</summary>
    public RenderLimits Limits { get; init; } = RenderLimits.Default;
}
