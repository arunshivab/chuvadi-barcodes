using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Chuvadi.Barcodes.Decoders.Text;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// Rule 5 B-56, U-21, T3-6: every single-byte ECI decodes exactly as the Unicode mapping file
/// says (the BCL's ISO-8859-7 and -8 differ at 8 bytes, 5 of them as Private Use characters,
/// so single-byte pages use our own tables), and undefined bytes are invalid.
/// </summary>
public sealed partial class CharacterSetTests
{
    public static TheoryData<int, string> SingleByteEcis() => new()
    {
        { 0, "CP437.TXT" }, { 2, "CP437.TXT" },
        { 4, "8859-2.TXT" }, { 5, "8859-3.TXT" }, { 6, "8859-4.TXT" }, { 7, "8859-5.TXT" },
        { 8, "8859-6.TXT" }, { 9, "8859-7.TXT" }, { 10, "8859-8.TXT" }, { 11, "8859-9.TXT" },
        { 13, "CP874.TXT" }, { 15, "8859-13.TXT" }, { 17, "8859-15.TXT" },
        { 21, "CP1250.TXT" }, { 22, "CP1251.TXT" }, { 23, "CP1252.TXT" }, { 24, "CP1256.TXT" },
    };

    [Theory]
    [MemberData(nameof(SingleByteEcis))]
    public void MatchesTheMappingFile(int eci, string file)
    {
        Dictionary<int, int> map = Load(file);
        CharacterSet set = CharacterSet.ForEci(eci)!;
        for (int b = 0; b < 256; b++)
        {
            bool ok = set.TryDecode([(byte)b], out string text, out int invalidAt);
            if (map.TryGetValue(b, out int codePoint))
            {
                ok.Should().BeTrue($"byte 0x{b:X2} is defined in {file}");
                text.Should().Be(char.ConvertFromUtf32(codePoint), $"byte 0x{b:X2} in {file}");
            }
            else
            {
                ok.Should().BeFalse($"byte 0x{b:X2} is undefined in {file}");
                invalidAt.Should().Be(0);
            }
        }
    }

    [Fact]
    public void Iso646InvariantRejectsTheVariantPositions()
    {
        CharacterSet set = CharacterSet.ForEci(170)!;
        foreach (byte b in "#$@[\\]^`{|}~"u8)
        {
            set.TryDecode([b], out _, out _).Should().BeFalse();
        }

        set.TryDecode("Plain text 123"u8, out string text, out _).Should().BeTrue();
        text.Should().Be("Plain text 123");
        set.TryDecode([0x80], out _, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(12)]
    [InlineData(14)]
    [InlineData(16)]
    [InlineData(18)]
    [InlineData(19)]
    [InlineData(36)]
    [InlineData(999999)]
    public void UnsupportedEcisHaveNoCharacterSet(int eci) => CharacterSet.ForEci(eci).Should().BeNull();

    [Theory]
    [InlineData(25, new byte[] { 0xD8, 0x00 })]
    [InlineData(26, new byte[] { 0xC0, 0x80 })]
    [InlineData(27, new byte[] { 0x41, 0xC3 })]
    [InlineData(20, new byte[] { 0x82 })]
    [InlineData(34, new byte[] { 0x00, 0x11, 0x00, 0x00 })]
    public void MultiByteSetsAreStrict(int eci, byte[] bytes) =>
        CharacterSet.ForEci(eci)!.TryDecode(bytes, out _, out _).Should().BeFalse();

    private static Dictionary<int, int> Load(string file)
    {
        Dictionary<int, int> map = [];
        foreach (string line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Unicode", file)))
        {
            Match m = Mapping().Match(line);
            if (m.Success)
            {
                map[int.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)] = int.Parse(m.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }
        }

        return map;
    }

    [GeneratedRegex(@"^0x([0-9A-Fa-f]{2})\s+0x([0-9A-Fa-f]+)")]
    private static partial Regex Mapping();
}
