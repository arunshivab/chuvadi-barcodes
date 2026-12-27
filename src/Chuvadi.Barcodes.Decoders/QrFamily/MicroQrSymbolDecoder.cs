using System;
using System.Threading;
using Chuvadi.Barcodes.Decoders.Text;
using Chuvadi.Barcodes.ErrorCorrection;
using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>Decodes a sampled Micro QR module grid (Rule 5 B-52): format information, unmasking, codewords, error correction, bit stream.</summary>
internal static class MicroQrSymbolDecoder
{
    private const int MaxFormatDistance = 3;

    /// <summary>Misdecode protection for M2–M4 (B-47a option (a), D-431 Q-23): 3 reserved codewords.</summary>
    internal const int Reserved = 3;

    /// <summary>Reads the format information; distance 16 when none is near.</summary>
    public static (int SymbolNumber, int Mask, int Distance) ReadFormat(ModuleSamples samples)
    {
        (int Row, int Col)[] positions = MicroQrStructure.FormatPositions();
        int raw = 0;
        for (int i = 0; i < 15; i++)
        {
            raw = (raw << 1) | (samples[positions[i].Row, positions[i].Col] ? 1 : 0);
        }

        return MicroQrStructure.NearestFormat(raw);
    }

    /// <summary>Decodes a grid whose size is 11, 13, 15 or 17; null when any stage fails.</summary>
    public static SymbolContent? Decode(ModuleSamples samples, DefaultTextEncoding policy, CancellationToken cancellationToken)
    {
        int n = samples.Size;
        if (n is not (11 or 13 or 15 or 17))
        {
            return null;
        }

        int version = (n - 9) / 2;
        (int symbolNumber, int mask, int distance) = ReadFormat(samples);
        if (distance > MaxFormatDistance)
        {
            return null;
        }

        (int formatVersion, MicroQrErrorCorrectionLevel level) = MicroQrStructure.Symbol(symbolNumber);
        if (formatVersion != version)
        {
            return null;
        }

        int dataBits = MicroQrStructure.DataBits(version, level);
        int check = MicroQrStructure.CheckCodewords(version, level);
        int dataCodewords = (dataBits + 7) / 8;
        int total = dataCodewords + check;
        byte[] block = new byte[total];
        int[] unsure = new int[total];
        int[] order = MicroQrStructure.DataModuleOrder(version);
        int condition = MicroQrStructure.MaskCondition(mask);
        int placed = dataBits + (8 * check);
        if (placed > order.Length)
        {
            return null;
        }

        for (int k = 0; k < placed; k++)
        {
            int row = order[k] / n;
            int col = order[k] % n;
            bool dark = samples[row, col] ^ QrMasks.Flips(condition, row, col);

            // Data bits fill the data codewords (the last one only in its high nibble for M1, M3);
            // check codewords follow from the next codeword boundary.
            int codeword;
            int bit;
            if (k < dataBits)
            {
                codeword = k >> 3;
                bit = k & 7;
            }
            else
            {
                int c = k - dataBits;
                codeword = dataCodewords + (c >> 3);
                bit = c & 7;
            }

            if (dark)
            {
                block[codeword] |= (byte)(0x80 >> bit);
            }

            if (samples.IsUnsure(row, col))
            {
                unsure[codeword]++;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        // M1 is detection only: any error means no result (B-47a).
        int reserved = version == 1 ? check : Reserved;
        Span<int> erasures = stackalloc int[total];
        int e = 0;
        for (int i = 0; i < total; i++)
        {
            if (unsure[i] >= 3 && e < check - Math.Max(reserved, ReedSolomonDecoder.ErasureReserve))
            {
                erasures[e++] = i;
            }
        }

        ReedSolomonOutcome outcome = ReedSolomonDecoder.Correct(block, check, erasures[..e], reserved);
        if (!outcome.Success)
        {
            return null;
        }

        byte[] data = block.AsSpan(0, dataCodewords).ToArray();
        if ((dataBits & 7) != 0 && (data[^1] & 0x0F) != 0)
        {
            return null; // a half codeword's low nibble is not part of the symbol and must stay zero
        }

        ParsedStream? stream = QrStreamParser.Parse(data, dataBits, StreamLayout.ForMicro(version));
        if (stream is null)
        {
            return null;
        }

        // M1 has no error correction, so its padding is the only check left beyond the two check
        // codewords: non-standard padding, which other symbols accept with a flag (B-47b (a)),
        // means no result for M1 (Rule 5 T5-6, TRACE §15).
        if (version == 1 && stream.NonStandardPadding)
        {
            return null;
        }

        (string? text, TextDecodingFailure? error, TextSource source) = TextAssembler.Decode(stream.Segments, policy);
        return new SymbolContent
        {
            Version = version,
            Mask = mask,
            MicroQrLevel = level,
            Bytes = stream.Bytes(),
            Segments = stream.Segments,
            Text = text,
            TextError = error,
            TextSource = source,
            NonStandardPadding = stream.NonStandardPadding,
            CorrectedCodewords = outcome.Errors,
            ErasedCodewords = outcome.Erasures,
        };
    }
}
