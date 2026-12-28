using System;
using System.Threading;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>Renders symbols as 8-bit greyscale images (dark 0, light 255).</summary>
public static class RasterRenderer
{
    /// <summary>Renders a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="RasterRenderOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The image.</returns>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    /// <exception cref="BarcodeLimitExceededException">The image would pass the pixel limit.</exception>
    public static LuminanceImage Render(MatrixSymbol symbol, RasterRenderOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        return Render(symbol.Matrix, symbol.QuietZoneModules, options, cancellationToken);
    }

    /// <summary>Renders a module grid of any width and height (square or rectangular).</summary>
    internal static LuminanceImage Render(BitMatrix matrix, int symbolQuietZone, RasterRenderOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        options ??= RasterRenderOptions.Default;
        ArgumentNullException.ThrowIfNull(options.Limits, nameof(options));
        RenderLayout layout = RenderLayout.Create(matrix, symbolQuietZone, options.ModuleSize, options.QuietZone);
        layout.RequirePixels(options.Limits);
        int width = (int)layout.PixelWidth;
        int height = (int)layout.PixelHeight;
        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            if ((y & 63) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            for (int x = 0; x < width; x++)
            {
                pixels[(y * width) + x] = layout.IsDark(matrix, x, y) ? (byte)0 : (byte)255;
            }
        }

        return LuminanceImage.FromOwnedBuffer(pixels, width, height);
    }
}
