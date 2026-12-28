using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Codewords for the encodations the approved sources describe (IDs: CLEANROOM.md section 4).</summary>
public sealed class DataMatrixCodewordWriterTests
{
    [Fact]
    public void AsciiAndPaddingMatchTheWikipediaExample()
    {
        DataMatrixCodewordWriter writer = new();
        writer.WriteAscii("Wikipedia"u8);
        writer.Pad(12);
        writer.ToArray().Should().Equal(88, 106, 108, 106, 113, 102, 101, 106, 98, 129, 251, 147);
    }

    [Fact]
    public void EveryDigitPairIsOneCodeword()
    {
        for (int pair = 0; pair < 100; pair++)
        {
            Ascii(Encoding.ASCII.GetBytes(pair.ToString("00", System.Globalization.CultureInfo.InvariantCulture))).Should().Equal((byte)(130 + pair));
        }

        Ascii("123"u8.ToArray()).Should().Equal(142, 52);
        Ascii("1a23"u8.ToArray()).Should().Equal(50, 98, 153);
    }

    [Fact]
    public void EveryByteHasItsAsciiForm()
    {
        for (int value = 0; value < 256; value++)
        {
            byte[] expected = value < 128 ? [(byte)(value + 1)] : [235, (byte)(value - 127)];
            Ascii([(byte)value]).Should().Equal(expected);
        }
    }

    [Fact]
    public void PadsStayInTheUsableRange()
    {
        DataMatrixCodewordWriter writer = new();
        writer.Pad(1558);
        byte[] pads = writer.ToArray();
        pads[0].Should().Be(129);
        pads.Skip(1).Should().OnlyContain(p => p >= 1 && p <= 254);
    }

    // DM-1's formula worked by hand: "ABC" = 14, 15, 16: 14*1600 + 15*40 + 16 + 1 = 23017 = 89*256 + 233.
    [Theory]
    [InlineData("C40", "ABC", 230)]
    [InlineData("Text", "abc", 239)]
    [InlineData("X12", "ABC", 238)]
    public void OneTripletMatchesTheFormula(string setName, string text, byte latch)
    {
        TripletSet set = Enum.Parse<TripletSet>(setName);
        DataMatrixCodewordWriter writer = new();
        writer.WriteTriplets(set, Encoding.ASCII.GetBytes(text));
        writer.ToArray().Should().Equal(latch, 89, 233, 254);
    }

    [Theory]
    [InlineData("C40")]
    [InlineData("Text")]
    public void EveryByteHasDistinctValuesThatDecodeByTheTable(string setName)
    {
        TripletSet set = Enum.Parse<TripletSet>(setName);
        for (int value = 0; value < 256; value++)
        {
            List<byte> values = [];
            TripletValues.TryAppend(set, (byte)value, values).Should().BeTrue();
            DecodeByTable(set, values).Should().Be(value, string.Join(' ', values));
        }
    }

    [Fact]
    public void X12HoldsExactlyItsFortyCharacters()
    {
        List<byte> values = [];
        string held = "";
        for (int value = 0; value < 256; value++)
        {
            held += TripletValues.TryAppend(TripletSet.X12, (byte)value, values) ? (char)value : "";
        }

        held.Should().Be("\r *0123456789>ABCDEFGHIJKLMNOPQRSTUVWXYZ");
        values.Should().Equal([0, 3, 1, .. Enumerable.Range(4, 10).Select(v => (byte)v), 2, .. Enumerable.Range(14, 26).Select(v => (byte)v)]);
    }

    [Theory]
    [InlineData("C40", "AB")]
    [InlineData("C40", "ABc")]
    [InlineData("X12", "ABc")]
    [InlineData("Text", "")]
    public void PartTripletsAndForeignCharactersAreRejected(string setName, string text)
    {
        TripletSet set = Enum.Parse<TripletSet>(setName);
        Action write = () => new DataMatrixCodewordWriter().WriteTriplets(set, Encoding.ASCII.GetBytes(text));
        write.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(249, 1)]
    [InlineData(250, 2)]
    [InlineData(1555, 2)]
    public void Base256LengthAndDataAreMaskedByPosition(int length, int lengthCodewords)
    {
        byte[] data = [.. Enumerable.Range(0, length).Select(i => (byte)(i * 7))];
        DataMatrixCodewordWriter writer = new();
        writer.WriteAscii("X"u8);
        writer.WriteBase256(data);
        byte[] all = writer.ToArray();
        all.Should().HaveCount(2 + lengthCodewords + length);
        all[1].Should().Be(231);
        byte[] plain = [.. all.Select((value, i) => (byte)(value - ((149 * (i + 1) % 255) + 1)))];
        int read = lengthCodewords == 1 ? plain[2] : ((plain[2] - 249) * 250) + plain[3];
        read.Should().Be(length);
        plain[(2 + lengthCodewords)..].Should().Equal(data);
    }

    // The numbers zxing-cpp reported for these codewords (CLEANROOM.md, G-15), at both ends of each form.
    [Theory]
    [InlineData(0, new byte[] { 1 })]
    [InlineData(26, new byte[] { 27 })]
    [InlineData(126, new byte[] { 127 })]
    [InlineData(127, new byte[] { 128, 1 })]
    [InlineData(381, new byte[] { 129, 1 })]
    [InlineData(16382, new byte[] { 191, 254 })]
    [InlineData(16383, new byte[] { 192, 1, 1 })]
    [InlineData(16637, new byte[] { 192, 2, 1 })]
    [InlineData(999999, new byte[] { 207, 63, 129 })]
    public void EciNumbersTakeOneTwoOrThreeCodewords(int assignment, byte[] expected)
    {
        DataMatrixCodewordWriter writer = new();
        writer.WriteEci(assignment);
        writer.ToArray()[0].Should().Be(241);
        writer.ToArray()[1..].Should().Equal(expected);
    }

