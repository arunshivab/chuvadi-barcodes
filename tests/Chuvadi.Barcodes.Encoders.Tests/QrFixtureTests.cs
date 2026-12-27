using System;
using System.Collections.Generic;
using System.Text;
using Chuvadi.Barcodes.Encoders.QrFamily;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Module-for-module comparison with the Zint 2.13.0 golden fixtures (QR Code).</summary>
public sealed class QrFixtureTests
{
    public static IEnumerable<object[]> Fixtures => ZintFixture.InFolder("qr");

    public static IEnumerable<object[]> CapacityFixtures => ZintFixture.InFolder("qr-capacity");

    public static IEnumerable<object[]> MixedFixtures => ZintFixture.InFolder("qr-mixed");

    public static IEnumerable<object[]> FeatureFixtures =>
        [.. ZintFixture.InFolder("qr-eci"), .. ZintFixture.InFolder("qr-gs1"), .. ZintFixture.InFolder("qr-sa")];

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void MatchesZint(string path) => Check(path);

    [Theory]
    [MemberData(nameof(CapacityFixtures))]
    public void MatchesZintAtCapacity(string path) => Check(path);

    [Theory]
    [MemberData(nameof(MixedFixtures))]
    public void MatchesZintOnMixedData(string path) => Check(path);

    [Theory]
    [MemberData(nameof(FeatureFixtures))]
    public void MatchesZintForEciGs1AndStructuredAppend(string path) => Check(path);

    private static void Check(string path)
    {
        ZintFixture fixture = ZintFixture.Load(path);
        if (fixture.Get("expect") == "refused")
        {
            Action encode = () => Encode(fixture);
            encode.Should().Throw<BarcodeEncodingException>().Which.Reason.Should().Be(BarcodeEncodingFailure.DataTooLong);
            return;
        }

        QrSymbol symbol = Encode(fixture);
        if (KnownDifferences.Contains(path))
        {
            // Rule 5 U-1 fallback: same size, and the symbol carries exactly the input.
            symbol.Matrix.Width.Should().Be(fixture.Rows.Count);
            ZxingOracle.Decode(symbol)!.Text.Should().Be(Encoding.UTF8.GetString(ZintFixture.Hex(fixture.Get("data-hex")!)));
            return;
        }

        symbol.Matrix.ToString().Should().Be(MatrixText.Of(fixture.Rows), MatrixText.Diff(symbol.Matrix, fixture.Rows));
    }

    private static readonly HashSet<string> KnownDifferences = LoadKnownDifferences();

    private static HashSet<string> LoadKnownDifferences()
    {
        HashSet<string> names = new(StringComparer.Ordinal);
        foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(ZintFixture.Root, "known-differences.txt")))
        {
            if (line.Length > 0 && line[0] != '#')
            {
                names.Add(line.Split('\t')[0]);
            }
        }

        return names;
    }

    internal static QrSymbol Encode(ZintFixture fixture)
    {
        string text = Encoding.UTF8.GetString(ZintFixture.Hex(fixture.Get("input-hex") ?? fixture.Get("data-hex")!));
        QrEncodeOptions options = new()
        {
            ErrorCorrection = Enum.Parse<QrErrorCorrectionLevel>(fixture.Get("ecc")!),
            Mask = (fixture.Get("command") ?? string.Empty).Contains("--mask", StringComparison.Ordinal) ? ParseMask(fixture.Get("mask")) : null,
            Version = fixture.Get("version") is string v ? int.Parse(v, System.Globalization.CultureInfo.InvariantCulture) : null,
            CharacterSet = Charset(fixture.Get("charset")),
            Fnc1 = fixture.Get("gs1") == "1" ? QrFnc1Mode.Gs1 : QrFnc1Mode.None,
        };

        if (fixture.Get("charset") == "Eci")
        {
            int eci = int.Parse(fixture.Get("eci")!, System.Globalization.CultureInfo.InvariantCulture);
            (DataUnits units, bool kanji) = eci switch
            {
                3 => (DataUnits.FromBytes(Encoding.Latin1.GetBytes(text), false), false),
                20 => (DataUnits.FromShiftJisText(text, false), true),
                _ => (DataUnits.FromBytes(Encoding.UTF8.GetBytes(text), false), false),
            };
            return QrEncoder.EncodeUnits(units, eci, kanji, options, 1, 40, null, default);
        }

        if (fixture.Get("sa-index") is string index)
        {
            QrStructuredAppendInfo info = new(
                int.Parse(index, System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(fixture.Get("sa-count")!, System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(fixture.Get("sa-parity")!, System.Globalization.CultureInfo.InvariantCulture));
            (DataUnits units, int eci, bool kanji) = QrEncoder.TextUnits(text, options.CharacterSet, false);
            if (fixture.Get("eci") is string forced)
            {
                eci = int.Parse(forced, System.Globalization.CultureInfo.InvariantCulture);
            }

            int min = options.Version ?? 1;
            int max = options.Version ?? 40;
            return QrEncoder.EncodeUnits(units, eci, kanji, options, min, max, info, default);
        }

        return QrEncoder.Encode(text, options);
    }

    private static int? ParseMask(string? mask) => mask is null ? null : int.Parse(mask, System.Globalization.CultureInfo.InvariantCulture);

    private static QrCharacterSet Charset(string? name) => name switch
    {
        "Utf8" => QrCharacterSet.Utf8,
        "Eci" => QrCharacterSet.Auto,
        "ShiftJis" => QrCharacterSet.ShiftJis,
        _ => QrCharacterSet.Latin1,
    };
}
