using System;

namespace Chuvadi.Barcodes.ErrorCorrection;

/// <summary>Corrects errors and erasures in one Reed–Solomon block over GF(256).</summary>
/// <remarks>
/// <para>
/// The code is the one <see cref="ReedSolomonEncoder"/> produces: a block of N codewords,
/// first byte = coefficient of x^(N−1), whose polynomial c(x) is divisible by the generator
/// with roots α^0 … α^(n−1), n = check codewords. The steps are written from the algebra
/// (TRACE §10), in this order:
/// </para>
/// <list type="number">
/// <item>Syndromes S_i = r(α^i), i = 0 … n − 1. All zero: no error.</item>
/// <item>Position j (0 = first byte) has locator X = α^(N−1−j). Erasures give
/// Γ(x) = Π (1 + X_k x).</item>
/// <item>The error-and-erasure locator Λ(x) is the shortest linear recurrence generating the
/// syndromes, found by Massey's shift-register synthesis started from Γ (so the erasures are
/// already in it), over syndromes e … n − 1.</item>
/// <item>Roots of Λ found by trying every position (Λ(X⁻¹) = 0). If the number of roots is
/// not deg Λ, or a root lies outside the block, the block is uncorrectable.</item>
/// <item>Values from Ω(x) = S(x)·Λ(x) mod x^n (Forney): e_j = X_j · Ω(X_j⁻¹) / Λ′(X_j⁻¹);
/// in characteristic 2 the formal derivative keeps only the odd-power terms.</item>
/// <item>The syndromes of the corrected block are recomputed and must all be zero.</item>
/// </list>
/// <para>
/// The caller's acceptance rule (Rule 5 B-47a, misdecode protection) is
/// 2 × errors + erasures ≤ n − p, and ≤ n − max(p, <see cref="ErasureReserve"/>) when there are erasures.
/// </para>
/// </remarks>
internal static class ReedSolomonDecoder
{
    /// <summary>
    /// Check codewords that must stay unused whenever erasures are given (TRACE §15, Rule 5 T5-1):
    /// a block is accepted only if 2 × errors + erasures ≤ n − max(p, 4). Each erasure spends one
    /// check codeword and each error two; without a reserve, erasures alone can use every check
    /// codeword, and then any received word "decodes". With 4 left over, a random word passes with
    /// probability about 256⁻⁴ per block. Errors-only decoding keeps the p rule.
    /// </summary>
    public const int ErasureReserve = 4;

    /// <summary>Corrects <paramref name="block"/> in place.</summary>
    /// <param name="block">Data then check codewords.</param>
    /// <param name="checkCount">Number of check codewords n.</param>
    /// <param name="erasures">Positions (0 = first byte) known to be unreliable.</param>
    /// <param name="reserved">Codewords kept back for misdecode protection, p.</param>
    /// <returns>The outcome; on failure the block is left unchanged.</returns>
    public static ReedSolomonOutcome Correct(Span<byte> block, int checkCount, ReadOnlySpan<int> erasures, int reserved)
    {
        int length = block.Length;
        if (checkCount <= 0 || checkCount >= length || length > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(checkCount));
        }

        Span<byte> syndromes = stackalloc byte[checkCount];
        if (!Syndromes(block, syndromes))
        {
            return new ReedSolomonOutcome(true, 0, 0);
        }

        int e = erasures.Length;

        // With erasures, keep at least ErasureReserve check codewords unused (TRACE §15).
        int keep = e > 0 ? Math.Max(reserved, ErasureReserve) : reserved;
        if (e > checkCount - keep)
        {
            return ReedSolomonOutcome.Failed;
        }

        // Γ(x) = Π (1 + X_k x); coefficient arrays are indexed by power of x.
        Span<byte> locator = stackalloc byte[checkCount + 2];
        Span<byte> previous = stackalloc byte[checkCount + 2];
        Span<byte> scratch = stackalloc byte[checkCount + 2];
        locator.Clear();
        locator[0] = 1;
        for (int k = 0; k < e; k++)
        {
            int position = erasures[k];
            if (position < 0 || position >= length)
            {
                throw new ArgumentOutOfRangeException(nameof(erasures));
            }

            byte x = GaloisField256.Exp(length - 1 - position);
            for (int d = k + 1; d >= 1; d--)
            {
                locator[d] ^= GaloisField256.Multiply(locator[d - 1], x);
            }
        }

        locator.CopyTo(previous);
        int degree = e; // L, the current recurrence length
        for (int r = e; r < checkCount; r++)
        {
            // Discrepancy between the recurrence's prediction and S_r.
            byte discrepancy = 0;
            for (int j = 0; j <= degree && j <= r; j++)
            {
                discrepancy ^= GaloisField256.Multiply(locator[j], syndromes[r - j]);
            }

            // previous ← x · previous (the shift that ages the last correction).
            for (int d = previous.Length - 1; d >= 1; d--)
            {
                previous[d] = previous[d - 1];
            }

            previous[0] = 0;
            if (discrepancy == 0)
            {
                continue;
            }

            // Λ_new = Λ − Δ · x · B.
            for (int d = 0; d < locator.Length; d++)
            {
                scratch[d] = (byte)(locator[d] ^ GaloisField256.Multiply(discrepancy, previous[d]));
            }

            if (2 * degree <= r + e)
            {
                // Length grows: B becomes the old Λ scaled by 1/Δ (it was already shifted above,
                // so store the unshifted old Λ; the next iteration shifts it).
                byte inverse = GaloisField256.Divide(1, discrepancy);
                for (int d = 0; d < locator.Length; d++)
                {
                    previous[d] = GaloisField256.Multiply(locator[d], inverse);
                }

                degree = r + 1 + e - degree;
            }

            scratch.CopyTo(locator);
        }

