# QrSymbol

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

An encoded QR Code Model 2 symbol.

```csharp
public sealed class QrSymbol : MatrixSymbol
```

## Properties

### `Version`

```csharp
int Version
```

Gets the version (1–40); the symbol is 4 × version + 17 modules square.

### `ErrorCorrection`

```csharp
QrErrorCorrectionLevel ErrorCorrection
```

Gets the error-correction level encoded.

### `Mask`

```csharp
int Mask
```

Gets the mask pattern used (0–7).

### `Segments`

```csharp
IReadOnlyList<QrSegment> Segments
```

Gets the data segments actually encoded, in order (ECI segments included; structured-append and FNC1 headers are not segments).

### `StructuredAppend`

```csharp
QrStructuredAppendInfo? StructuredAppend
```

Gets the structured-append header, or `null` for a standalone symbol.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrSymbol.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrSymbol.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
