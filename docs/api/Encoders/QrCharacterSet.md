# QrCharacterSet

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

How the text overloads of the QR encoders turn characters into bytes.

```csharp
public enum QrCharacterSet
```

## Values

| Name | Description |
|---|---|
| `Auto` | ISO-8859-1 with no ECI when every character fits; otherwise UTF-8 with ECI 26 (QR Code only). |
| `Latin1` | ISO-8859-1 only; any other character is an error. No ECI is written (it is the default interpretation). |
| `Utf8` | UTF-8, always with ECI 26 (QR Code only). |
| `ShiftJis` | Shift JIS (Windows code page 932): Kanji mode for double-byte characters in the Kanji ranges, byte mode otherwise. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrCharacterSet.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrCharacterSet.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
