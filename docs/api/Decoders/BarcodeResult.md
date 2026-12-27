# BarcodeResult

**Class** in `Chuvadi.Barcodes.Decoders` (Decoders)

One symbol read from an image. The top level holds facts every symbology has; what is particular to a family is in its details object, such as `Qr` (Rule 5 A-208 (b′)).

```csharp
public sealed class BarcodeResult
```

## Properties

### `Format`

```csharp
BarcodeFormat Format
```

Gets the symbology.

### `Bytes`

```csharp
ReadOnlyMemory<byte> Bytes => _bytes
```

Gets the payload bytes exactly as decoded, without ECI escape sequences (for QR, the segments' bytes in order: see `DecodedSegment.Bytes`).

### `Text`

```csharp
string? Text
```

Gets the text, decoded strictly; null when `TextError` says why. Never contains a substituted U+FFFD.

### `TextError`

```csharp
TextDecodingFailure? TextError
```

Gets why `Text` is null, or null when it isn't.

### `TextSource`

```csharp
TextSource TextSource
```

Gets where the text interpretation came from.

### `SymbologyIdentifier`

```csharp
SymbologyIdentifier SymbologyIdentifier
```

Gets the symbology identifier for the data as returned ("]Q1", "]Q3" or "]Q5" for the QR family; see `Chuvadi.Barcodes.SymbologyIdentifier`).

### `IsGs1`

```csharp
bool IsGs1
```

Gets whether the symbol marks its data as GS1 element strings (FNC1 in first position).

### `Eci`

```csharp
int? Eci
```

Gets the first ECI in the symbol, or null.

### `StructuredAppend`

```csharp
QrStructuredAppendInfo? StructuredAppend
```

Gets the structured-append header, or null.

### `Corners`

```csharp
IReadOnlyList<ImagePoint> Corners
```

Gets the four corners of the symbol (without quiet zone) in input pixels, clockwise from the corner at the top-left finder pattern as stored.

### `Mirrored`

```csharp
bool Mirrored
```

Gets whether the symbol was read mirrored.

### `Inverted`

```csharp
bool Inverted
```

Gets whether the symbol was read light-on-dark.

### `Qr`

```csharp
QrDetails? Qr
```

Gets the QR Code and Micro QR Code details; null for other symbologies.

---

_Source: [`src/Chuvadi.Barcodes.Decoders/BarcodeResult.cs`](../../../src/Chuvadi.Barcodes.Decoders/BarcodeResult.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
