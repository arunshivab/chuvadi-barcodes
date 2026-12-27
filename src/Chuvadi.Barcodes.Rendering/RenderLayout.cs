using System;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>Validated size facts shared by the renderers.</summary>
internal readonly record struct RenderLayout(int Modules, int QuietZone, int ModuleSize)
{
    public int TotalModules => Modules + (2 * QuietZone);

    public long PixelSide => (long)TotalModules * ModuleSize;

    public static RenderLayout Create(MatrixSymbol symbol, int moduleSize, int? quietZone)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(moduleSize, 1, nameof(moduleSize));
        int zone = quietZone ?? symbol.QuietZoneModules;
        ArgumentOutOfRangeException.ThrowIfNegative(zone, nameof(quietZone));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(zone, 64, nameof(quietZone));
        return new RenderLayout(symbol.Matrix.Width, zone, moduleSize);
    }

    public void RequirePixels(RenderLimits limits)
    {
        long pixels = PixelSide > int.MaxValue ? long.MaxValue : PixelSide * PixelSide;
        if (pixels > limits.MaxPixels || PixelSide > int.MaxValue)
        {
            throw new BarcodeLimitExceededException(nameof(RenderLimits.MaxPixels), limits.MaxPixels, pixels);
        }
    }

    /// <summary>Whether the output pixel (x, y) is dark.</summary>
    public bool IsDark(BitMatrix matrix, int x, int y)
    {
        int mx = (x / ModuleSize) - QuietZone;
        int my = (y / ModuleSize) - QuietZone;
        return mx >= 0 && my >= 0 && mx < Modules && my < Modules && matrix[mx, my];
    }
}
