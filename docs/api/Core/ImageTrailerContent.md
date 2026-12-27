# ImageTrailerContent

**Enum** in `Chuvadi.Barcodes` (Core)

What ignored trailing data was recognised as. Phone cameras commonly append data after the main image: a second, smaller JPEG (a preview) and vendor blocks. Recognition is by signature only; the trailing data is never decoded or interpreted.

```csharp
public enum ImageTrailerContent
```

## Values

| Name | Description |
|---|---|
| `Unknown` | Not recognised. |
| `EmbeddedJpeg` | The trailing data starts with a JPEG start-of-image marker (FF D8 FF): an embedded JPEG. |
| `VendorTrailer` | The trailing data ends with the ASCII signature "SEFT", which some phone cameras put at the end of a vendor trailer block. |

---

_Source: [`src/Chuvadi.Barcodes/ImageTrailerContent.cs`](../../../src/Chuvadi.Barcodes/ImageTrailerContent.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
