using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Options = Chuvadi.Barcodes.Encoders.DataMatrixEncodeOptions;
using Segment = Chuvadi.Barcodes.Encoders.DataMatrixSegment;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>One symbol for the outside decoders, and the bytes they must report.</summary>
internal sealed record DataMatrixOracleCase(string Id, DataMatrixSymbol Symbol, byte[] Expected, string Kind);

/// <summary>The symbols tools/datamatrix_roundtrip.py gives to zxing-cpp and dmtxread: every settled size and every encodation through the public encoder.</summary>
internal static class DataMatrixOracleCases
{
    public static IEnumerable<DataMatrixOracleCase> All()
    {
        foreach (DataMatrixSize size in DataMatrixSize.All.Where(s => s.Rows != 144))
        {
            Options options = new() { Size = size };
            string digits = Repeat("7294618305", 2 * size.DataCodewords);
            yield return Of($"digits-{size}", DataMatrixEncoder.Encode(digits, options), digits);

            // Every encodation, exactly filling whole groups, as far as the size has room.
            foreach ((string name, int fixedCost, int groupCost, int groupLength, Func<int, Segment> make) in Encodations())
            {
                int groups = (size.DataCodewords - fixedCost) / groupCost;
                if (groups < 1)
                {
                    continue;
                }

                Segment segment = make(groups * groupLength);
                yield return Of($"{name}-{size}", DataMatrixEncoder.Encode([segment], options), Encoding.Latin1.GetString(segment.Bytes));
            }
        }

        string all = Encoding.Latin1.GetString([.. Enumerable.Range(0, 256).Select(i => (byte)i)]);
        yield return Of("all-bytes-planned", DataMatrixEncoder.Encode(all), all);
        yield return Of("all-bytes-ascii", DataMatrixEncoder.Encode([Segment.AsciiMode(all)]), all);
        yield return Of("all-bytes-c40", DataMatrixEncoder.Encode([Segment.C40Mode(all)], new Options { LeftoverHandling = DataMatrixLeftoverHandling.WriteInAscii }), all);
        yield return Of("all-bytes-text", DataMatrixEncoder.Encode([Segment.TextMode(all)], new Options { LeftoverHandling = DataMatrixLeftoverHandling.WriteInAscii }), all);

        foreach ((string name, Segment[] segments, string text) in Endings())
        {
            yield return Of("ending-" + name, DataMatrixEncoder.Encode(segments), text);
        }

        foreach ((string name, string text) in PlannedEndings())
        {
            yield return Of("planned-" + name, DataMatrixEncoder.Encode(text), text);
        }

        foreach (int assignment in new[] { 126, 127, 380, 381, 16382, 16383, 80898, 80899, 999999 })
        {
            yield return new($"eci-{assignment}", DataMatrixEncoder.Encode([Segment.Eci(assignment), Segment.AsciiMode("Payload 123")]), "Payload 123"u8.ToArray(), $"eci:{assignment}");
        }

        const string Tamil = "தமிழ் உரை 12";
        yield return new("utf8", DataMatrixEncoder.Encode(Tamil), Encoding.UTF8.GetBytes(Tamil), "eci26");
        const string Gs1Data = "01034531200000111719112510ABCD1234\u001D2110";
        yield return new("gs1", DataMatrixEncoder.Encode(Gs1Data, new Options { Fnc1 = DataMatrixFnc1Mode.Gs1 }), Encoding.Latin1.GetBytes(Gs1Data), "gs1");
        foreach (string indicator in new[] { "37", "A", "z" })
        {
            yield return new($"aim-{indicator}", DataMatrixEncoder.Encode("Payload 123", new Options { Fnc1 = DataMatrixFnc1Mode.Aim, AimApplicationIndicator = indicator }), Encoding.Latin1.GetBytes(indicator + "Payload 123"), "aim:" + indicator);
        }

        yield return new("macro05", DataMatrixEncoder.Encode("Payload 123", new Options { Macro = DataMatrixMacro.Macro05 }), "Payload 123"u8.ToArray(), "macro05");
        yield return new("macro06", DataMatrixEncoder.Encode("Payload 123", new Options { Macro = DataMatrixMacro.Macro06 }), "Payload 123"u8.ToArray(), "macro06");
        yield return new("reader-programming", DataMatrixEncoder.Encode("Payload 123", new Options { ReaderProgramming = true }), "Payload 123"u8.ToArray(), "programming");
    }

