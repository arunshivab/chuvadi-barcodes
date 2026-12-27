using System;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>Why a result has no text. <see cref="BarcodeResult.Bytes"/> is always present.</summary>
public sealed record TextDecodingFailure
{
    /// <summary>Initializes a new instance of the <see cref="TextDecodingFailure"/> class.</summary>
    /// <param name="reason">The reason.</param>
    /// <param name="offset">For <see cref="TextDecodingFailureReason.InvalidBytes"/>, the offset of the first invalid byte (required, ≥ 0); otherwise null.</param>
    /// <param name="eci">The ECI in force where decoding failed (0–999999), or null for none.</param>
    /// <exception cref="ArgumentOutOfRangeException">A value is outside its range, or <paramref name="offset"/> is given for a reason that has none, or missing for <see cref="TextDecodingFailureReason.InvalidBytes"/>.</exception>
    public TextDecodingFailure(TextDecodingFailureReason reason, int? offset, int? eci)
    {
        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a defined reason.");
        }

        if (reason == TextDecodingFailureReason.InvalidBytes ? offset is not >= 0 : offset is not null)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset, "An offset (≥ 0) is required for InvalidBytes and not allowed otherwise.");
        }

        if (eci is < 0 or > 999999)
        {
            throw new ArgumentOutOfRangeException(nameof(eci), eci, "An ECI is 0 to 999999.");
        }

        Reason = reason;
        Offset = offset;
        Eci = eci;
    }

    /// <summary>Gets the reason.</summary>
    public TextDecodingFailureReason Reason { get; }

    /// <summary>Gets, for <see cref="TextDecodingFailureReason.InvalidBytes"/>, the offset into <see cref="BarcodeResult.Bytes"/> (or <see cref="AssembledMessage.Bytes"/>) of the first invalid byte; otherwise null.</summary>
    public int? Offset { get; }

    /// <summary>Gets the ECI in force where decoding failed, or null for none.</summary>
    public int? Eci { get; }
}
