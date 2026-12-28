using System;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>Validated size facts shared by the renderers. Width and height are separate, so
/// rectangular grids render as rectangles (D-051).</summary>
internal readonly record struct RenderLayout(int ModulesX, int ModulesY, int QuietZone, int ModuleSize)
{
    public int TotalModulesX => ModulesX + (2 * QuietZone);

    public int TotalModulesY => ModulesY + (2 * QuietZone);

    public long PixelWidth => (long)TotalModulesX * ModuleSize;

    public long PixelHeight => (long)TotalModulesY * ModuleSize;

    public static RenderLayout Create(BitMatrix matrix, int symbolQuietZone, int moduleSize, int? quietZone)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(moduleSize, 1, nameof(moduleSize));
        int zone = quietZone ?? symbolQuietZone;
        ArgumentOutOfRangeException.ThrowIfNegative(zone, nameof(quietZone));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(zone, 64, nameof(quietZone));
        return new RenderLayout(matrix.Width, matrix.Height, zone, moduleSize);
    }

    public void RequirePixels(RenderLimits limits)
    {
        bool tooWide = PixelWidth > int.MaxValue || PixelHeight > int.MaxValue;
        long pixels = tooWide ? long.MaxValue : PixelWidth * PixelHeight;
        if (tooWide || pixels > limits.MaxPixels)
        {
            throw new BarcodeLimitExceededException(nameof(RenderLimits.MaxPixels), limits.MaxPixels, pixels);
        }
    }

    /// <summary>Whether the output pixel (x, y) is dark.</summary>
    public bool IsDark(BitMatrix matrix, int x, int y)
    {
        int mx = (x / ModuleSize) - QuietZone;
        int my = (y / ModuleSize) - QuietZone;
        return mx >= 0 && my >= 0 && mx < ModulesX && my < ModulesY && matrix[mx, my];
    }
}
