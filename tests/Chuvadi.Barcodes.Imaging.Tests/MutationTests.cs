using System;
using System.IO;
using Xunit;

namespace Chuvadi.Barcodes.Imaging.Tests;

/// <summary>
/// Hostile input (Rule 5 B-59, B-70): seeded random byte edits and truncations of valid files may
/// only end in a result, <see cref="ImageDecodingException"/> or <see cref="BarcodeLimitExceededException"/>,
/// never in any other exception. CI runs 400 rounds per file; <c>CHUVADI_FUZZ_SCALE</c> multiplies
/// them for a long run.
/// </summary>
public sealed class MutationTests
{
    [Theory]
    [InlineData("Jpeg", "baseline-420.jpg", 1)]
    [InlineData("Jpeg", "progressive-script.jpg", 2)]
    [InlineData("Jpeg", "restart-3mcu.jpg", 3)]
    [InlineData("Jpeg", "noninterleaved.jpg", 4)]
    [InlineData("Jpeg", "ycck.jpg", 5)]
    [InlineData("Jpeg", "progressive-444.jpg", 6)]
    [InlineData("PngSuite", "basi6a16.png", 7)]
    [InlineData("PngSuite", "basn3p02.png", 8)]
    [InlineData("PngSuite", "tbrn2c08.png", 9)]
    public void OnlyFailsWithDocumentedExceptions(string folder, string name, int seed)
    {
        byte[] original = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", folder, name));
        Random random = new(seed);
        ReadLimits limits = ReadLimits.Default with { MaxPixels = 4_000_000, MaxWorkingBytes = 64L * 1024 * 1024 };
        int scale = int.TryParse(Environment.GetEnvironmentVariable("CHUVADI_FUZZ_SCALE"), out int s) && s > 0 ? s : 1;
        for (int round = 0; round < 400 * scale; round++)
        {
            byte[] file = (byte[])original.Clone();
            int edits = 1 + random.Next(4);
            for (int e = 0; e < edits; e++)
            {
                int at = random.Next(file.Length);
                file[at] = random.Next(3) switch
                {
                    0 => (byte)random.Next(256),
                    1 => (byte)(file[at] ^ (1 << random.Next(8))),
                    _ => 0xFF,
                };
            }

            if (random.Next(5) == 0)
            {
                file = file[..random.Next(file.Length)];
            }

            Attempt(() => ImageReader.Read(file, limits));
            Attempt(() => ImageReader.ReadLuminance(file, limits));
            Attempt(() => ImageReader.ReadInfo(file));
        }
    }

    private static void Attempt(Func<object> read)
    {
        try
        {
            _ = read();
        }
        catch (ImageDecodingException)
        {
        }
        catch (BarcodeLimitExceededException)
        {
        }
    }
}
