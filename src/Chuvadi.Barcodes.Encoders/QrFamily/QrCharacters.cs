namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Character classes of the QR numeric and alphanumeric modes.</summary>
/// <remarks>Alphanumeric set and values (0–9 → 0–9, A–Z → 10–35, then space $ % * + - . / :
/// → 36–44): Thonky tutorial, "Alphanumeric Mode Encoding".</remarks>
internal static class QrCharacters
{
    public const string AlphanumericSet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

    public static bool IsDigit(int c) => c >= '0' && c <= '9';

    /// <summary>Returns the alphanumeric value of a character or byte, or -1.</summary>
    public static int AlphanumericValue(int c)
    {
        if (c > 0x7F)
        {
            return -1;
        }

        return AlphanumericSet.IndexOf((char)c, System.StringComparison.Ordinal);
    }
}
