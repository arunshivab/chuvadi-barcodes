using System;
using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.ErrorCorrection;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Tests;

/// <summary>Errors-and-erasures decoding against the encoder, at and beyond capacity.</summary>
public sealed class ReedSolomonDecoderTests
{
    public static TheoryData<int, int> Shapes() => new()
    {
        { 19, 7 }, { 16, 10 }, { 13, 13 }, { 9, 17 }, { 34, 10 }, { 116, 30 }, { 15, 30 }, { 122, 30 }, { 2, 5 }, { 3, 2 },
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void CorrectsEverythingWithinCapacity(int dataCount, int checkCount)
    {
        Random random = new((dataCount * 1000) + checkCount);
        for (int round = 0; round < 400; round++)
        {
            byte[] original = Codeword(random, dataCount, checkCount);
            // With erasures, ErasureReserve check codewords stay unused (TRACE §15).
            int erasures = random.Next(Math.Max(0, checkCount - ReedSolomonDecoder.ErasureReserve) + 1);
            int keep = erasures > 0 ? ReedSolomonDecoder.ErasureReserve : 0;
            int errors = random.Next(((checkCount - keep - erasures) / 2) + 1);
            (byte[] received, int[] erased) = Damage(random, original, errors, erasures);
            ReedSolomonOutcome outcome = ReedSolomonDecoder.Correct(received, checkCount, erased, 0);
            outcome.Success.Should().BeTrue($"t={errors}, e={erasures}");
            received.Should().Equal(original);
            outcome.Erasures.Should().BeOneOf(0, erasures); // 0 when the received block happens to be clean
            outcome.Errors.Should().BeLessThanOrEqualTo(errors);
        }
    }

    /// <summary>
    /// T5 (TRACE §15): erasures alone could use every check codeword, and then any received word
    /// "decodes". With erasures, at least <see cref="ReedSolomonDecoder.ErasureReserve"/> check
    /// codewords must stay unused, or the block fails, however the erased bytes are filled.
    /// </summary>
    [Theory]
    [InlineData(20, 20)]
    [InlineData(16, 26)]
    [InlineData(10, 7)]
    public void ErasuresKeepAVerificationReserve(int dataCount, int checkCount)
    {
        Random random = new(dataCount + (31 * checkCount));
        for (int round = 0; round < 200; round++)
        {
            byte[] original = Codeword(random, dataCount, checkCount);

            // Too many erasures: the block fails, and is left unchanged.
            int tooMany = checkCount - ReedSolomonDecoder.ErasureReserve + 1 + random.Next(ReedSolomonDecoder.ErasureReserve);
            (byte[] received, int[] erased) = Damage(random, original, 0, Math.Min(tooMany, checkCount));
            foreach (int position in erased)
            {
                // Every erased byte really wrong (an untouched one could leave a valid codeword, which is rightly accepted).
                received[position] = (byte)(original[position] ^ (1 + random.Next(255)));
            }

            byte[] before = (byte[])received.Clone();
            ReedSolomonDecoder.Correct(received, checkCount, erased, 0).Success.Should().BeFalse();
            received.Should().Equal(before);

            // Exactly at the reserve: corrected.
            int allowed = checkCount - ReedSolomonDecoder.ErasureReserve;
            if (allowed > 0)
            {
                (received, erased) = Damage(random, original, 0, allowed);
                ReedSolomonDecoder.Correct(received, checkCount, erased, 0).Success.Should().BeTrue();
                received.Should().Equal(original);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void NeverReturnsAnInvalidCodewordBeyondCapacity(int dataCount, int checkCount)
    {
        Random random = new((dataCount * 7919) + checkCount);
        int wrong = 0;
        for (int round = 0; round < 400; round++)
        {
            byte[] original = Codeword(random, dataCount, checkCount);
            int erasures = random.Next(checkCount / 2);
            int errors = ((checkCount - erasures) / 2) + 1 + random.Next(3);
            if (errors + erasures > dataCount + checkCount)
            {
                continue;
            }

            (byte[] received, int[] erased) = Damage(random, original, errors, erasures);
            byte[] before = (byte[])received.Clone();
            ReedSolomonOutcome outcome = ReedSolomonDecoder.Correct(received, checkCount, erased, 0);
            if (outcome.Success)
            {
                // A miscorrection to another valid codeword is possible; it must still be valid.
                IsCodeword(received, checkCount).Should().BeTrue();
                wrong += received.SequenceEqual(original) ? 0 : 1;
            }
            else
            {
                received.Should().Equal(before, "a failed block is left unchanged");
            }
        }

        _ = wrong;
    }

    [Fact]
    public void ReservedCodewordsNarrowTheAcceptanceRule()
    {
        // Version 1-M: 10 check codewords, p = 2 → at most 4 errors accepted (2t ≤ 8).
        Random random = new(5);
        byte[] original = Codeword(random, 16, 10);
        (byte[] four, int[] none) = Damage(random, original, 4, 0);
        ReedSolomonDecoder.Correct(four, 10, none, 2).Success.Should().BeTrue();
        four.Should().Equal(original);
        (byte[] five, _) = Damage(new Random(6), original, 5, 0);
        byte[] copy = (byte[])five.Clone();
        ReedSolomonDecoder.Correct(five, 10, [], 2).Success.Should().BeFalse();
        five.Should().Equal(copy);
        ReedSolomonDecoder.Correct(copy, 10, [], 0).Success.Should().BeTrue("5 errors fit 10 codewords without reservation");
    }

    [Fact]
    public void ReportsACleanBlock()
    {
        byte[] block = Codeword(new Random(1), 19, 7);
        ReedSolomonDecoder.Correct(block, 7, [], 3).Should().Be(new ReedSolomonOutcome(true, 0, 0));
    }

    private static byte[] Codeword(Random random, int dataCount, int checkCount)
    {
        byte[] block = new byte[dataCount + checkCount];
        random.NextBytes(block.AsSpan(0, dataCount));
        ReedSolomonEncoder.Compute(block.AsSpan(0, dataCount), block.AsSpan(dataCount));
        return block;
    }

    private static (byte[] Received, int[] Erased) Damage(Random random, byte[] original, int errors, int erasures)
    {
        byte[] received = (byte[])original.Clone();
        List<int> positions = Enumerable.Range(0, received.Length).OrderBy(_ => random.Next()).Take(errors + erasures).ToList();
        for (int k = 0; k < errors; k++)
        {
            received[positions[k]] ^= (byte)(1 + random.Next(255));
        }

        int[] erased = positions.Skip(errors).ToArray();
        foreach (int p in erased)
        {
            if (random.Next(2) == 0)
            {
                received[p] = (byte)random.Next(256);
            }
        }

        return (received, erased);
    }

    private static bool IsCodeword(byte[] block, int checkCount)
    {
        byte[] check = new byte[checkCount];
        ReedSolomonEncoder.Compute(block.AsSpan(0, block.Length - checkCount), check);
        return check.AsSpan().SequenceEqual(block.AsSpan(block.Length - checkCount));
    }
}
