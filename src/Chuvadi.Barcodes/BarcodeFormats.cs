using System;

namespace Chuvadi.Barcodes;

/// <summary>A set of symbologies, used to choose which formats a reader looks for.</summary>
[Flags]
public enum BarcodeFormats
{
    /// <summary>No symbology.</summary>
    None = 0,

    /// <summary>QR Code Model 2.</summary>
    QrCode = 1,

    /// <summary>Micro QR Code.</summary>
    MicroQrCode = 2,

    /// <summary>
    /// The recommended set: QR Code and Micro QR Code in this version. It may grow in minor
    /// versions; pass explicit formats for a fixed set. <c>ReadOptions.Formats</c>
    /// defaults to it (Rule 5 B-203, brief §5.3).
    /// </summary>
    Default = QrCode | MicroQrCode,

    /// <summary>Every supported symbology.</summary>
    All = QrCode | MicroQrCode,
}
