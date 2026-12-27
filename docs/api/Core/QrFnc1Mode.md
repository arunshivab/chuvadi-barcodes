# QrFnc1Mode

**Enum** in `Chuvadi.Barcodes` (Core)

FNC1 use in a QR Code symbol.

```csharp
public enum QrFnc1Mode
```

## Values

| Name | Description |
|---|---|
| `None` | No FNC1. |
| `Gs1` | FNC1 in first position: the data is a GS1 element string. U+001D (GS) marks a separator after a variable-length element. |
| `Aim` | FNC1 in second position, with an application indicator (AIM). |

---

_Source: [`src/Chuvadi.Barcodes/QrFnc1Mode.cs`](../../../src/Chuvadi.Barcodes/QrFnc1Mode.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
