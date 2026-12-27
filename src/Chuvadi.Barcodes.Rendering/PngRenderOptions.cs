namespace Chuvadi.Barcodes.Rendering;

/// <summary>Options for <see cref="PngRenderer"/>. Immutable.</summary>
public sealed record PngRenderOptions
{
    /// <summary>Gets the default options.</summary>
    public static PngRenderOptions Default { get; } = new();

    /// <summary>Gets the size of one module in pixels. Default 4.</summary>
    public int ModuleSize { get; init; } = 4;

    /// <summary>Gets the quiet zone in modules (0–64), or <see langword="null"/> for the symbol's own.</summary>
    public int? QuietZone { get; init; }

    /// <summary>Gets the dark colour, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>. Default <c>#000000</c>.</summary>
    public string DarkColor { get; init; } = "#000000";

    /// <summary>Gets the light colour, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>, or <see langword="null"/> for transparent. Default <c>#FFFFFF</c>.</summary>
    public string? LightColor { get; init; } = "#FFFFFF";

    /// <summary>Gets the resolution written to the pHYs chunk in dots per inch (1–100,000), or <see langword="null"/> to write none.</summary>
    public int? Dpi { get; init; }

    /// <summary>Gets the safety limits. Default <see cref="RenderLimits.Default"/>.</summary>
    public RenderLimits Limits { get; init; } = RenderLimits.Default;
}