    [Fact]
    public void EciNumbersHaveLimits()
    {
        foreach (int assignment in new[] { -1, 1_000_000 })
        {
            ((Action)(() => new DataMatrixCodewordWriter().WriteEci(assignment))).Should().Throw<ArgumentOutOfRangeException>();
        }
    }

    // DM-1, "EDIFACT mode", by hand: A B C and the return code 31 are 000001 000010 000011 011111.
    [Fact]
    public void EdifactPacksFourValuesIntoThreeCodewords()
    {
        DataMatrixCodewordWriter writer = new();
        writer.WriteEdifact("ABC"u8);
        writer.ToArray().Should().Equal(240, 0b00000100, 0b00100000, 0b11011111);
    }

    // By hand, as above; the return code 011111 stops at the codeword it ends in (CLEANROOM.md, G-17).
    [Theory]
    [InlineData("ABCD", new byte[] { 0b00000100, 0b00100000, 0b11000100, 0b01111100 })]
    [InlineData("A", new byte[] { 0b00000101, 0b11110000 })]
    [InlineData("AB", new byte[] { 0b00000100, 0b00100111, 0b11000000 })]
    public void TheEdifactReturnCodeTakesOnlyTheCodewordsItNeeds(string text, byte[] expected)
    {
        DataMatrixCodewordWriter writer = new();
        writer.WriteEdifact(Encoding.ASCII.GetBytes(text));
        writer.ToArray()[1..].Should().Equal(expected);
    }

    [Theory]
    [InlineData("AB_", false)]
    [InlineData("ABc", false)]
    [InlineData("", false)]
    [InlineData("ABCDE", true)]
    public void EdifactNeedsItsOwnCharactersAndWholeGroupsWhenLeftOpen(string text, bool open)
    {
        Action write = () => new DataMatrixCodewordWriter().WriteEdifact(Encoding.ASCII.GetBytes(text), open);
        write.Should().Throw<ArgumentException>();
    }

    // DM-2 7.2.5.3 a) and b): no unlatch, and value 0 fills up two values. "AIM" packs to 91 11 (DM-1); A B 0 is 1600 × 14 + 40 × 15 + 0 + 1 = 23001 = 89 217.
    [Fact]
    public void OpenRunsLeaveOutWhatMarksTheirEnd()
    {
        Written(w => w.WriteTriplets(TripletSet.C40, "AIM"u8, open: true)).Should().Equal(230, 91, 11);
        Written(w => w.WriteTriplets(TripletSet.C40, "AB"u8, open: true)).Should().Equal(230, 89, 217);
        Written(w => w.WriteTriplets(TripletSet.Text, "ab"u8, open: true)).Should().Equal(239, 89, 217);
        Written(w => w.WriteEdifact("ABCD"u8, open: true)).Should().Equal(240, 0b00000100, 0b00100000, 0b11000100);
        ((Action)(() => Written(w => w.WriteTriplets(TripletSet.X12, "AB"u8, open: true)))).Should().Throw<ArgumentException>();
        ((Action)(() => Written(w => w.WriteTriplets(TripletSet.C40, "A"u8, open: true)))).Should().Throw<ArgumentException>();

        // Length 0, masked at position 2: 0 + (149 × 2 mod 255) + 1 = 44.
        Written(w => w.WriteBase256(new byte[300], open: true)).Should().HaveCount(302).And.HaveElementAt(1, 44);
    }

    private static byte[] Written(Action<DataMatrixCodewordWriter> write)
    {
        DataMatrixCodewordWriter writer = new();
        write(writer);
        return writer.ToArray();
    }

    [Fact]
    public void Fnc1IsCodeword232()
    {
        DataMatrixCodewordWriter writer = new();
        writer.WriteFnc1();
        writer.WriteAscii("01"u8);
        writer.ToArray().Should().Equal(232, 131);
    }

    private static byte[] Ascii(byte[] data)
    {
        DataMatrixCodewordWriter writer = new();
        writer.WriteAscii(data);
        return writer.ToArray();
    }

    // DM-1's "Text modes" table, typed in as printed: sets 0 to 3.
    private static int DecodeByTable(TripletSet set, List<byte> values)
    {
        const string Digits = " 0123456789";
        const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string Punctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_";
        string lower = Upper.ToLowerInvariant();
        string set0 = Digits + (set == TripletSet.C40 ? Upper : lower);
        string set3 = "`" + (set == TripletSet.C40 ? lower : Upper) + "{|}~\u007F";
        int high = 0;
        int i = 0;
        if (values.Count > 2)
        {
            (values[0], values[1]).Should().Be(((byte)1, (byte)30));
            high = 128;
            i = 2;
        }

        int code = values[i] switch
        {
            0 => values[i + 1],
            1 => Punctuation[values[i + 1]],
            2 => set3[values[i + 1]],
            _ => set0[values[i] - 3],
        };
        values.Should().HaveCount(i + (values[i] < 3 ? 2 : 1));
        return high + code;
    }
}
