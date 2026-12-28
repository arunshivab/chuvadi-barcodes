using System;

namespace Chuvadi.Barcodes;

/// <summary>An encoded two-dimensional symbol: its module grid and its required quiet zone.</summary>
public abstract class MatrixSymbol
{
    /// <summary>Initialises the shared symbol properties.</summary>
    /// <param name="format">The symbology.</param>
    /// <param name="matrix">The module grid, without quiet zone.</param>
    /// <param name="quietZoneModules">The quiet zone the symbology requires on every side, in modules.</param>
    private protected MatrixSymbol(BarcodeFormat format, BitMatrix matrix, int quietZoneModules)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        Format = format;
        Matrix = matrix;
        QuietZoneModules = quietZoneModules;
    }

    /// <summary>Gets the symbology.</summary>
    public BarcodeFormat Format { get; }

    /// <summary>Gets the module grid, without quiet zone.</summary>
    public BitMatrix Matrix { get; }

    /// <summary>Gets the quiet zone the symbology requires on every side, in modules (4 for QR Code, 2 for Micro QR Code, 1 for Data Matrix). It is the minimum; in print, a larger quiet zone, set in the renderer's options, is often safer.</summary>
    public int QuietZoneModules { get; }
}
