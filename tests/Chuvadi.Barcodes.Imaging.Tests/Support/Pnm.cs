using System.IO;
using System.Text;

namespace Chuvadi.Barcodes.Imaging.Tests.Support;

/// <summary>Reads the binary PNM/PAM files the oracles write (P5, P6, P7), 8-bit only.</summary>
internal sealed record Pnm(int Width, int Height, int Channels, byte[] Data)
{
    public static Pnm Load(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int at = 0;
        string magic = Token(file, ref at);
        if (magic == "P7")
        {
            int width = 0, height = 0, depth = 0;
            while (true)
            {
                string key = Token(file, ref at);
                if (key == "ENDHDR")
                {
                    at++;
                    break;
                }

                string value = Token(file, ref at);
                switch (key)
                {
                    case "WIDTH": width = int.Parse(value, System.Globalization.CultureInfo.InvariantCulture); break;
                    case "HEIGHT": height = int.Parse(value, System.Globalization.CultureInfo.InvariantCulture); break;
                    case "DEPTH": depth = int.Parse(value, System.Globalization.CultureInfo.InvariantCulture); break;
                    default: break;
                }
            }

            return new Pnm(width, height, depth, file[at..]);
        }

        int w = int.Parse(Token(file, ref at), System.Globalization.CultureInfo.InvariantCulture);
        int h = int.Parse(Token(file, ref at), System.Globalization.CultureInfo.InvariantCulture);
        _ = Token(file, ref at);
        at++;
        return new Pnm(w, h, magic == "P6" ? 3 : 1, file[at..]);
    }

    private static string Token(byte[] file, ref int at)
    {
        while (char.IsWhiteSpace((char)file[at]))
        {
            at++;
        }

        StringBuilder text = new();
        while (!char.IsWhiteSpace((char)file[at]))
        {
            text.Append((char)file[at++]);
        }

        return text.ToString();
    }
}
