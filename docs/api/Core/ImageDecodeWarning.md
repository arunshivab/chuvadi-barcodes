# ImageDecodeWarning

**Record** in `Chuvadi.Barcodes` (Core)

Something an image decoder did not decode, reported instead of being dropped silently (Rule 5 T5-16). The decoded pixels are unaffected.

```csharp
public sealed record ImageDecodeWarning(ImageDecodeWarningKind Kind, long Offset, long Length, ImageTrailerContent Trailer, string Message)
```

## Parameters

- `Kind` — What is reported.
- `Offset` — The offset in the file of the first byte concerned.
- `Length` — The number of bytes concerned.
- `Trailer` — For `ImageDecodeWarningKind.TrailingDataIgnored`, what the bytes were recognised as.
- `Message` — A sentence describing the warning, for logs.

---

_Source: [`src/Chuvadi.Barcodes/ImageDecodeWarning.cs`](../../../src/Chuvadi.Barcodes/ImageDecodeWarning.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
