using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>An encoded QR Code Model 2 symbol.</summary>
public sealed class QrSymbol : MatrixSymbol
{
    internal QrSymbol(BitMatrix matrix, int version, QrErrorCorrectionLevel errorCorrection, int mask, IReadOnlyList<QrSegment> segments, QrStructuredAppendInfo? structuredAppend)
        : base(BarcodeFormat.QrCode, matrix, 4)
    {
        Version = version;
        ErrorCorrection = errorCorrection;
        Mask = mask;
        Segments = segments;
        StructuredAppend = structuredAppend;
    }

    /// <summary>Gets the version (1–40); the symbol is 4 × version + 17 modules square.</summary>
    public int Version { get; }

    /// <summary>Gets the error-correction level encoded.</summary>
    public QrErrorCorrectionLevel ErrorCorrection { get; }

    /// <summary>Gets the mask pattern used (0–7).</summary>
    public int Mask { get; }

    /// <summary>Gets the data segments actually encoded, in order (ECI segments included; structured-append and FNC1 headers are not segments).</summary>
    public IReadOnlyList<QrSegment> Segments { get; }

    /// <summary>Gets the structured-append header, or <see langword="null"/> for a standalone symbol.</summary>
    public QrStructuredAppendInfo? StructuredAppend { get; }

    internal static IReadOnlyList<QrSegment> Freeze(List<QrSegment> segments) => Array.AsReadOnly(segments.ToArray());
}
