# BarcodeEncodingFailure

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

Why an encode call failed.

```csharp
public enum BarcodeEncodingFailure
```

## Values

| Name | Description |
|---|---|
| `DataTooLong` | The data does not fit in the largest symbol allowed by the options. |
| `UnencodableCharacter` | A character cannot be represented in the character set in use. |
| `LoneSurrogate` | The text holds a UTF-16 surrogate that is not part of a valid pair. |
| `ModeNotAllowed` | The symbol version cannot carry a mode the data needs (for example byte mode in Micro QR M1 or M2). |
| `FeatureNotAllowed` | The symbology does not offer a requested feature (for example ECI in Micro QR). |
| `InvalidSegmentContent` | A segment's content does not suit its mode. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/BarcodeEncodingFailure.cs`](../../../src/Chuvadi.Barcodes.Encoders/BarcodeEncodingFailure.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
