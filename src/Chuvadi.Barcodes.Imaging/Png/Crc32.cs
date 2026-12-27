using System;

namespace Chuvadi.Barcodes.Imaging.Png;

/// <summary>The CRC-32 used by PNG chunks.</summary>
/// <remarks>
/// Definition: W3C PNG Specification (Third Edition), "CRC algorithm": polynomial
/// x^32 + x^26 + x^23 + x^22 + x^16 + x^12 + x^11 + x^10 + x^8 + x^7 + x^5 + x^4 + x^2 + x + 1,
/// bits processed least significant first, register preset to all ones and inverted at the
/// end. The 256-entry table is generated here from the reflected polynomial 0xEDB88320.
/// </remarks>
internal static class Crc32
{
    private static readonly uint[] Table = Build();

    public static uint Compute(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        uint register = 0xFFFFFFFFu;
        register = Update(register, first);
        register = Update(register, second);
        return register ^ 0xFFFFFFFFu;
    }

    private static uint Update(uint register, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes)
        {
            register = Table[(register ^ b) & 0xFF] ^ (register >> 8);
        }

        return register;
    }

    private static uint[] Build()
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
