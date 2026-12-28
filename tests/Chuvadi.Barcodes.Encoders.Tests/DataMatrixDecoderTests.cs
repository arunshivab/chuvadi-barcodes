using System;
using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Encoders.DataMatrix;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>
/// ZXing.Net (black box, D-016) reads every size, clean and with each block damaged up to its full
/// repair limit. The second read fails if the symbol had any fault of its own.
/// </summary>
public sealed class DataMatrixDecoderTests
{
    public static TheoryData<int, int> Sizes()
    {
        TheoryData<int, int> data = [];
        foreach (DataMatrixSize size in All)
        {
            // 144 x 144 waits for a source: decoders disagree on its check codeword order (S-1).
            if (size.Rows != 144)
            {
                data.Add(size.Rows, size.Columns);
            }
        }

        return data;
    }

    private static IEnumerable<DataMatrixSize> All => DataMatrixSize.All;

    [Theory]
    [MemberData(nameof(Sizes))]
    public void FullSymbolReadsCleanAndDamagedToTheLimit(int rows, int columns)
    {
        DataMatrixSize size = All.Single(s => s.Rows == rows && s.Columns == columns);
        string text = string.Concat(Enumerable.Range(0, 2 * size.DataCodewords).Select(i => (char)('0' + (((i * 7) + (i / 10)) % 10))));
        DataMatrixCodewordWriter writer = new();
        writer.WriteAscii(System.Text.Encoding.ASCII.GetBytes(text));
        byte[] codewords = DataMatrixErrorCorrection.Append(writer.ToArray(), size);
        Read(codewords, size).Should().Be(text);

        Damage(codewords, size, new Random(rows + columns));
        Read(codewords, size).Should().Be(text);
    }

    // G-14: of all divisions of a rectangle's codewords into data and check, only the one in the
    // table reads. Three messages each: a division with more check codewords is still a valid code
    // word, and one message can end in what looks like a pad.
    [Fact]
    public void OnlyTheTablesDivisionOfARectangleReads()
    {
        foreach (DataMatrixSize size in DataMatrixSize.All.Where(s => !s.IsSquare))
        {
            int total = size.DataCodewords + size.ErrorCorrectionCodewords;
            List<int> standing = [];
            for (int data = 1; data < total; data++)
            {
                DataMatrixSize candidate = new(size.Rows, size.Columns, size.RegionsDown, size.RegionsAcross, data, total - data, 1);
                if (Enumerable.Range(0, 3).All(message => Reads(candidate, message)))
                {
                    standing.Add(data);
                }
            }

            standing.Should().Equal([size.DataCodewords], size.ToString());
        }

        static bool Reads(DataMatrixSize size, int message)
        {
            string text = string.Concat(Enumerable.Range(0, 2 * size.DataCodewords).Select(i => (char)('0' + (((i * 7) + (i / 10) + (message * (i + 3))) % 10))));
            DataMatrixCodewordWriter writer = new();
            writer.WriteAscii(System.Text.Encoding.ASCII.GetBytes(text));
            return Read(DataMatrixErrorCorrection.Append(writer.ToArray(), size), size) == text;
        }
    }

    // The whole chain on mixed data: plan, write, pad, correct, draw, read.
    [Fact]
    public void PlannedMixedDataReadsBackCleanAndDamagedToTheLimit()
    {
        string[] kinds = ["ABCDEFGH 0123", "abcdefgh 0123", "0123456789", "AB12*>\r ", "AZ09%&/()=.", "\u00E9\u0080\u00FF\u0001\0", "Aa  \n~"];
        Random random = new(1106);
        for (int round = 0; round < 150; round++)
        {
            System.Text.StringBuilder text = new();
            while (text.Length < 1 + (round * 4))
            {
                string kind = kinds[random.Next(kinds.Length)];
                for (int i = random.Next(1, 25); i > 0; i--)
                {
                    text.Append(kind[random.Next(kind.Length)]);
                }
            }

            byte[] data = System.Text.Encoding.Latin1.GetBytes(text.ToString());
            (IReadOnlyList<EncodationRun> runs, int count, _) = EncodationPlanner.Plan(data, PlanEnding.Closed, System.Threading.CancellationToken.None)!;
            DataMatrixCodewordWriter writer = new();
            foreach (EncodationRun run in runs)
            {
                writer.WriteRun(run.Encodation, data.AsSpan(run.Start, run.End - run.Start));
            }

            DataMatrixSize size = DataMatrixSize.All.First(s => s.Rows == s.Columns && s.DataCodewords >= count);
            writer.Pad(size.DataCodewords);
            byte[] codewords = DataMatrixErrorCorrection.Append(writer.ToArray(), size);
            Read(codewords, size).Should().Be(text.ToString());
            Damage(codewords, size, random);
            Read(codewords, size).Should().Be(text.ToString());
        }
    }

    // Changes half as many codewords of every block as it has check codewords: the most it can repair.
    private static void Damage(byte[] codewords, DataMatrixSize size, Random random)
    {
        for (int block = 0; block < size.Blocks; block++)
        {
            int[] positions = [.. Enumerable.Range(0, codewords.Length).Where(i => i % size.Blocks == block)];
            random.Shuffle(positions);
            foreach (int position in positions.Take(size.CheckPerBlock / 2))
            {
                codewords[position] ^= (byte)random.Next(1, 256);
            }
        }
    }

    private static string? Read(byte[] codewords, DataMatrixSize size) =>
        ZxingOracle.DecodeDataMatrix(DataMatrixAssembler.Draw(codewords, size))?.Text;
}
