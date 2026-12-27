namespace Chuvadi.Barcodes.QrFamily;

/// <summary>The eight QR Code data-mask conditions (row i, column j; a module is flipped when the condition holds).</summary>
/// <remarks>Source: Thonky tutorial, "Data Masking" (mask pattern formulas).</remarks>
internal static class QrMasks
{
    public static bool Flips(int mask, int i, int j) => mask switch
    {
        0 => (i + j) % 2 == 0,
        1 => i % 2 == 0,
        2 => j % 3 == 0,
        3 => (i + j) % 3 == 0,
        4 => ((i / 2) + (j / 3)) % 2 == 0,
        5 => ((i * j) % 2) + ((i * j) % 3) == 0,
        6 => (((i * j) % 2) + ((i * j) % 3)) % 2 == 0,
        _ => (((i + j) % 2) + ((i * j) % 3)) % 2 == 0,
    };

    /// <summary>Flips every non-reserved module where the mask condition holds.</summary>
    public static void Apply(ModuleGrid grid, int mask)
    {
        int n = grid.Size;
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (!grid.IsReserved(i, j) && Flips(mask, i, j))
                {
                    grid.Flip(i, j);
                }
            }
        }
    }
}
