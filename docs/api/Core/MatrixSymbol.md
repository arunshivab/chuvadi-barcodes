# MatrixSymbol

**Class** in `Chuvadi.Barcodes` (Core)

An encoded two-dimensional symbol: its module grid and its required quiet zone.

```csharp
public abstract class MatrixSymbol
```

## Properties

### `Format`

```csharp
BarcodeFormat Format
```

Gets the symbology.

### `Matrix`

```csharp
BitMatrix Matrix
```

Gets the module grid, without quiet zone.

### `QuietZoneModules`

```csharp
int QuietZoneModules
```

Gets the quiet zone the symbology requires on every side, in modules (4 for QR Code, 2 for Micro QR Code, 1 for Data Matrix). It is the minimum; in print, a larger quiet zone, set in the renderer's options, is often safer.

---

_Source: [`src/Chuvadi.Barcodes/MatrixSymbol.cs`](../../../src/Chuvadi.Barcodes/MatrixSymbol.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
