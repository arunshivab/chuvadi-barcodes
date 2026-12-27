using System;

namespace Chuvadi.Barcodes.Rendering.Tests;

/// <summary>Independent bit-by-bit CRC-32 (PNG definition) used only to check the writer's table-driven one.</summary>
internal static class Crc32Shim
{
    public static uint Compute(ReadOnlySpan<byte> bytes)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in bytes)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }

        return ~crc;
    }
}
