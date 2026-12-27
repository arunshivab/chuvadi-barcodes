# BarcodeFormats

**Enum** in `Chuvadi.Barcodes` (Core)

A set of symbologies, used to choose which formats a reader looks for.

```csharp
public enum BarcodeFormats
```

## Values

| Name | Description |
|---|---|
| `None` | No symbology. |
| `QrCode` | QR Code Model 2. |
| `MicroQrCode` | Micro QR Code. |
| `Default` | The recommended set: QR Code and Micro QR Code in this version. It may grow in minor versions; pass explicit formats for a fixed set. `ReadOptions.Formats` defaults to it (Rule 5 B-203, brief §5.3). |
| `All` | Every supported symbology. |

---

_Source: [`src/Chuvadi.Barcodes/BarcodeFormats.cs`](../../../src/Chuvadi.Barcodes/BarcodeFormats.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
