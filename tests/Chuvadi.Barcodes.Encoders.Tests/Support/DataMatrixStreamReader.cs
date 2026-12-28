using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>
/// Reads data codewords back to bytes by the rules in CLEANROOM.md (G-17 to G-19), so tests can
/// judge any stream without asking the encoder. Returns null for a stream with no meaning.
/// </summary>
internal static class DataMatrixStreamReader
{
    private const string Set2 = "!\"#$%&'()*+,-./:;<=>?@[\\]^_";

    public static byte[]? Read(ReadOnlySpan<byte> codewords)
    {
        List<byte> output = [];
        int at = 0;
        int high = 0;
        while (at < codewords.Length)
        {
            byte codeword = codewords[at++];
            switch (codeword)
            {
                case >= 1 and <= 128:
                    output.Add((byte)(codeword - 1 + high));
                    high = 0;
                    break;
                case 129:
                    return [.. output];
                case >= 130 and <= 229:
                    output.Add((byte)('0' + ((codeword - 130) / 10)));
                    output.Add((byte)('0' + ((codeword - 130) % 10)));
                    break;
                case 235:
                    high = 128;
                    break;
                case 230 or 238 or 239:
                    if (!Triplets(codewords, ref at, codeword, output))
                    {
                        return null;
                    }

                    break;
                case 240:
                    Edifact(codewords, ref at, output);
                    break;
                case 231:
                    if (!Base256(codewords, ref at, output))
                    {
                        return null;
                    }

                    break;
                default:
                    return null;
            }
        }

        return [.. output];
    }

    private static bool Triplets(ReadOnlySpan<byte> codewords, ref int at, byte latch, List<byte> output)
    {
        List<int> values = [];
        while (at < codewords.Length)
        {
            if (codewords[at] == 254)
            {
                at++;
                break;
            }

            if (at == codewords.Length - 1)
            {
                break; // One codeword left: ASCII, with no return code.
            }

            int packed = (codewords[at] << 8) + codewords[at + 1] - 1;
            at += 2;
            values.AddRange([packed / 1600, packed / 40 % 40, packed % 40]);
        }

        int high = 0;
        for (int i = 0; i < values.Count; i++)
        {
            int value = values[i];
            if (latch == 238)
            {
                output.Add((byte)(value < 3 ? "\r*>"[value] : value == 3 ? ' ' : value < 14 ? '0' + value - 4 : 'A' + value - 14));
                continue;
            }

            int character;
            if (value >= 3)
            {
                character = value == 3 ? ' ' : value < 14 ? '0' + value - 4 : (latch == 230 ? 'A' : 'a') + value - 14;
            }
            else if (i + 1 == values.Count)
            {
                return value == 0; // A shift with nothing after it: only the filling 0 is allowed.
            }
            else
            {
                int shifted = values[++i];
                if (value == 1 && shifted == 30)
                {
                    high = 128;
                    continue;
                }

                character = value == 0 ? shifted : value == 1 ? Set2[shifted] : 96 + shifted;
                if (value == 2 && latch == 239 && shifted is >= 1 and <= 26)
                {
                    character = 64 + shifted;
                }
            }

            output.Add((byte)(character + high));
            high = 0;
        }

        return true;
    }

    private static void Edifact(ReadOnlySpan<byte> codewords, ref int at, List<byte> output)
    {
        while (codewords.Length - at >= 3)
        {
            int group = (codewords[at] << 16) | (codewords[at + 1] << 8) | codewords[at + 2];
            for (int place = 0; place < 4; place++)
            {
                int value = (group >> (18 - (6 * place))) & 0x3F;
                if (value == 31)
                {
                    at += Math.Min(place + 1, 3);
                    return;
                }

                output.Add((byte)(value < 32 ? value + 64 : value));
            }

            at += 3;
        }
    }

    private static bool Base256(ReadOnlySpan<byte> codewords, ref int at, List<byte> output)
    {
        int length = Plain(codewords, at++);
        if (length == 0)
        {
            length = codewords.Length - at;
        }
        else if (length > 249)
        {
            length = ((length - 249) * 250) + Plain(codewords, at++);
        }

        if (at + length > codewords.Length)
        {
            return false;
        }

        for (int end = at + length; at < end; at++)
        {
            output.Add((byte)Plain(codewords, at));
        }

        return true;
    }

    private static int Plain(ReadOnlySpan<byte> codewords, int at) => (codewords[at] - ((149 * (at + 1) % 255) + 1)) & 0xFF;
}