    // The rules of DM-2 7.2.5.3, DM-3 5.2.7.2 and G-17, each at the exact end of a symbol.
    private static IEnumerable<(string Name, Segment[] Segments, string Text)> Endings() =>
    [
        ("c40-a", [Segment.C40Mode("AIMAIM")], "AIMAIM"),
        ("c40-b", [Segment.C40Mode("AIMAB")], "AIMAB"),
        ("c40-b-shift", [Segment.C40Mode("AIMa")], "AIMa"),
        ("c40-c", [Segment.C40Mode("AIMAIM"), Segment.AsciiMode("AB")], "AIMAIMAB"),
        ("c40-d", [Segment.C40Mode("AIMAIMAIM"), Segment.AsciiMode("A")], "AIMAIMAIMA"),
        ("text-a", [Segment.TextMode("aimaim")], "aimaim"),
        ("text-b", [Segment.TextMode("aimab")], "aimab"),
        ("text-d", [Segment.TextMode("aimaimaim"), Segment.AsciiMode("a")], "aimaimaima"),
        ("x12-a", [Segment.X12Mode("A*>A*>")], "A*>A*>"),
        ("x12-d", [Segment.X12Mode("A*>A*>A*>"), Segment.AsciiMode("a")], "A*>A*>A*>a"),
        ("x12-pair", [Segment.X12Mode("A*>A*>A*>"), Segment.AsciiMode("77")], "A*>A*>A*>77"),
        ("edifact-return-first", [Segment.EdifactMode("ABCD"), Segment.AsciiMode("abcde")], "ABCDabcde"),
        ("edifact-return-second", [Segment.EdifactMode("ABCDE"), Segment.AsciiMode("abcde")], "ABCDEabcde"),
        ("edifact-return-third", [Segment.EdifactMode("ABCDEF"), Segment.AsciiMode("abcde")], "ABCDEFabcde"),
        ("edifact-none-left", [Segment.AsciiMode("a"), Segment.EdifactMode("ABCD")], "aABCD"),
        ("edifact-one-left", [Segment.EdifactMode("ABCDABCD"), Segment.AsciiMode("a")], "ABCDABCDa"),
        ("edifact-two-left", [Segment.AsciiMode("bc"), Segment.EdifactMode("ABCD"), Segment.AsciiMode("a7")], "bcABCDa7"),
        ("edifact-two-pads", [Segment.AsciiMode("bc"), Segment.EdifactMode("ABCD")], "bcABCD"),
    ];

    private static IEnumerable<(string Name, string Text)> PlannedEndings() =>
    [
        ("base256-to-end", string.Concat(Enumerable.Range(0, 278).Select(i => (char)(0x80 | ((i * 37) & 0xFF))))),
        ("x12-ascii", "A*>A*>A*>a"),
        ("edifact-ascii", "%&/()=.,:+%&/()=.,:+\u00E9"),
    ];

    private static DataMatrixOracleCase Of(string id, DataMatrixSymbol symbol, string text) => new(id, symbol, Encoding.Latin1.GetBytes(text), "plain");

    // Name, codewords outside the groups, codewords per step, characters per step. The costs match whole groups only.
    private static IEnumerable<(string Name, int FixedCost, int GroupCost, int GroupLength, Func<int, Segment> Make)> Encodations() =>
    [
        ("c40", 2, 2, 3, n => Segment.C40Mode(Repeat("CHUVADI 0123", n))),
        ("text", 2, 2, 3, n => Segment.TextMode(Repeat("chuvadi 0123", n))),
        ("x12", 2, 2, 3, n => Segment.X12Mode(Repeat("AB*12>\r XYZ9", n))),
        ("edifact", 1, 3, 4, n => Segment.EdifactMode(Repeat("AB%12/&(X^Z @", n - 1))),
        ("base256", 3, 1, 1, n => Segment.Base256Mode([.. Enumerable.Range(0, n).Select(i => (byte)((i * 37) + 200))])),
    ];

    private static string Repeat(string pattern, int length) => string.Concat(Enumerable.Range(0, length).Select(i => pattern[i % pattern.Length]));
}
