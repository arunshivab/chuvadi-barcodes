# QrSegmentMode

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

The kind of a QR data segment.

```csharp
public enum QrSegmentMode
```

## Values

| Name | Description |
|---|---|
| `Numeric` | Digits 0–9. |
| `Alphanumeric` | Digits, upper-case A–Z, space and `$ % * + - . / :`. |
| `Byte` | Any bytes. |
| `Kanji` | Shift JIS double-byte characters in the Kanji ranges. |
| `Eci` | An ECI designator that changes the interpretation of the following segments. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrSegmentMode.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrSegmentMode.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
