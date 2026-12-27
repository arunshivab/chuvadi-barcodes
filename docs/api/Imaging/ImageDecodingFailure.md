# ImageDecodingFailure

**Enum** in `Chuvadi.Barcodes.Imaging` (Imaging)

Why an image file could not be read.

```csharp
public enum ImageDecodingFailure
```

## Values

| Name | Description |
|---|---|
| `UnsupportedFormat` | The file is neither PNG nor JPEG. |
| `Truncated` | The file ends before its structure is complete. |
| `BadSignature` | The file signature is wrong. |
| `BadChecksum` | A checksum (PNG CRC-32) doesn't match. |
| `BadStructure` | The structure breaks the format's rules (chunk or marker order, sizes, field values). |
| `CorruptCompressedData` | The compressed data is corrupt. |
| `BadHuffmanTable` | A JPEG Huffman table is invalid. |
| `UnsupportedFeature` | The file uses a legal feature these readers don't implement (for example 12-bit or arithmetic-coded JPEG). |
| `TrailingData` | Data follows the end of a PNG image (after IEND). JPEG data after EOI is not a failure: it is reported as an `ImageDecodeWarning` (Rule 5 T5-16). |

---

_Source: [`src/Chuvadi.Barcodes.Imaging/ImageDecodingFailure.cs`](../../../src/Chuvadi.Barcodes.Imaging/ImageDecodingFailure.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
