# DecodedSegmentMode

**Enum** in `Chuvadi.Barcodes.Decoders` (Decoders)

The data mode of a decoded segment.

```csharp
public enum DecodedSegmentMode
```

## Values

| Name | Description |
|---|---|
| `Numeric` | Numeric mode: digits. |
| `Alphanumeric` | Alphanumeric mode: digits, capitals, space and `$%*+-./:`. |
| `Byte` | Byte mode. |
| `Kanji` | Kanji mode: Shift JIS double-byte characters. |

---

_Source: [`src/Chuvadi.Barcodes.Decoders/DecodedSegmentMode.cs`](../../../src/Chuvadi.Barcodes.Decoders/DecodedSegmentMode.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
