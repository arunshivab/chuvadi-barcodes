using System.Collections.Generic;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>
/// What a QR Code or Micro QR Code symbol held beyond its data: version, mask, error-correction
/// level, how much correction was needed, and its data segments (Rule 5 A-208 (b′), Q-202).
/// </summary>
public sealed class QrDetails
{
    internal QrDetails(SymbolContent content)
    {
        Version = content.Version;
        Mask = content.Mask;
        QrLevel = content.QrLevel;
        MicroQrLevel = content.MicroQrLevel;
        Segments = content.Segments;
        NonStandardPadding = content.NonStandardPadding;
        Fnc1 = content.Fnc1;
        AimApplicationIndicator = content.AimApplicationIndicator;
        CorrectedCodewords = content.CorrectedCodewords;
        ErasedCodewords = content.ErasedCodewords;
    }

    /// <summary>Gets the version: 1–40 for QR Code, 1–4 (M1–M4) for Micro QR Code.</summary>
    public int Version { get; }

    /// <summary>Gets the data mask pattern used.</summary>
    public int Mask { get; }

    /// <summary>Gets the QR Code error-correction level; null for Micro QR Code.</summary>
    public QrErrorCorrectionLevel? QrLevel { get; }

    /// <summary>Gets the Micro QR Code error-correction level; null for QR Code.</summary>
    public MicroQrErrorCorrectionLevel? MicroQrLevel { get; }

    /// <summary>Gets the data segments with their modes and the ECI in force.</summary>
    public IReadOnlyList<DecodedSegment> Segments { get; }

    /// <summary>Gets whether pad codewords other than the standard alternating 0xEC, 0x11 were present.</summary>
    public bool NonStandardPadding { get; }

    /// <summary>Gets the FNC1 mode.</summary>
    public QrFnc1Mode Fnc1 { get; }

    /// <summary>Gets the AIM application indicator ("00"–"99" or one letter) for <see cref="QrFnc1Mode.Aim"/>; otherwise null.</summary>
    public string? AimApplicationIndicator { get; }

    /// <summary>Gets the number of codewords corrected (errors not marked as erasures).</summary>
    public int CorrectedCodewords { get; }

    /// <summary>Gets the number of codewords treated as erasures.</summary>
    public int ErasedCodewords { get; }
}
