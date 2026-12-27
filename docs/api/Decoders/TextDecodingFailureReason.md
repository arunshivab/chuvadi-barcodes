# TextDecodingFailureReason

**Enum** in `Chuvadi.Barcodes.Decoders` (Decoders)

Why `BarcodeResult.Text` is null.

```csharp
public enum TextDecodingFailureReason
```

## Values

| Name | Description |
|---|---|
| `InvalidBytes` | Bytes that are not valid in the character set in force (see `TextDecodingFailure.Offset`). |
| `UnsupportedEci` | An ECI whose character set this library can't decode (see `TextDecodingFailure.Eci`). |
| `BinaryData` | ECI 899: the data is binary by declaration. |

---

_Source: [`src/Chuvadi.Barcodes.Decoders/TextDecodingFailureReason.cs`](../../../src/Chuvadi.Barcodes.Decoders/TextDecodingFailureReason.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
