using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Chuvadi.Barcodes.Decoders;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Imaging;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Conformance.Tests.ApiReference;

/// <summary>
/// Every public member of the five packages has an entry in <c>docs/api</c> (D-040, 0.2.0 T1):
/// the generator reads source text, so this checks what it wrote against what the compiler built.
/// </summary>
public sealed class ApiReferenceTests
{
    private static readonly Assembly[] Packages =
    [
        typeof(BarcodeFormats).Assembly,
        typeof(QrEncoder).Assembly,
        typeof(BarcodeReader).Assembly,
        typeof(ImageReader).Assembly,
        typeof(RasterRenderer).Assembly,
    ];

    [Fact]
    public void EveryPublicMemberHasAnEntry()
    {
        List<string> missing = [];
        Dictionary<string, string> pages = Pages(missing);
        foreach (Type type in Packages.SelectMany(a => a.GetExportedTypes()).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            if (!pages.TryGetValue(type.FullName!, out string? page))
            {
                missing.Add($"{type.FullName} (no page)");
                continue;
            }

            missing.AddRange(Missing(type, page).Select(m => $"{type.FullName}.{m}"));
        }

        string.Join(Environment.NewLine, missing).Should().BeEmpty("docs/api is regenerated from source and must list every public member");
    }

    private static IEnumerable<string> Missing(Type type, string page)
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        if (type.IsEnum)
        {
            foreach (FieldInfo value in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!Has(page, value.Name))
                {
                    yield return value.Name;
                }
            }

            yield break;
        }

        ConstructorInfo[] constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        HashSet<string> positional = Positional(type, constructors);
        foreach (ConstructorInfo constructor in constructors)
        {
            ParameterInfo[] parameters = constructor.GetParameters();
            if (parameters.Length == 0 && constructors.Length == 1)
            {
                continue; // Implicit: nothing declared to document.
            }

            if (parameters.Length > 0 && parameters.All(p => positional.Contains(p.Name!)))
            {
                continue; // The positional record's own signature; its parameters are checked below.
            }

            if (!page.Contains($"### `{type.Name}(", StringComparison.Ordinal))
            {
                yield return $"{type.Name}({string.Join(", ", parameters.Select(p => p.ParameterType.Name))})";
            }
        }

        foreach (string name in positional)
        {
            if (!Regex.IsMatch(page, $@"^- `{Regex.Escape(name)}` —", RegexOptions.Multiline))
            {
                yield return $"{name} (record parameter)";
            }
        }

        foreach (MemberInfo member in type.GetMembers(Declared))
        {
            switch (member)
            {
                case MethodInfo method when method.IsSpecialName || method.IsDefined(typeof(CompilerGeneratedAttribute)):
                case PropertyInfo property when positional.Contains(property.Name) || property.Name == "EqualityContract":
                case ConstructorInfo:
                case Type:
                    continue;
                case PropertyInfo property when property.GetIndexParameters().Length > 0:
                    if (!page.Contains("### `this[", StringComparison.Ordinal))
                    {
                        yield return "this[]";
                    }

                    continue;
                default:
                    if (!Has(page, member.Name))
                    {
                        yield return member.Name;
                    }

                    continue;
            }
        }
    }

    /// <summary>
    /// The pages keyed by the full name of the type each documents: its "# Name" heading and the
    /// namespace in its first line ("**Record** in `Chuvadi.Barcodes` (Core)"), so two public types
    /// sharing a name in different namespaces can't collide (Checker N-1, D-1058). A page without
    /// that header, or a second page for one type, is reported, not thrown.
    /// </summary>
    private static Dictionary<string, string> Pages(List<string> problems)
    {
        Dictionary<string, string> pages = new(StringComparer.Ordinal);
        foreach (string path in Directory.GetFiles(Path.Combine(RepositoryRoot(), "docs", "api"), "*.md", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            if (Path.GetFileName(path) == "README.md")
            {
                continue;
            }

            string text = File.ReadAllText(path);
            Match name = Regex.Match(text, @"^# (?<name>\S+)\s*$", RegexOptions.Multiline);
            Match space = Regex.Match(text, @"^\*\*[A-Za-z ]+\*\* in `(?<ns>[^`]+)`", RegexOptions.Multiline);
            if (!name.Success || !space.Success)
            {
                problems.Add($"{Path.GetFileName(path)} (no name and namespace header)");
                continue;
            }

            string key = $"{space.Groups["ns"].Value}.{name.Groups["name"].Value}";
            if (!pages.TryAdd(key, text))
            {
                problems.Add($"{key} (two pages)");
            }
        }

        return pages;
    }

    /// <summary>The parameters of a positional record's primary constructor: each one is also a property of the same name.</summary>
    private static HashSet<string> Positional(Type type, ConstructorInfo[] constructors)
    {
        bool record = type.GetMethod("PrintMembers", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance) is not null;
        if (!record)
        {
            return [];
        }

        foreach (ConstructorInfo constructor in constructors)
        {
            ParameterInfo[] parameters = constructor.GetParameters();
            if (parameters.Length > 0 && parameters.All(p => type.GetProperty(p.Name!, BindingFlags.Public | BindingFlags.Instance) is not null))
            {
                return parameters.Select(p => p.Name!).ToHashSet(StringComparer.Ordinal);
            }
        }

        return [];
    }

    private static bool Has(string page, string name) =>
        page.Contains($"### `{name}`", StringComparison.Ordinal) || Regex.IsMatch(page, $@"\|\s*`{Regex.Escape(name)}`\s*\|");

    private static string RepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Chuvadi.Barcodes.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root (Chuvadi.Barcodes.slnx) was not found.");
    }
}
