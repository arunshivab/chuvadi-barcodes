using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Chuvadi.Barcodes.Encoders.DataMatrix;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>One way a rectangle could be built, and one digit message filling it.</summary>
internal sealed record DataMatrixRectangleCandidate(DataMatrixSize Size, int Message, string Text, BitMatrix Matrix)
{
    /// <summary>Gets the layout without the message: size, regions down x across, data + check codewords.</summary>
    public string Layout => $"{Size}\t{Size.RegionsDown}x{Size.RegionsAcross}\t{Size.DataCodewords}\t{Size.ErrorCorrectionCodewords}";
}

/// <summary>
/// The exhaustive search behind the rectangular sizes (CLEANROOM.md, G-14): every size with even
/// rows 8 to 16 and even columns 18 to 48, every division into regions with even sides, and every
/// division of the codewords into data and check, each with three messages.
/// </summary>
internal static class DataMatrixRectangleCandidates
{
    public const int Messages = 3;

    public static IEnumerable<DataMatrixRectangleCandidate> All()
    {
        for (int rows = 8; rows <= 16; rows += 2)
        {
            for (int columns = 18; columns <= 48; columns += 2)
            {
                foreach ((int down, int across) in Regions(rows, columns))
                {
                    int total = (rows - (2 * down)) * (columns - (2 * across)) / 8;
                    if (!CanBeCovered(rows - (2 * down), columns - (2 * across)))
                    {
                        continue;
                    }

                    for (int data = 1; data < total; data++)
                    {
                        DataMatrixSize size = new(rows, columns, down, across, data, total - data, 1);
                        for (int message = 0; message < Messages; message++)
                        {
                            yield return Build(size, message);
                        }
                    }
                }
            }
        }
    }

    /// <summary>One hash over every candidate, so a result file can say exactly what was searched.</summary>
    public static string Digest(IEnumerable<DataMatrixRectangleCandidate> candidates)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (DataMatrixRectangleCandidate candidate in candidates)
        {
            hash.AppendData(Encoding.ASCII.GetBytes($"{candidate.Layout}\t{candidate.Text}\t{candidate.Matrix}\n"));
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    // Three different messages, so that one accidental read is not enough (G-14, second note).
    private static DataMatrixRectangleCandidate Build(DataMatrixSize size, int message)
    {
        string text = string.Concat(Enumerable.Range(0, 2 * size.DataCodewords)
            .Select(i => (char)('0' + (((i * 7) + (i / 10) + size.DataCodewords + (message * (i + 3))) % 10))));
        DataMatrixCodewordWriter writer = new();
        writer.WriteAscii(Encoding.ASCII.GetBytes(text));
        return new DataMatrixRectangleCandidate(size, message, text, DataMatrixAssembler.Build(writer.ToArray(), size));
    }

    private static IEnumerable<(int Down, int Across)> Regions(int rows, int columns) =>
        from down in Enumerable.Range(1, rows / 4)
        from across in Enumerable.Range(1, columns / 4)
        where rows % (2 * down) == 0 && columns % (2 * across) == 0
        select (down, across);

    private static bool CanBeCovered(int rows, int columns)
    {
        try
        {
            DataMatrixPlacement.Create(rows, columns);
            return true;
        }
        catch (Exception error) when (error is ArgumentException or IndexOutOfRangeException)
        {
            return false; // No arrangement of tiles, or an area smaller than a corner shape.
        }
    }
}
