using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>The committed result of tools/datamatrix_rectangle_search.py still covers today's candidates and still gives the size table's rectangles.</summary>
public sealed class DataMatrixRectangleSearchTests
{
    private const string OutputVariable = "CHUVADI_DATAMATRIX_RECTANGLES_OUT";

    [Fact]
    public void TheRecordedSearchGivesExactlyTheTablesRectangles()
    {
        string[] lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Oracles", "datamatrix-rectangles.tsv"));
        lines.Should().Contain("# candidates-sha256\t" + DataMatrixRectangleCandidates.Digest(DataMatrixRectangleCandidates.All()));

        // Columns: size, regions, data, check, then how many of the three messages each decoder read.
        string[] settled = [.. lines.Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t'))
            .Where(f => f[4] == "3" && f[5] == "3")
            .Select(f => string.Join('\t', f[..4]))];
        settled.Should().BeEquivalentTo(DataMatrixSize.All.Where(s => !s.IsSquare)
            .Select(s => string.Create(CultureInfo.InvariantCulture, $"{s}\t{s.RegionsDown}x{s.RegionsAcross}\t{s.DataCodewords}\t{s.ErrorCorrectionCodewords}")));
    }

    // Writes the candidates, with ZXing.Net's reads, for the script; does nothing in an ordinary run.
    [Fact]
    public void WritesTheCandidatesWhenAsked()
    {
        string? folder = Environment.GetEnvironmentVariable(OutputVariable);
        if (string.IsNullOrEmpty(folder))
        {
            return;
        }

        List<DataMatrixRectangleCandidate> candidates = [.. DataMatrixRectangleCandidates.All()];
        StringBuilder text = new();
        text.Append(DataMatrixRectangleCandidates.Digest(candidates)).Append('\n');
        foreach (DataMatrixRectangleCandidate candidate in candidates)
        {
            bool read = ZxingOracle.DecodeDataMatrix(candidate.Matrix)?.Text == candidate.Text;
            text.Append(candidate.Layout).Append('\t').Append(candidate.Text).Append('\t').Append(read ? '1' : '0')
                .Append('\t').Append(candidate.Matrix.ToString().Replace('\n', '/')).Append('\n');
        }

        File.WriteAllText(Path.Combine(folder, "candidates.tsv"), text.ToString());
    }
}
