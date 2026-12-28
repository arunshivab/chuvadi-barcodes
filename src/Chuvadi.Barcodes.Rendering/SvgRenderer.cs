using System;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>Renders symbols as SVG: one path for all dark modules, horizontal runs merged.</summary>
public static class SvgRenderer
{
    /// <summary>Renders a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="SvgRenderOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The SVG document.</returns>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    /// <exception cref="BarcodeLimitExceededException">The module size passes the limit.</exception>
    public static string Render(MatrixSymbol symbol, SvgRenderOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        return Render(symbol.Matrix, symbol.QuietZoneModules, options, cancellationToken);
    }

    /// <summary>Renders a module grid of any width and height (square or rectangular).</summary>
    internal static string Render(BitMatrix matrix, int symbolQuietZone, SvgRenderOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        options ??= SvgRenderOptions.Default;
        ArgumentNullException.ThrowIfNull(options.DarkColor, nameof(options));
        ArgumentNullException.ThrowIfNull(options.Limits, nameof(options));
        RenderLayout layout = RenderLayout.Create(matrix, symbolQuietZone, options.ModuleSize, options.QuietZone);
        if (options.ModuleSize > options.Limits.MaxSvgModuleSize)
        {
            throw new BarcodeLimitExceededException(nameof(RenderLimits.MaxSvgModuleSize), options.Limits.MaxSvgModuleSize, options.ModuleSize);
        }

        (byte R, byte G, byte B, byte A) dark = ColourText.Parse(options.DarkColor, nameof(options));
        (byte R, byte G, byte B, byte A)? light = options.LightColor is null ? null : ColourText.Parse(options.LightColor, nameof(options));
        string? title = options.Title is null ? null : EscapeTitle(options.Title);

        int totalX = layout.TotalModulesX;
        int totalY = layout.TotalModulesY;
        StringBuilder svg = new();
        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" version=\"1.1\" width=\"{layout.PixelWidth}\" height=\"{layout.PixelHeight}\" viewBox=\"0 0 {totalX} {totalY}\" shape-rendering=\"crispEdges\">\n");
        if (title is not null)
        {
            svg.Append("<title>").Append(title).Append("</title>\n");
        }

        if (light is (byte R, byte G, byte B, byte A) l)
        {
            svg.Append(CultureInfo.InvariantCulture, $"<rect width=\"{totalX}\" height=\"{totalY}\" fill=\"{ColourText.ToHex(l)}\"{Opacity(l.A)}/>\n");
        }

        svg.Append(CultureInfo.InvariantCulture, $"<path fill=\"{ColourText.ToHex(dark)}\"{Opacity(dark.A)} d=\"");
        bool first = true;
        for (int y = 0; y < matrix.Height; y++)
        {
            if ((y & 31) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            int x = 0;
            while (x < matrix.Width)
            {
                if (!matrix[x, y])
                {
                    x++;
                    continue;
                }

                int start = x;
                while (x < matrix.Width && matrix[x, y])
                {
                    x++;
                }

                if (!first)
                {
                    svg.Append(' ');
                }

                first = false;
                svg.Append(CultureInfo.InvariantCulture, $"M{start + layout.QuietZone},{y + layout.QuietZone}h{x - start}v1h-{x - start}z");
            }
        }

        svg.Append("\"/>\n</svg>\n");
        return svg.ToString();
    }

    private static string Opacity(byte alpha) =>
        alpha == 255 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $" fill-opacity=\"{alpha / 255.0:0.####}\"");

    private static string EscapeTitle(string title)
    {
        StringBuilder text = new(title.Length);
        foreach (char c in title)
        {
            switch (c)
            {
                case '&':
                    text.Append("&amp;");
                    break;
                case '<':
                    text.Append("&lt;");
                    break;
                case '>':
                    text.Append("&gt;");
                    break;
                case '"':
                    text.Append("&quot;");
                    break;
                case '\'':
                    text.Append("&apos;");
                    break;
                default:
                    if (char.IsControl(c) && c != '\t' && c != '\n' && c != '\r')
                    {
                        throw new ArgumentException("Title contains a control character XML can't hold.", nameof(title));
                    }

                    text.Append(c);
                    break;
            }
        }

        return text.ToString();
    }
}
