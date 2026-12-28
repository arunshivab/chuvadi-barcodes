using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>The three encodations that pack three values into two codewords.</summary>
internal enum TripletSet
{
    /// <summary>C40: upper case in one value.</summary>
    C40,

    /// <summary>Text: lower case in one value.</summary>
    Text,

    /// <summary>ANSI X12.</summary>
    X12,
}

/// <summary>Character values of <see cref="TripletSet"/>. Source: DM-1, "Text modes" table.</summary>
internal static class TripletValues
{
    private const byte ShiftToSet1 = 0;
    private const byte ShiftToSet2 = 1;
    private const byte ShiftToSet3 = 2;
    private const byte Space = 3;
    private const byte FirstDigit = 4;
    private const byte FirstLetter = 14;

    // Set 2: ! to /, then : to @, then [ to _; value 30 sets the high bit of the next character.
    private const byte HighBit = 30;

    private static readonly byte[][] Counts = [CountAll(TripletSet.C40), CountAll(TripletSet.Text), CountAll(TripletSet.X12)];

    /// <summary>Returns how many values a byte takes, or 0 when the set cannot hold it.</summary>
    public static int Count(TripletSet set, byte value) => Counts[(int)set][value];

    /// <summary>Appends the values of one byte (one to four of them).</summary>
    /// <returns><see langword="false"/> when the set cannot hold the byte (X12 only); nothing is appended then.</returns>
    public static bool TryAppend(TripletSet set, byte value, List<byte> values)
    {
        if (set == TripletSet.X12)
        {
            int x12 = X12Value(value);
            if (x12 < 0)
            {
                return false;
            }

            values.Add((byte)x12);
            return true;
        }

        if (value >= 0x80)
        {
            values.Add(ShiftToSet2);
            values.Add(HighBit);
            value -= 0x80;
        }

        char basic = set == TripletSet.C40 ? 'A' : 'a';
        switch (value)
        {
            case (byte)' ':
                values.Add(Space);
                break;
            case >= (byte)'0' and <= (byte)'9':
                values.Add((byte)(FirstDigit + value - '0'));
                break;
            case var _ when value >= basic && value < basic + 26:
                values.Add((byte)(FirstLetter + value - basic));
                break;
            case < 0x20:
                values.Add(ShiftToSet1);
                values.Add(value);
                break;
            case >= (byte)'!' and <= (byte)'/':
                values.Add(ShiftToSet2);
                values.Add((byte)(value - '!'));
                break;
            case >= (byte)':' and <= (byte)'@':
                values.Add(ShiftToSet2);
                values.Add((byte)(15 + value - ':'));
                break;
            case >= (byte)'[' and <= (byte)'_':
                values.Add(ShiftToSet2);
                values.Add((byte)(22 + value - '['));
                break;
            default:
                // Set 3 follows ASCII from ` to DEL; in the Text set its letters are the upper-case ones.
                values.Add(ShiftToSet3);
                values.Add((byte)(value & 0x1F));
                break;
        }

        return true;
    }

    private static byte[] CountAll(TripletSet set)
    {
        byte[] counts = new byte[256];
        List<byte> values = [];
        for (int value = 0; value < counts.Length; value++)
        {
            values.Clear();
            TryAppend(set, (byte)value, values);
            counts[value] = (byte)values.Count;
        }

        return counts;
    }

    private static int X12Value(byte value) => value switch
    {
        (byte)'\r' => 0,
        (byte)'*' => 1,
        (byte)'>' => 2,
        (byte)' ' => Space,
        >= (byte)'0' and <= (byte)'9' => FirstDigit + value - '0',
        >= (byte)'A' and <= (byte)'Z' => FirstLetter + value - 'A',
        _ => -1,
    };
}
