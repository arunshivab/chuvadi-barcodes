# DefaultTextEncoding

**Enum** in `Chuvadi.Barcodes.Decoders` (Decoders)

How byte-mode data with no ECI in force becomes text (Rule 5 B-56, D-431 Q-6).

```csharp
public enum DefaultTextEncoding
```

## Values

| Name | Description |
|---|---|
| `Latin1` | ISO-8859-1, the specification's default interpretation; never guesses. |
| `Utf8IfValid` | UTF-8 when those bytes are valid UTF-8 and contain at least one multi-byte sequence; otherwise ISO-8859-1. A heuristic, reported as `TextSource.Utf8Heuristic`. |

---

_Source: [`src/Chuvadi.Barcodes.Decoders/DefaultTextEncoding.cs`](../../../src/Chuvadi.Barcodes.Decoders/DefaultTextEncoding.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
