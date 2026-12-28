# DataMatrixFnc1Mode

**Enum** in `Chuvadi.Barcodes` (Core)

FNC1 use in a Data Matrix symbol.

```csharp
public enum DataMatrixFnc1Mode
```

## Values

| Name | Description |
|---|---|
| `None` | No FNC1. U+001D (GS) is ordinary data. |
| `Gs1` | FNC1 in first position: the data is a GS1 element string. U+001D (GS) marks a separator after a variable-length element and is written as FNC1. The element strings are not checked. |
| `Aim` | FNC1 in second position, after an application indicator (AIM). U+001D is ordinary data. |

---

_Source: [`src/Chuvadi.Barcodes/DataMatrixFnc1Mode.cs`](../../../src/Chuvadi.Barcodes/DataMatrixFnc1Mode.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
