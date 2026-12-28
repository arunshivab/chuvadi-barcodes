# DataMatrixCharacterSet

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

How the text overload of the Data Matrix encoder turns characters into bytes.

```csharp
public enum DataMatrixCharacterSet
```

## Values

| Name | Description |
|---|---|
| `Auto` | ISO-8859-1 with no ECI when every character fits; otherwise UTF-8 with ECI 26. |
| `Latin1` | ISO-8859-1 only; any other character is an error, never replaced. No ECI is written (it is the default interpretation). |
| `Utf8` | UTF-8, always with ECI 26. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixCharacterSet.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixCharacterSet.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
