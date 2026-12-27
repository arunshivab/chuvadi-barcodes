namespace Chuvadi.Barcodes.Rendering;

/// <summary>Options for <see cref="SvgRenderer"/>. Immutable.</summary>
public sealed record SvgRenderOptions
{
    /// <summary>Gets the default options.</summary>
    public static SvgRenderOptions Default { get; } = new();

    /// <summary>Gets the size of one module in SVG user units (pixels). Default 4.</summary>
    public int ModuleSize { get; init; } = 4;

    /// <summary>Gets the quiet zone in modules (0–64), or <see langword="null"/> for the symbol's own (4 for QR Code, 2 for Micro QR). With a smaller value the caller must provide the margin.</summary>
    public int? QuietZone { get; init; }

    /// <summary>Gets the dark colour, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>. Default <c>#000000</c>.</summary>
    public string DarkColor { get; init; } = "#000000";

    /// <summary>Gets the light colour, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>, or <see langword="null"/> for a transparent background. Default <c>#FFFFFF</c>.</summary>
    public string? LightColor { get; init; } = "#FFFFFF";

    /// <summary>Gets an optional title written as the SVG <c>&lt;title&gt;</c> element (XML-escaped). Control characters other than tab, line feed and carriage return are rejected.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the safety limits. Default <see cref="RenderLimits.Default"/>.</summary>
    public RenderLimits Limits { get; init; } = RenderLimits.Default;
}
