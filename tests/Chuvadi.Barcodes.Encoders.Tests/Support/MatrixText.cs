using System.Collections.Generic;
using System.Text;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

internal static class MatrixText
{
    public static string Of(BitMatrix matrix) => matrix.ToString();

    public static string Of(IReadOnlyList<string> rows) => string.Join('\n', rows);

    /// <summary>Lists the first few differing modules, for readable failures.</summary>
    public static string Diff(BitMatrix actual, IReadOnlyList<string> expected)
    {
        StringBuilder text = new();
        if (actual.Height != expected.Count || actual.Width != expected[0].Length)
        {
            return $"size {actual.Width}x{actual.Height}, expected {expected[0].Length}x{expected.Count}";
        }

        int shown = 0;
        int total = 0;
        for (int y = 0; y < actual.Height; y++)
        {
            for (int x = 0; x < actual.Width; x++)
            {
                if (actual[x, y] != (expected[y][x] == '1'))
                {
                    total++;
                    if (shown++ < 12)
                    {
                        text.Append($"({x},{y}) ");
                    }
                }
            }
        }

        return $"{total} modules differ: {text}";
    }
}
