using System.Collections.Generic;
using System.Threading;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Splits a message into a structured-append set and encodes each part.</summary>
/// <remarks>
/// Structured append (Wikipedia "QR code"; DENSO WAVE, up to 16 symbols): each symbol starts
/// with mode 0011, its 4-bit index, the 4-bit count minus one and an 8-bit parity, the XOR of
/// every message byte (U-9: confirmed against Zint fixtures). Splitting is derived here: for a
/// candidate version, parts are filled greedily with the longest prefix that fits (bit length
/// grows with prefix length, so greedy gives the fewest parts); all parts share one version.
/// </remarks>
internal static class QrStructuredAppendWriter
{
    public static IReadOnlyList<QrSymbol> Encode(DataUnits units, int eci, bool kanji, QrStructuredAppendOptions options, CancellationToken cancellationToken)
    {
        if (units.Count < 2)
        {
            throw new BarcodeEncodingException(BarcodeEncodingFailure.InvalidSegmentContent, -1, "Structured append needs at least two characters or bytes.");
        }

        int parity = 0;
        foreach (byte b in units.AllBytes())
        {
            parity ^= b;
        }

        int count;
        if (options.Count is int fixedCount)
        {
            count = fixedCount;
        }
        else
        {
            List<(int Start, int End)> atMax = Split(units, eci, kanji, options.MaxVersion, options.ErrorCorrection, 16, cancellationToken)
                ?? throw QrEncoder.TooLong();
            count = System.Math.Max(2, atMax.Count);
        }

        // Smallest uniform version that carries the message in `count` parts or fewer.
        for (int version = 1; version <= options.MaxVersion; version++)
        {
            List<(int Start, int End)>? parts = Split(units, eci, kanji, version, options.ErrorCorrection, count, cancellationToken);
            if (parts is not null)
            {
                Pad(parts, count);
                return EncodeParts(units, eci, kanji, options, version, parts, parity, cancellationToken);
            }
        }

        throw QrEncoder.TooLong();
    }

    private static List<(int Start, int End)>? Split(DataUnits units, int eci, bool kanji, int version, QrErrorCorrectionLevel level, int maxParts, CancellationToken cancellationToken)
    {
        int capacity = QrAssembler.DataCapacityBits(version, level);
        int header = 20 + (eci >= 0 ? QrBitStream.EciBits(eci) : 0);
        int band = Segmenter.BandOf(version);
        List<(int, int)> parts = [];
        int start = 0;
        while (start < units.Count)
        {
            if (parts.Count == maxParts)
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();
            int low = start;
            int high = units.Count;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                (_, int bits) = Segmenter.Plan(units.Slice(start, middle), band, kanji);
                if (header + bits <= capacity)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            if (low == start)
            {
                return null;
            }

            parts.Add((start, low));
            start = low;
        }

        return parts;
    }

    private static void Pad(List<(int Start, int End)> parts, int target)
    {
        // Split the longest part in two until there are `target` parts (a shorter part always still fits).
        while (parts.Count < target)
        {
            int longest = 0;
            for (int i = 1; i < parts.Count; i++)
            {
                if (parts[i].End - parts[i].Start > parts[longest].End - parts[longest].Start)
                {
                    longest = i;
                }
            }

            (int s, int e) = parts[longest];
            if (e - s < 2)
            {
                throw new BarcodeEncodingException(BarcodeEncodingFailure.InvalidSegmentContent, -1, "The message is too short for the requested number of symbols.");
            }

            int m = s + ((e - s) / 2);
            parts[longest] = (s, m);
            parts.Insert(longest + 1, (m, e));
        }
    }

    private static List<QrSymbol> EncodeParts(DataUnits units, int eci, bool kanji, QrStructuredAppendOptions options, int version, List<(int Start, int End)> parts, int parity, CancellationToken cancellationToken)
    {
        QrEncodeOptions single = new()
        {
            ErrorCorrection = options.ErrorCorrection,
            Version = version,
            Mask = options.Mask,
        };
        List<QrSymbol> symbols = new(parts.Count);
        for (int i = 0; i < parts.Count; i++)
        {
            QrStructuredAppendInfo info = new(i, parts.Count, parity);
            symbols.Add(QrEncoder.EncodeUnits(units.Slice(parts[i].Start, parts[i].End), eci, kanji, single, version, version, info, cancellationToken));
        }

        return symbols;
    }
}
