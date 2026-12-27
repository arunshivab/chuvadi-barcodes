using System;
using System.Globalization;

namespace Chuvadi.Barcodes.Rendering;

/// <summary>Parses strict hex colours: <c>#RRGGBB</c> or <c>#RRGGBBAA</c>.</summary>
internal static class ColourText
{
    public static (byte R, byte G, byte B, byte A) Parse(string text, string parameterName)
    {
        if (text.Length != 7 && text.Length != 9)
        {
            throw Invalid(text, parameterName);
        }

        if (text[0] != '#')
        {
            throw Invalid(text, parameterName);
        }

        for (int i = 1; i < text.Length; i++)
        {
            if (!char.IsAsciiHexDigit(text[i]))
            {
                throw Invalid(text, parameterName);
            }
        }

        byte r = byte.Parse(text.AsSpan(1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        byte g = byte.Parse(text.AsSpan(3, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        byte b = byte.Parse(text.AsSpan(5, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        byte a = text.Length == 9 ? byte.Parse(text.AsSpan(7, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) : (byte)255;
        return (r, g, b, a);
    }

    public static string ToHex((byte R, byte G, byte B, byte A) c) => string.Create(CultureInfo.InvariantCulture, $"#{c.R:X2}{c.G:X2}{c.B:X2}");

    private static ArgumentException Invalid(string text, string parameterName) =>
        new($"Colour \"{text}\" is not #RRGGBB or #RRGGBBAA.", parameterName);
}
