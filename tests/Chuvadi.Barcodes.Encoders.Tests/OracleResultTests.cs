using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>
/// Checks the committed zxing-cpp round-trip results (tools/zxingcpp_roundtrip.py) still
/// describe the current encoder: every case re-encodes to the recorded matrix, and zxing-cpp
/// decoded every recorded matrix correctly.
/// </summary>
public sealed class OracleResultTests
{
    public static IEnumerable<object[]> Cases()
    {
        foreach (string line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Oracles", "zxingcpp-roundtrip.tsv")))
        {
            if (line.Length > 0 && line[0] != '#')
            {
                yield return [line];
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ZxingCppDecodedTheCurrentMatrix(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        string[] f = line.Split('\t');
        string text = Encoding.UTF8.GetString(Convert.FromHexString(f[5]));
        MatrixSymbol symbol = f[1] == "microqr"
            ? MicroQrEncoder.Encode(text, new MicroQrEncodeOptions
            {
                ErrorCorrection = Enum.Parse<MicroQrErrorCorrectionLevel>(f[2]),
                CharacterSet = Enum.Parse<QrCharacterSet>(f[3]),
            })
            : QrEncoder.Encode(text, new QrEncodeOptions
            {
                ErrorCorrection = Enum.Parse<QrErrorCorrectionLevel>(f[2]),
                CharacterSet = Enum.Parse<QrCharacterSet>(f[3]),
                Fnc1 = f[4].Length == 0 ? QrFnc1Mode.None : (f[4] == "gs1" ? QrFnc1Mode.Gs1 : QrFnc1Mode.Aim),
                AimApplicationIndicator = f[4].StartsWith("aim:", StringComparison.Ordinal) ? f[4][4..] : null,
            });
        string hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(symbol.Matrix.ToString())));
        hash.Should().Be(f[6], "the committed zxing-cpp result must be for the current encoder output (re-run tools/zxingcpp_roundtrip.py)");
        f[9].Should().Be("1", "zxing-cpp must have decoded the input exactly");
    }
}
