# ImageDecodeWarningKind

**Enum** in `Chuvadi.Barcodes` (Core)

What an `ImageDecodeWarning` reports.

```csharp
public enum ImageDecodeWarningKind
```

## Values

| Name | Description |
|---|---|
| `TrailingDataIgnored` | Bytes after the end of the image were not decoded: the image was decoded from the file up to its end marker, and `ImageDecodeWarning.Length` bytes after it were ignored. |

---

_Source: [`src/Chuvadi.Barcodes/ImageDecodeWarningKind.cs`](../../../src/Chuvadi.Barcodes/ImageDecodeWarningKind.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
