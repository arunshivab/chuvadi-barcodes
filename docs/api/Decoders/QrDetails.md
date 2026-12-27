# QrDetails

**Class** in `Chuvadi.Barcodes.Decoders` (Decoders)

What a QR Code or Micro QR Code symbol held beyond its data: version, mask, error-correction level, how much correction was needed, and its data segments (Rule 5 A-208 (b′), Q-202).

```csharp
public sealed class QrDetails
```

## Properties

### `Version`

```csharp
int Version
```

Gets the version: 1–40 for QR Code, 1–4 (M1–M4) for Micro QR Code.

### `Mask`

```csharp
int Mask
```

Gets the data mask pattern used.

### `QrLevel`

```csharp
QrErrorCorrectionLevel? QrLevel
```

Gets the QR Code error-correction level; null for Micro QR Code.

### `MicroQrLevel`

```csharp
MicroQrErrorCorrectionLevel? MicroQrLevel
```

Gets the Micro QR Code error-correction level; null for QR Code.

### `Segments`

```csharp
IReadOnlyList<DecodedSegment> Segments
```

Gets the data segments with their modes and the ECI in force.

### `NonStandardPadding`

```csharp
bool NonStandardPadding
```

Gets whether pad codewords other than the standard alternating 0xEC, 0x11 were present.

### `Fnc1`

```csharp
QrFnc1Mode Fnc1
```

Gets the FNC1 mode.

### `AimApplicationIndicator`

```csharp
string? AimApplicationIndicator
```

Gets the AIM application indicator ("00"–"99" or one letter) for `QrFnc1Mode.Aim`; otherwise null.

### `CorrectedCodewords`

```csharp
int CorrectedCodewords
```

Gets the number of codewords corrected (errors not marked as erasures).

### `ErasedCodewords`

```csharp
int ErasedCodewords
```

Gets the number of codewords treated as erasures.

---

_Source: [`src/Chuvadi.Barcodes.Decoders/QrDetails.cs`](../../../src/Chuvadi.Barcodes.Decoders/QrDetails.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
