using System;
using System.Threading;
using Chuvadi.Barcodes.Imaging;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Rendering.Tests;

/// <summary>
/// Every renderer must draw a rectangular grid as a rectangle (Auditor-2 S-1, D-1099): width from
/// <see cref="BitMatrix.Width"/>, height from <see cref="BitMatrix.Height"/>, every module where it
/// belongs. The grids are wide (18 x 8) and tall (8 x 18), with a pattern that differs in every
/// row and column, so a swapped or squared axis shows.
/// </summary>
public sealed class RectangularMatrixTests
{
    public static TheoryData<int, int> Shapes() => new() { { 18, 8 }, { 8, 18 }, { 48, 16 }, { 1, 5 } };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void RasterDrawsEveryModuleOfARectangle(int width, int height)
    {
        BitMatrix matrix = Pattern(width, height);
        LuminanceImage image = RasterRenderer.Render(matrix, 2, new RasterRenderOptions { ModuleSize = 3 }, CancellationToken.None);

        image.Width.Should().Be((width + 4) * 3);
        image.Height.Should().Be((height + 4) * 3);
        AssertPixels(image, matrix, quiet: 2, moduleSize: 3);
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void PngDrawsEveryModuleOfARectangle(int width, int height)
    {
        BitMatrix matrix = Pattern(width, height);
        byte[] png = PngRenderer.Render(matrix, 1, new PngRenderOptions { ModuleSize = 2 }, CancellationToken.None);

        ImageInfo info = PngReader.ReadInfo(png);
        info.Width.Should().Be((width + 2) * 2);
        info.Height.Should().Be((height + 2) * 2);
        LuminanceImage image = PngReader.ReadLuminance(png);
        AssertPixels(image, matrix, quiet: 1, moduleSize: 2);
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void SvgSizesAndDrawsARectangle(int width, int height)
    {
        BitMatrix matrix = Pattern(width, height);
        string svg = SvgRenderer.Render(matrix, 1, new SvgRenderOptions { ModuleSize = 5 }, CancellationToken.None);

        int totalX = width + 2;
        int totalY = height + 2;
        svg.Should().Contain($"width=\"{totalX * 5}\" height=\"{totalY * 5}\" viewBox=\"0 0 {totalX} {totalY}\"");
        svg.Should().Contain($"<rect width=\"{totalX}\" height=\"{totalY}\"");

        // The last row's run starts at the quiet zone below the grid, never past it.
        svg.Should().Contain($",{height}h", "the bottom row is drawn at y = quiet + height - 1");
        svg.Should().NotContain($",{height + 1}h", "nothing is drawn in the bottom quiet zone");
        DarkFromSvg(svg, totalX, totalY).Should().Be(Expected(matrix, 1, totalX, totalY));
    }

    [Fact]
    public void PixelLimitUsesWidthTimesHeight()
    {
        BitMatrix matrix = Pattern(48, 16);
        long exact = (48 + 2) * (16 + 2);
        RenderLimits fits = RenderLimits.Default with { MaxPixels = exact };
        RasterRenderer.Render(matrix, 1, new RasterRenderOptions { ModuleSize = 1, Limits = fits }, CancellationToken.None)
            .Height.Should().Be(18);

        RenderLimits tooSmall = RenderLimits.Default with { MaxPixels = exact - 1 };
        Action over = () => PngRenderer.Render(matrix, 1, new PngRenderOptions { ModuleSize = 1, Limits = tooSmall }, CancellationToken.None);
        over.Should().Throw<BarcodeLimitExceededException>().Which.Actual.Should().Be(exact);
    }

    // Dark where (x * 7 + y * 3 + x * y) % 5 == 0, plus all four corners, so each row and column differ.
    private static BitMatrix Pattern(int width, int height)
    {
        byte[] cells = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool corner = (x == 0 || x == width - 1) && (y == 0 || y == height - 1);
                cells[(y * width) + x] = corner || ((x * 7) + (y * 3) + (x * y)) % 5 == 0 ? (byte)1 : (byte)0;
            }
        }

        return new BitMatrix(width, height, cells);
    }

    private static void AssertPixels(LuminanceImage image, BitMatrix matrix, int quiet, int moduleSize)
    {
        ReadOnlySpan<byte> pixels = image.Pixels.Span;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                int mx = (x / moduleSize) - quiet;
                int my = (y / moduleSize) - quiet;
                bool dark = mx >= 0 && my >= 0 && mx < matrix.Width && my < matrix.Height && matrix[mx, my];
                bool drawn = pixels[(y * image.Stride) + x] < 128;
                drawn.Should().Be(dark, $"pixel ({x}, {y}) is module ({mx}, {my})");
            }
        }
    }

    private static string Expected(BitMatrix matrix, int quiet, int totalX, int totalY)
    {
        char[] grid = new char[totalX * totalY];
        for (int y = 0; y < totalY; y++)
        {
            for (int x = 0; x < totalX; x++)
            {
                int mx = x - quiet;
                int my = y - quiet;
                bool dark = mx >= 0 && my >= 0 && mx < matrix.Width && my < matrix.Height && matrix[mx, my];
                grid[(y * totalX) + x] = dark ? '#' : '.';
            }
        }

        return new string(grid);
    }

    // Replays the path's "Mx,yhNv1h-Nz" runs onto a grid of the SVG's own size.
    private static string DarkFromSvg(string svg, int totalX, int totalY)
    {
        char[] grid = new char[totalX * totalY];
        Array.Fill(grid, '.');
        int d = svg.IndexOf(" d=\"", StringComparison.Ordinal) + 4;
        string path = svg[d..svg.IndexOf('"', d)];
        foreach (string run in path.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int comma = run.IndexOf(',', StringComparison.Ordinal);
            int h = run.IndexOf('h', StringComparison.Ordinal);
            int v = run.IndexOf('v', StringComparison.Ordinal);
            int x = int.Parse(run.AsSpan(1, comma - 1), provider: System.Globalization.CultureInfo.InvariantCulture);
            int y = int.Parse(run.AsSpan(comma + 1, h - comma - 1), provider: System.Globalization.CultureInfo.InvariantCulture);
            int n = int.Parse(run.AsSpan(h + 1, v - h - 1), provider: System.Globalization.CultureInfo.InvariantCulture);
            for (int i = 0; i < n; i++)
            {
                grid[(y * totalX) + x + i] = '#';
            }
        }

        return new string(grid);
    }
}
