using System;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>
/// A systematic Reed–Solomon encoder over GF(2^8) for any field polynomial and first root, kept
/// apart from the QR family's shared field, which stays as it is.
/// </summary>
/// <remarks>
/// Algebra only; no symbology's parameters are written here. The generator is
/// g(x) = (x − 2^f)(x − 2^(f+1))…(x − 2^(f+n−1)), and the check codewords are the remainder of
/// d(x)·x^n divided by g(x), so every root of g is a root of data followed by check.
/// </remarks>
internal sealed class ReedSolomonCode
{
    private const int GroupOrder = 255;

    private readonly byte[] _antilog = new byte[GroupOrder];
    private readonly byte[] _log = new byte[256];
    private readonly int _firstRoot;

    /// <summary>Creates a code.</summary>
    /// <param name="fieldPolynomial">The field polynomial, the x^8 term included. Powers of 2 must reach all 255 non-zero elements.</param>
    /// <param name="firstRoot">The exponent of the generator's first root, 0 to 254.</param>
    /// <exception cref="ArgumentException">2 does not generate the field.</exception>
    public ReedSolomonCode(int fieldPolynomial, int firstRoot)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(fieldPolynomial, 0x100);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fieldPolynomial, 0x1FF);
        ArgumentOutOfRangeException.ThrowIfNegative(firstRoot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(firstRoot, GroupOrder);
        _firstRoot = firstRoot;

        int element = 1;
        for (int exponent = 0; exponent < GroupOrder; exponent++)
        {
            _antilog[exponent] = (byte)element;
            _log[element] = (byte)exponent;
            element <<= 1;
            if (element > 0xFF)
            {
                element ^= fieldPolynomial;
            }

            // The powers must come back to 1 after exactly 255 steps: not sooner, and not never.
            if ((element == 1) != (exponent == GroupOrder - 1))
            {
                throw new ArgumentException("2 does not generate the field of this polynomial.", nameof(fieldPolynomial));
            }
        }
    }

    /// <summary>Multiplies two field elements.</summary>
    public byte Multiply(byte a, byte b) =>
        a == 0 || b == 0 ? (byte)0 : _antilog[(_log[a] + _log[b]) % GroupOrder];

    /// <summary>Writes the check codewords of <paramref name="data"/> into <paramref name="check"/>, highest power first.</summary>
    /// <param name="data">The data codewords, highest power first; at least one.</param>
    /// <param name="check">Receives the check codewords; at least one. Data and check together are at most 255.</param>
    /// <exception cref="ArgumentException">A length is out of range.</exception>
    public void Compute(ReadOnlySpan<byte> data, Span<byte> check)
    {
        if (data.IsEmpty || check.IsEmpty || data.Length + check.Length > GroupOrder)
        {
            throw new ArgumentException("A block needs data and check codewords, 255 at most together.", nameof(check));
        }

        byte[] generator = Generator(check.Length);

        // Feedback division: `check` always holds the remainder of the data read so far, times x^n.
        check.Clear();
        foreach (byte codeword in data)
        {
            byte quotient = (byte)(codeword ^ check[0]);
            for (int i = 0; i < check.Length - 1; i++)
            {
                check[i] = (byte)(check[i + 1] ^ Multiply(quotient, generator[i]));
            }

            check[^1] = Multiply(quotient, generator[^1]);
        }
    }

    // Coefficients of g(x) from x^(degree-1) down to x^0; the leading 1 is left out.
    private byte[] Generator(int degree)
    {
        byte[] lower = new byte[degree];
        for (int factor = 0; factor < degree; factor++)
        {
            // Multiply the monic polynomial of degree `factor` by (x + root).
            byte root = _antilog[(_firstRoot + factor) % GroupOrder];
            byte above = 1;
            for (int i = 0; i <= factor; i++)
            {
                byte current = lower[i];
                lower[i] = (byte)(current ^ Multiply(above, root));
                above = current;
            }
        }

        return lower;
    }
}
