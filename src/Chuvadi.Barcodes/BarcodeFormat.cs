namespace Chuvadi.Barcodes;

/// <summary>The symbologies supported by Chuvadi Barcodes.</summary>
public enum BarcodeFormat
{
    /// <summary>QR Code Model 2, versions 1 to 40.</summary>
    QrCode = 1,

    /// <summary>Micro QR Code, versions M1 to M4.</summary>
    MicroQrCode = 2,

    /// <summary>Data Matrix ECC 200, square and rectangular sizes.</summary>
    DataMatrix = 4,
}
