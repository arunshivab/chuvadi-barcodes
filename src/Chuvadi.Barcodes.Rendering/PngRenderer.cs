using System;
using System.Threading;
using Chuvadi.Barcodes.Imaging.Png;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>Renders symbols as 1-bit indexed PNG images with an exact integer module size.</summary>
public static class PngRenderer
{
    /// <summary>Renders a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="PngRenderOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The PNG file bytes.</returns>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    /// <exception cref="BarcodeLimitExceededException">The image would pass the pixel limit.</exception>
    public static byte[] Render(MatrixSymbol symbol, PngRenderOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        return Render(symbol.Matrix, symbol.QuietZoneModules, options, cancellationToken);
    }

    /// <summary>Renders a module grid of any width and height (square or rectangular).</summary>
    internal static byte[] Render(BitMatrix matrix, int symbolQuietZone, PngRenderOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        options ??= PngRenderOptions.Default;
        ArgumentNullException.ThrowIfNull(options.DarkColor, nameof(options));
        ArgumentNullException.ThrowIfNull(options.Limits, nameof(options));
        RenderLayout layout = RenderLayout.Create(matrix, symbolQuietZone, options.ModuleSize, options.QuietZone);
        layout.RequirePixels(options.Limits);
        (byte R, byte G, byte B, byte A) dark = ColourText.Parse(options.DarkColor, nameof(options));
        (byte R, byte G, byte B, byte A) light = options.LightColor is null ? ((byte)255, (byte)255, (byte)255, (byte)0) : ColourText.Parse(options.LightColor, nameof(options));
        int pixelsPerMetre = 0;
        if (options.Dpi is int dpi)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(dpi, 1, nameof(options));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(dpi, 100_000, nameof(options));
            pixelsPerMetre = (int)Math.Round(dpi / 0.0254, MidpointRounding.AwayFromZero);
        }

        byte[] palette = [light.R, light.G, light.B, light.A, dark.R, dark.G, dark.B, dark.A];
        int width = (int)layout.PixelWidth;
        int height = (int)layout.PixelHeight;
        return PngWriter.WriteIndexed1Bit(width, height, (x, y) => layout.IsDark(matrix, x, y), palette, pixelsPerMetre, cancellationToken);
    }
}
