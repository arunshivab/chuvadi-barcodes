# DataMatrixMacro

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

The message header and trailer a Data Matrix symbol can carry as one codeword.

```csharp
public enum DataMatrixMacro
```

## Values

| Name | Description |
|---|---|
| `None` | No macro. |
| `Macro05` | The format 05 header and trailer. Pass only the data between them; a reader puts them back. |
| `Macro06` | The format 06 header and trailer. Pass only the data between them; a reader puts them back. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixMacro.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixMacro.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
