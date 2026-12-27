using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>An encoded Micro QR Code symbol.</summary>
public sealed class MicroQrSymbol : MatrixSymbol
{
    internal MicroQrSymbol(BitMatrix matrix, int version, MicroQrErrorCorrectionLevel errorCorrection, int mask, IReadOnlyList<QrSegment> segments)
        : base(BarcodeFormat.MicroQrCode, matrix, 2)
    {
        Version = version;
        ErrorCorrection = errorCorrection;
        Mask = mask;
        Segments = segments;
    }

    /// <summary>Gets the version (1–4 for M1–M4); the symbol is 2 × version + 9 modules square.</summary>
    public int Version { get; }

    /// <summary>Gets the error-correction level encoded.</summary>
    public MicroQrErrorCorrectionLevel ErrorCorrection { get; }

    /// <summary>Gets the mask pattern used (0–3).</summary>
    public int Mask { get; }

    /// <summary>Gets the data segments actually encoded, in order.</summary>
    public IReadOnlyList<QrSegment> Segments { get; }
}
