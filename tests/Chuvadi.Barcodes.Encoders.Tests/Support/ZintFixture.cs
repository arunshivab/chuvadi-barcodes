using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>One Zint golden fixture: header fields and the expected module matrix.</summary>
internal sealed class ZintFixture
{
    private ZintFixture(string name, Dictionary<string, string> fields, string[] rows)
    {
        Name = name;
        Fields = fields;
        Rows = rows;
    }

    public string Name { get; }

    public IReadOnlyDictionary<string, string> Fields { get; }

    public IReadOnlyList<string> Rows { get; }

    public static string Root => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Zint");

    public string? Get(string key) => Fields.TryGetValue(key, out string? value) ? value : null;

    public static ZintFixture Load(string relativePath)
    {
        string[] lines = File.ReadAllLines(Path.Combine(Root, relativePath));
        Dictionary<string, string> fields = new(StringComparer.Ordinal);
        List<string> rows = [];
        bool inMatrix = false;
        foreach (string line in lines)
        {
            if (inMatrix)
            {
                if (line.Length > 0)
                {
                    rows.Add(line);
                }

                continue;
            }

            if (line.StartsWith('#'))
            {
                fields["command"] = line[1..].Trim();
                continue;
            }

            if (line == "matrix:")
            {
                inMatrix = true;
                continue;
            }

            int colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                fields[line[..colon]] = line[(colon + 1)..].Trim();
            }
        }

        return new ZintFixture(relativePath, fields, [.. rows]);
    }

    public static IEnumerable<object[]> InFolder(string folder) =>
        Directory.GetFiles(Path.Combine(Root, folder), "*.txt")
            .Select(path => Path.GetRelativePath(Root, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .Select(path => new object[] { path });

    public static byte[] Hex(string hex) => Convert.FromHexString(hex);

    public override string ToString() => Name;
}
