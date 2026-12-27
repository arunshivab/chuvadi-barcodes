namespace Chuvadi.Barcodes.Decoders;

/// <summary>Options for <see cref="BarcodeReader"/>.</summary>
public sealed record ReadOptions
{
    /// <summary>Gets the formats to look for: by default <see cref="BarcodeFormats.Default"/>, which may grow in minor versions.</summary>
    public BarcodeFormats Formats { get; init; } = BarcodeFormats.Default;

    /// <summary>Gets the limits; <see cref="ReadLimits.Default"/> unless set.</summary>
    public ReadLimits Limits { get; init; } = ReadLimits.Default;

    /// <summary>Gets whether to try light-on-dark symbols; null = the <see cref="Effort"/>'s default (Fast: no; Normal, Thorough: yes). An explicit value always wins.</summary>
    public bool? TryInverted { get; init; }

    /// <summary>Gets whether to try mirrored symbols; null = the <see cref="Effort"/>'s default (Fast: no; Normal, Thorough: yes). An explicit value always wins.</summary>
    public bool? TryMirrored { get; init; }

    /// <summary>Gets the effort level.</summary>
    public ReadEffort Effort { get; init; } = ReadEffort.Normal;

    /// <summary>Gets how byte data with no ECI becomes text.</summary>
    public DefaultTextEncoding DefaultTextEncoding { get; init; } = DefaultTextEncoding.Utf8IfValid;

    /// <summary>Gets the inverted setting after applying the effort default.</summary>
    internal bool InvertedInEffect => TryInverted ?? Effort != ReadEffort.Fast;

    /// <summary>Gets the mirrored setting after applying the effort default.</summary>
    internal bool MirroredInEffect => TryMirrored ?? Effort != ReadEffort.Fast;
}
