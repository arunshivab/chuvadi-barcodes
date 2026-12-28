# DataMatrixSegmentMode

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

The kind of a `DataMatrixSegment`.

```csharp
public enum DataMatrixSegmentMode
```

## Values

| Name | Description |
|---|---|
| `Ascii` | ASCII encodation: any byte; a digit pair takes one codeword, and values above 127 take two. |
| `C40` | C40 encodation: best for upper-case letters and digits. |
| `Text` | Text encodation: best for lower-case letters and digits. |
| `X12` | ANSI X12 encodation: upper-case letters, digits, space, `*`, `&gt;` and carriage return. |
| `Edifact` | EDIFACT encodation: characters 32 to 94. |
| `Base256` | Base 256 encodation: any bytes. |
| `Eci` | An extended channel interpretation, which tells the reader how to read the bytes that follow. |
| `Fnc1` | A GS1 separator, written as FNC1. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixSegmentMode.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixSegmentMode.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
