using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Module-for-module comparison with the Zint 2.13.0 golden fixtures (Micro QR).</summary>
public sealed class MicroQrFixtureTests
{
    public static IEnumerable<object[]> Fixtures => ZintFixture.InFolder("microqr");

    public static IEnumerable<object[]> MoreFixtures =>
        [.. ZintFixture.InFolder("microqr-capacity"), .. ZintFixture.InFolder("microqr-mixed")];

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void MatchesZint(string path) => Check(path);

    [Theory]
    [MemberData(nameof(MoreFixtures))]
    public void MatchesZintAtCapacityAndOnMixedData(string path) => Check(path);

    private static void Check(string path)
    {
        ZintFixture fixture = ZintFixture.Load(path);
        if (fixture.Get("expect") == "refused")
        {
            Action encode = () => Encode(fixture);
            encode.Should().Throw<BarcodeEncodingException>().Which.Reason.Should().Be(BarcodeEncodingFailure.DataTooLong);
            return;
        }

        MicroQrSymbol symbol = Encode(fixture);
        symbol.Matrix.ToString().Should().Be(MatrixText.Of(fixture.Rows), MatrixText.Diff(symbol.Matrix, fixture.Rows));
    }

    internal static MicroQrSymbol Encode(ZintFixture fixture)
    {
        string text = Encoding.UTF8.GetString(ZintFixture.Hex(fixture.Get("input-hex") ?? fixture.Get("data-hex")!));
        string command = fixture.Get("command") ?? string.Empty;
        int size = fixture.Rows.Count;

        // Zint lets level L pick M1; under D-431 Q-14 (b) M1 is chosen only for DetectionOnly, so an
        // M1 fixture is checked with DetectionOnly (the same symbol).
        MicroQrErrorCorrectionLevel level = size == 11 || fixture.Get("version") == "1"
            ? MicroQrErrorCorrectionLevel.DetectionOnly
            : Enum.Parse<MicroQrErrorCorrectionLevel>(fixture.Get("ecc")!);
        MicroQrEncodeOptions options = new()
        {
            ErrorCorrection = level,
            Mask = command.Contains("--mask", StringComparison.Ordinal) ? int.Parse(fixture.Get("mask")!, CultureInfo.InvariantCulture) : null,
            Version = fixture.Get("version") is string v ? int.Parse(v, CultureInfo.InvariantCulture) : null,
            CharacterSet = fixture.Get("charset") == "ShiftJis" ? QrCharacterSet.ShiftJis : QrCharacterSet.Latin1,
        };
        return MicroQrEncoder.Encode(text, options);
    }
}