        int locatorDegree = Degree(locator);
        if (locatorDegree != degree || 2 * (degree - e) + e > checkCount - keep)
        {
            return ReedSolomonOutcome.Failed;
        }

        // Roots: every position j with Λ(X_j⁻¹) = 0.
        Span<int> positions = stackalloc int[locatorDegree];
        int found = 0;
        for (int j = 0; j < length && found <= locatorDegree; j++)
        {
            byte inverseX = GaloisField256.Exp(255 - ((length - 1 - j) % 255));
            if (Evaluate(locator[..(locatorDegree + 1)], inverseX) == 0)
            {
                if (found == locatorDegree)
                {
                    return ReedSolomonOutcome.Failed;
                }

                positions[found++] = j;
            }
        }

        if (found != locatorDegree)
        {
            return ReedSolomonOutcome.Failed;
        }

        // Ω(x) = S(x)·Λ(x) mod x^n.
        Span<byte> evaluator = stackalloc byte[checkCount];
        evaluator.Clear();
        for (int i = 0; i < checkCount; i++)
        {
            for (int j = 0; j <= locatorDegree && j <= i; j++)
            {
                evaluator[i] ^= GaloisField256.Multiply(syndromes[i - j], locator[j]);
            }
        }

        Span<byte> values = stackalloc byte[found];
        int errors = 0;
        for (int k = 0; k < found; k++)
        {
            int j = positions[k];
            byte x = GaloisField256.Exp(length - 1 - j);
            byte inverseX = GaloisField256.Divide(1, x);
            byte derivative = 0;
            byte power = 1; // (X⁻¹)^(d − 1) for odd d
            byte inverseSquare = GaloisField256.Multiply(inverseX, inverseX);
            for (int d = 1; d <= locatorDegree; d += 2)
            {
                derivative ^= GaloisField256.Multiply(locator[d], power);
                power = GaloisField256.Multiply(power, inverseSquare);
            }

            if (derivative == 0)
            {
                return ReedSolomonOutcome.Failed;
            }

            values[k] = GaloisField256.Divide(GaloisField256.Multiply(x, Evaluate(evaluator, inverseX)), derivative);
            if (values[k] != 0 && !Contains(erasures, j))
            {
                errors++;
            }
        }

        if ((2 * errors) + e > checkCount - keep)
        {
            return ReedSolomonOutcome.Failed;
        }

        for (int k = 0; k < found; k++)
        {
            block[positions[k]] ^= values[k];
        }

        if (Syndromes(block, syndromes))
        {
            for (int k = 0; k < found; k++)
            {
                block[positions[k]] ^= values[k];
            }

            return ReedSolomonOutcome.Failed;
        }

        return new ReedSolomonOutcome(true, errors, e);
    }

    /// <summary>Fills the syndromes; returns true if any is non-zero.</summary>
    private static bool Syndromes(ReadOnlySpan<byte> block, Span<byte> syndromes)
    {
        bool any = false;
        for (int i = 0; i < syndromes.Length; i++)
        {
            // Horner's rule with x = α^i, first byte = highest power.
            byte alpha = GaloisField256.Exp(i);
            byte value = 0;
            foreach (byte b in block)
            {
                value = (byte)(GaloisField256.Multiply(value, alpha) ^ b);
            }

            syndromes[i] = value;
            any |= value != 0;
        }

        return any;
    }

    /// <summary>Evaluates a polynomial given lowest power first.</summary>
    private static byte Evaluate(ReadOnlySpan<byte> polynomial, byte x)
    {
        byte value = 0;
        for (int d = polynomial.Length - 1; d >= 0; d--)
        {
            value = (byte)(GaloisField256.Multiply(value, x) ^ polynomial[d]);
        }

        return value;
    }

    private static int Degree(ReadOnlySpan<byte> polynomial)
    {
        for (int d = polynomial.Length - 1; d > 0; d--)
        {
            if (polynomial[d] != 0)
            {
                return d;
            }
        }

        return 0;
    }

    private static bool Contains(ReadOnlySpan<int> values, int value)
    {
        foreach (int v in values)
        {
            if (v == value)
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>The result of correcting one block.</summary>
/// <param name="Success">Whether the block is now a valid codeword under the acceptance rule.</param>
/// <param name="Errors">Codewords corrected that were not marked as erasures.</param>
/// <param name="Erasures">Erasures given.</param>
internal readonly record struct ReedSolomonOutcome(bool Success, int Errors, int Erasures)
{
    /// <summary>Gets the failed outcome.</summary>
    public static ReedSolomonOutcome Failed => new(false, 0, 0);
}
