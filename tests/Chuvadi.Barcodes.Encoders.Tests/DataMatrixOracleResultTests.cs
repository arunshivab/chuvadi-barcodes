using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>
/// The committed results of tools/datamatrix_roundtrip.py still describe the current encoder: every
/// symbol, clean and damaged to its full repair limit, is the one zxing-cpp and dmtxread read
/// (black boxes; dmtxread with error correction off for the clean ones).
/// </summary>
public sealed class DataMatrixOracleResultTests
{
    private const string OutputVariable = "CHUVADI_DATAMATRIX_ORACLE_OUT";

    [Fact]
    public void BothDecodersReadTheCurrentSymbols()
    {
        Dictionary<string, string[]> recorded = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Oracles", "datamatrix-roundtrip.tsv"))
            .Where(line => line.Length > 0 && line[0] != '#')
            .Select(line => line.Split('\t'))
            .ToDictionary(fields => fields[0]);
        List<(string Id, string Kind, byte[] Expected, BitMatrix Matrix)> current = [.. Current()];
        current.Select(c => c.Id).Should().BeEquivalentTo(recorded.Keys);
        foreach ((string id, _, _, BitMatrix matrix) in current)
        {
            string[] result = recorded[id];
            result[1..3].Should().Equal([Hash(matrix), "ok"], id);

            if (result[3] == "not-asked")
            {
                // Only zxing-cpp joins the codewords of a long ECI number (CLEANROOM.md, G-15).
                id.Should().StartWith("eci-");
                continue;
            }

            // dmtxread misses some damaged symbols whatever the amount of damage; it must read every clean one.
            result[3].Should().Match(r => r == "ok" || (r == "no-read" && id.EndsWith(".limit", StringComparison.Ordinal)), id);
        }
    }

    // Writes the symbols for the script; does nothing in an ordinary run.
    [Fact]
    public void WritesTheSymbolsWhenAsked()
    {
        string? folder = Environment.GetEnvironmentVariable(OutputVariable);
        if (string.IsNullOrEmpty(folder))
        {
            return;
        }

        StringBuilder index = new();
        foreach ((string id, string kind, byte[] expected, BitMatrix matrix) in Current())
        {
            File.WriteAllText(Path.Combine(folder, id + ".txt"), matrix.ToString());
            index.Append(id).Append('\t').Append(kind).Append('\t').Append(Convert.ToHexString(expected)).Append('\t').Append(Hash(matrix)).Append('\n');
        }

        File.WriteAllText(Path.Combine(folder, "index.tsv"), index.ToString());
    }

    private static IEnumerable<(string Id, string Kind, byte[] Expected, BitMatrix Matrix)> Current()
    {
        int seed = 0;
        foreach (DataMatrixOracleCase item in DataMatrixOracleCases.All())
        {
            yield return (item.Id + ".clean", item.Kind, item.Expected, item.Symbol.Matrix);
            yield return (item.Id + ".limit", item.Kind, item.Expected, DataMatrixGrid.DamagedToTheLimit(item.Symbol, ++seed));
        }
    }

    private static string Hash(BitMatrix matrix) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(matrix.ToString())));
}
