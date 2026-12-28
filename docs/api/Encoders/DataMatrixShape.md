# DataMatrixShape

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

Which Data Matrix sizes the encoder may choose from.

```csharp
public enum DataMatrixShape
```

## Values

| Name | Description |
|---|---|
| `Square` | The 24 square sizes, 10×10 to 144×144. |
| `Rectangle` | The 6 rectangular sizes, 8×18 to 16×48. |
| `Any` | Square and rectangular sizes: the smallest area that fits, and the square when two are equal. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixShape.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixShape.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
