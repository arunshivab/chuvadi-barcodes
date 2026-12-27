# MicroQrErrorCorrectionLevel

**Enum** in `Chuvadi.Barcodes` (Core)

The error-correction levels of Micro QR Code.

```csharp
public enum MicroQrErrorCorrectionLevel
```

## Remarks

M1 offers error detection only; M2 and M3 offer L and M; M4 offers L, M and Q.

## Values

| Name | Description |
|---|---|
| `DetectionOnly` | Error detection only (M1). |
| `L` | Level L. |
| `M` | Level M. |
| `Q` | Level Q (M4 only). |

---

_Source: [`src/Chuvadi.Barcodes/MicroQrErrorCorrectionLevel.cs`](../../../src/Chuvadi.Barcodes/MicroQrErrorCorrectionLevel.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
