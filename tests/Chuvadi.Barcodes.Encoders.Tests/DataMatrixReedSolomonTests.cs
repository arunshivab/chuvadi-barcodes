using System;
using System.Linq;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using Chuvadi.Barcodes.ErrorCorrection;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Reed–Solomon over any GF(2^8), checked by algebra only: no expected value comes from a barcode source or tool.</summary>
public sealed class DataMatrixReedSolomonTests
{
    // Degree-8 polynomials for which 2 generates all 255 non-zero elements, found here by stepping
    // bit by bit. Theory gives phi(255) / 8 = 16 of them.
    private static readonly int[] Primitive = [.. Enumerable.Range(0x100, 0x100).Where(p => OrderOfTwo(p) == 255)];

    public static TheoryData<int, int> Codes()
    {
        TheoryData<int, int> data = [];
        foreach (int polynomial in Primitive)
        {
            data.Add(polynomial, 0);
            data.Add(polynomial, 1);
        }

        return data;
    }

    [Fact]
    public void ThereAreSixteenUsableFieldPolynomials() => Primitive.Should().HaveCount(16);

    [Fact]
    public void ExactlyTheUsablePolynomialsAreAccepted()
    {
        for (int polynomial = 0; polynomial < 0x400; polynomial++)
        {
            Action create = () => _ = new ReedSolomonCode(polynomial, 0);
            if (Primitive.Contains(polynomial))
            {
                create.Should().NotThrow($"0x{polynomial:X} is primitive");
            }
            else
            {
                create.Should().Throw<ArgumentException>($"0x{polynomial:X} is not");
            }
        }
    }

    [Fact]
    public void MultiplicationMatchesShiftAndAddForEveryPair()
    {
        foreach (int polynomial in Primitive)
        {
            ReedSolomonCode code = new(polynomial, 0);
            int wrong = 0;
            for (int a = 0; a < 256; a++)
            {
                for (int b = 0; b < 256; b++)
                {
                    wrong += code.Multiply((byte)a, (byte)b) == SlowMultiply(a, b, polynomial) ? 0 : 1;
                }
            }

            wrong.Should().Be(0, $"field 0x{polynomial:X}");
        }
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void EveryRootOfTheGeneratorIsARootOfTheWholeBlock(int polynomial, int firstRoot)
    {
        ReedSolomonCode code = new(polynomial, firstRoot);
        Random random = new(20261228);
        for (int checkLength = 1; checkLength <= 100; checkLength++)
        {
            byte[] block = new byte[Math.Min(255, checkLength + 1 + random.Next(150))];
            int dataLength = block.Length - checkLength;
            random.NextBytes(block.AsSpan(0, dataLength));
            code.Compute(block.AsSpan(0, dataLength), block.AsSpan(dataLength));

            int root = 1;
            for (int i = 0; i < firstRoot; i++)
            {
                root = SlowMultiply(root, 2, polynomial);
            }

            for (int i = 0; i < checkLength; i++)
            {
                int value = 0;
                foreach (byte codeword in block)
                {
                    value = SlowMultiply(value, root, polynomial) ^ codeword;
                }

                value.Should().Be(0, $"root {i} of {checkLength}, field 0x{polynomial:X}");
                root = SlowMultiply(root, 2, polynomial);
            }
        }
    }

    [Fact]
    public void AgreesWithTheQrEncoderInItsField()
    {
        ReedSolomonCode code = new(0x11D, 0);
        Random random = new(7);
        for (int checkLength = 1; checkLength <= 68; checkLength++)
        {
            byte[] data = new byte[1 + random.Next(120)];
            random.NextBytes(data);
            byte[] ours = new byte[checkLength];
            byte[] qr = new byte[checkLength];
            code.Compute(data, ours);
            ReedSolomonEncoder.Compute(data, qr);
            ours.Should().Equal(qr);
        }
    }

    [Fact]
    public void ZeroDataGivesZeroCheckAndOldContentIsOverwritten()
    {
        byte[] check = [1, 2, 3, 4, 5];
        new ReedSolomonCode(Primitive[0], 1).Compute(new byte[10], check);
        check.Should().OnlyContain(b => b == 0);
    }

    [Theory]
    [InlineData(200, 56)]
    [InlineData(10, 0)]
    [InlineData(0, 5)]
    public void ImpossibleBlockLengthsAreRejected(int dataLength, int checkLength)
    {
        ReedSolomonCode code = new(Primitive[0], 1);
        Action compute = () => code.Compute(new byte[dataLength], new byte[checkLength]);
        compute.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(255)]
    public void FirstRootOutOfRangeIsRejected(int firstRoot)
    {
        Action create = () => _ = new ReedSolomonCode(Primitive[0], firstRoot);
        create.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static int SlowMultiply(int a, int b, int polynomial)
    {
        int product = 0;
        for (int bit = 7; bit >= 0; bit--)
        {
            product <<= 1;
            product = (product & 0x100) != 0 ? product ^ polynomial : product;
            product ^= ((b >> bit) & 1) != 0 ? a : 0;
        }

        return product;
    }

    private static int OrderOfTwo(int polynomial)
    {
        int value = 1;
        for (int power = 1; power <= 255; power++)
        {
            value <<= 1;
            value = (value & 0x100) != 0 ? value ^ polynomial : value;
            if (value == 1)
            {
                return power;
            }
        }

        return 0;
    }
}
