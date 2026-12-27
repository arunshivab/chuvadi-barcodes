using System;

namespace Chuvadi.Barcodes.ErrorCorrection;

/// <summary>Computes Reed–Solomon check codewords over <see cref="GaloisField256"/>.</summary>
/// <remarks>
/// Generator polynomial g(x) = (x − α^0)(x − α^1)…(x − α^(n−1)); the check codewords are the
/// remainder of m(x)·x^n divided by g(x). Source: Thonky QR tutorial, "Error Correction
/// Coding". Derived here: expanding the product one factor at a time, and the remainder by
/// schoolbook long division.
/// </remarks>
internal static class ReedSolomonEncoder
{
    /// <summary>Returns the generator coefficients for <paramref name="checkCount"/> check codewords, highest power first (leading 1 omitted).</summary>
    public static byte[] Generator(int checkCount)
    {
        // coefficients[i] multiplies x^(checkCount - 1 - i); the implicit leading term is x^checkCount.
        byte[] product = new byte[checkCount + 1];
        product[0] = 1;
        int degree = 0;
        for (int root = 0; root < checkCount; root++)
        {
            byte alpha = GaloisField256.Exp(root);

            // Multiply the current product (degree `degree`) by (x + alpha); subtraction is XOR.
            degree++;
            for (int i = degree; i >= 1; i--)
            {
                product[i] ^= GaloisField256.Multiply(product[i - 1], alpha);
            }
        }

        return product.AsSpan(1).ToArray();
    }

    /// <summary>Writes the check codewords of <paramref name="data"/> into <paramref name="check"/>.</summary>
    public static void Compute(ReadOnlySpan<byte> data, Span<byte> check)
    {
        int n = check.Length;
        byte[] generator = Generator(n);
        byte[] work = new byte[data.Length + n];
        data.CopyTo(work);
        for (int i = 0; i < data.Length; i++)
        {
            byte lead = work[i];
            if (lead == 0)
            {
                continue;
            }

            for (int j = 0; j < n; j++)
            {
                work[i + 1 + j] ^= GaloisField256.Multiply(generator[j], lead);
            }
        }

        work.AsSpan(data.Length, n).CopyTo(check);
    }
}
