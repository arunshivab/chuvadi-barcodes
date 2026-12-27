namespace Chuvadi.Barcodes;

/// <summary>The error-correction levels of Micro QR Code.</summary>
/// <remarks>M1 offers error detection only; M2 and M3 offer L and M; M4 offers L, M and Q.</remarks>
public enum MicroQrErrorCorrectionLevel
{
    /// <summary>Error detection only (M1).</summary>
    DetectionOnly,

    /// <summary>Level L.</summary>
    L,

    /// <summary>Level M.</summary>
    M,

    /// <summary>Level Q (M4 only).</summary>
    Q,
}
