# ExifStatus

**Enum** in `Chuvadi.Barcodes.Imaging` (Imaging)

What the reader found in an image's EXIF block.

```csharp
public enum ExifStatus
```

## Values

| Name | Description |
|---|---|
| `None` | The file has no EXIF block. |
| `Ok` | The EXIF block was read; `ImageInfo.ExifOrientation` is its Orientation value (1 when absent). |
| `Malformed` | The EXIF block is malformed; orientation is reported as 1. The image itself is still read. |

---

_Source: [`src/Chuvadi.Barcodes.Imaging/ExifStatus.cs`](../../../src/Chuvadi.Barcodes.Imaging/ExifStatus.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
