using System;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>The headers written before the data segments, in this order: structured append, FNC1, ECI.</summary>
internal sealed class HeaderPlan
{
    public HeaderPlan(QrStructuredAppendInfo? structuredAppend, int eci, QrFnc1Mode fnc1, string? aimIndicator)
    {
        StructuredAppend = structuredAppend;
        Eci = eci;
        Fnc1 = fnc1;
        AimIndicatorValue = fnc1 == QrFnc1Mode.Aim ? IndicatorValue(aimIndicator!) : -1;
    }

    public QrStructuredAppendInfo? StructuredAppend { get; }

    public int Eci { get; }

    public QrFnc1Mode Fnc1 { get; }

    public int AimIndicatorValue { get; }

    public int Bits =>
        (StructuredAppend is null ? 0 : 20)
        + (Eci >= 0 ? QrBitStream.EciBits(Eci) : 0)
        + Fnc1 switch
        {
            QrFnc1Mode.Gs1 => 4,
            QrFnc1Mode.Aim => 12,
            _ => 0,
        };

    /// <summary>Validates the FNC1 options.</summary>
    public static void Validate(QrFnc1Mode fnc1, string? aimIndicator)
    {
        if (!Enum.IsDefined(fnc1))
        {
            throw new ArgumentOutOfRangeException(nameof(fnc1), fnc1, "Unknown FNC1 mode.");
        }

        if (fnc1 != QrFnc1Mode.Aim)
        {
            if (aimIndicator is not null)
            {
                throw new ArgumentException("AimApplicationIndicator is only used with Fnc1 = Aim.", nameof(aimIndicator));
            }

            return;
        }

        if (aimIndicator is null || IndicatorValue(aimIndicator) < 0)
        {
            throw new ArgumentException("AimApplicationIndicator must be two digits 00–99 or one ASCII letter.", nameof(aimIndicator));
        }
    }

    public void Write(BitSink sink)
    {
        if (StructuredAppend is not null)
        {
            QrBitStream.WriteStructuredAppend(sink, StructuredAppend);
        }

        if (Fnc1 == QrFnc1Mode.Gs1)
        {
            sink.Write(0b0101, 4);
        }
        else if (Fnc1 == QrFnc1Mode.Aim)
        {
            sink.Write(0b1001, 4);
            sink.Write(AimIndicatorValue, 8);
        }

        // ECI after FNC1: the order Zint writes (Rule 5 U-8, inferred from oracle output).
        if (Eci >= 0)
        {
            QrBitStream.WriteEci(sink, Eci);
        }
    }

    /// <summary>Application indicator: two digits as their value 0–99; a letter as its ASCII code plus 100 (U-18: confirmed against Zint).</summary>
    private static int IndicatorValue(string indicator)
    {
        if (indicator.Length == 2 && char.IsAsciiDigit(indicator[0]) && char.IsAsciiDigit(indicator[1]))
        {
            return ((indicator[0] - '0') * 10) + (indicator[1] - '0');
        }

        if (indicator.Length == 1 && char.IsAsciiLetter(indicator[0]))
        {
            return indicator[0] + 100;
        }

        return -1;
    }
}
