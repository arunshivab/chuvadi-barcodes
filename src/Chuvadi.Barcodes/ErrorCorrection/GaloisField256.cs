namespace Chuvadi.Barcodes.ErrorCorrection;

/// <summary>
/// Arithmetic in GF(2^8) as used by QR Code: field polynomial x^8 + x^4 + x^3 + x^2 + 1
/// (0x11D, decimal 285), primitive element 2.
/// </summary>
/// <remarks>Source: Thonky QR tutorial, "Error Correction Coding" (log/antilog tables built
/// from 285). The tables are generated here, not copied.</remarks>
internal static class GaloisField256
{
    private const int FieldPolynomial = 0x11D;

    // Antilog: Power[k] = 2^k for k in 0..509 (doubled so products need no modulo).
    private static readonly byte[] Power = BuildPowers();

    // Log: Exponent[v] = k with 2^k = v, for v in 1..255. Exponent[0] is unused.
    private static readonly int[] Exponent = BuildExponents();

    /// <summary>Returns 2 raised to <paramref name="k"/> (k ≥ 0).</summary>
    public static byte Exp(int k) => Power[k % 255];

    /// <summary>Returns the discrete logarithm of a non-zero element.</summary>
    public static int Log(byte value) => Exponent[value];

    /// <summary>Multiplies two field elements.</summary>
    public static byte Multiply(byte a, byte b)
    {
        if (a == 0 || b == 0)
        {
            return 0;
        }

        return Power[Exponent[a] + Exponent[b]];
    }

    /// <summary>Divides <paramref name="a"/> by a non-zero <paramref name="b"/>.</summary>
    public static byte Divide(byte a, byte b)
    {
        if (a == 0)
        {
            return 0;
        }

        return Power[Exponent[a] + 255 - Exponent[b]];
    }

    private static byte[] BuildPowers()
    {
        byte[] powers = new byte[510];
        int value = 1;
        for (int k = 0; k < powers.Length; k++)
        {
            powers[k] = (byte)value;
            value <<= 1;
            if (value > 0xFF)
            {
                value ^= FieldPolynomial;
            }
        }

        return powers;
    }

    private static int[] BuildExponents()
    {
        int[] exponents = new int[256];
        for (int k = 0; k < 255; k++)
        {
            exponents[Power[k]] = k;
        }

        return exponents;
    }
}
