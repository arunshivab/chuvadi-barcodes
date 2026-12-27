# TextSource

**Enum** in `Chuvadi.Barcodes.Decoders` (Decoders)

Where the interpretation behind `BarcodeResult.Text` came from.

```csharp
public enum TextSource
```

## Values

| Name | Description |
|---|---|
| `Eci` | An ECI in the symbol named the character set. |
| `KanjiMode` | The data is Kanji mode only (Shift JIS by definition), with numeric or alphanumeric data at most. |
| `SpecDefault` | No ECI: the specification's default, ISO-8859-1 (plain ASCII for numeric and alphanumeric data). Used with `DefaultTextEncoding.Latin1`, and by `DefaultTextEncoding.Utf8IfValid` when the bytes aren't UTF-8. |
| `Utf8Heuristic` | No ECI: the bytes were valid UTF-8 with multi-byte sequences, so `DefaultTextEncoding.Utf8IfValid` read them as UTF-8. |

---

_Source: [`src/Chuvadi.Barcodes.Decoders/TextSource.cs`](../../../src/Chuvadi.Barcodes.Decoders/TextSource.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
