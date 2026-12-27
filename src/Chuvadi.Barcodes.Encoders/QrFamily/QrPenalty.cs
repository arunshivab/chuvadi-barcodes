using System;
using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Penalty score of a finished QR symbol, used to choose the automatic mask.</summary>
/// <remarks>
/// Rules from Thonky tutorial "Data Masking" (prose), with the rule-3 reading recorded in
/// D-018 (verified against Zint): 1) every run of five or more same-colour modules in a row or
/// column scores 3 plus 1 per module beyond five; 2) every 2×2 same-colour square scores 3,
/// overlaps included; 3) every 1:1:3:1:1 dark-light pattern (1011101) with four light modules
/// on at least one side scores 40, modules outside the symbol counting as light; 4) 10 points
/// per whole 5% the dark proportion lies away from 50%.
/// </remarks>
internal static class QrPenalty
{
    public static int Score(ModuleGrid grid)
    {
        int n = grid.Size;
        ReadOnlySpan<byte> cells = grid.Cells;
        int total = 0;

        for (int line = 0; line < n; line++)
        {
            total += ScoreLine(cells, n, line, horizontal: true);
            total += ScoreLine(cells, n, line, horizontal: false);
        }

        for (int i = 0; i < n - 1; i++)
        {
            for (int j = 0; j < n - 1; j++)
            {
                byte c = cells[(i * n) + j];
                if (cells[(i * n) + j + 1] == c && cells[((i + 1) * n) + j] == c && cells[((i + 1) * n) + j + 1] == c)
                {
                    total += 3;
                }
            }
        }

        total += BalanceScore(grid.CountDark(), n * n);
        return total;
    }

    /// <summary>Rule 4: 10 × floor(|dark% − 50| / 5), computed exactly in integers.</summary>
    internal static int BalanceScore(int dark, int modules)
    {
        // |100·dark/modules − 50| / 5 = |20·dark − 10·modules| / modules.
        int deviation = Math.Abs((20 * dark) - (10 * modules));
        return 10 * (deviation / modules);
    }

    private static int ScoreLine(ReadOnlySpan<byte> cells, int n, int line, bool horizontal)
    {
        int score = 0;
        int run = 0;
        byte previous = 2;
        for (int k = 0; k < n; k++)
        {
            byte c = At(cells, n, line, k, horizontal);
            if (c == previous)
            {
                run++;
            }
            else
            {
                score += RunScore(run);
                run = 1;
                previous = c;
            }
        }

        score += RunScore(run);

        // Rule 3: dark-light-dark-dark-dark-light-dark starting at k, light padding outside.
        for (int k = 0; k + 7 <= n; k++)
        {
            if (At(cells, n, line, k, horizontal) == 1 && At(cells, n, line, k + 1, horizontal) == 0
                && At(cells, n, line, k + 2, horizontal) == 1 && At(cells, n, line, k + 3, horizontal) == 1
                && At(cells, n, line, k + 4, horizontal) == 1 && At(cells, n, line, k + 5, horizontal) == 0
                && At(cells, n, line, k + 6, horizontal) == 1
                && (LightSpan(cells, n, line, k - 4, horizontal) || LightSpan(cells, n, line, k + 7, horizontal)))
            {
                score += 40;
            }
        }

        return score;
    }

    private static int RunScore(int run) => run >= 5 ? run - 2 : 0;

    private static bool LightSpan(ReadOnlySpan<byte> cells, int n, int line, int start, bool horizontal)
    {
        for (int k = start; k < start + 4; k++)
        {
            if (k >= 0 && k < n && At(cells, n, line, k, horizontal) != 0)
            {
                return false;
            }
        }

        return true;
    }

    private static byte At(ReadOnlySpan<byte> cells, int n, int line, int k, bool horizontal) =>
        horizontal ? cells[(line * n) + k] : cells[(k * n) + line];
}
