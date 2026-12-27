# MicroQrSymbol

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

An encoded Micro QR Code symbol.

```csharp
public sealed class MicroQrSymbol : MatrixSymbol
```

## Properties

### `Version`

```csharp
int Version
```

Gets the version (1–4 for M1–M4); the symbol is 2 × version + 9 modules square.

### `ErrorCorrection`

```csharp
MicroQrErrorCorrectionLevel ErrorCorrection
```

Gets the error-correction level encoded.

### `Mask`

```csharp
int Mask
```

Gets the mask pattern used (0–3).

### `Segments`

```csharp
IReadOnlyList<QrSegment> Segments
```

Gets the data segments actually encoded, in order.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/MicroQrSymbol.cs`](../../../src/Chuvadi.Barcodes.Encoders/MicroQrSymbol.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
