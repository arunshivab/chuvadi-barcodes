# ReadOptions

**Record** in `Chuvadi.Barcodes.Decoders` (Decoders)

Options for `BarcodeReader`.

```csharp
public sealed record ReadOptions
```

## Properties

### `Formats`

```csharp
BarcodeFormats Formats
```

Gets the formats to look for: by default `BarcodeFormats.Default`, which may grow in minor versions.

### `Limits`

```csharp
ReadLimits Limits
```

Gets the limits; `ReadLimits.Default` unless set.

### `TryInverted`

```csharp
bool? TryInverted
```

Gets whether to try light-on-dark symbols; null = the `Effort`'s default (Fast: no; Normal, Thorough: yes). An explicit value always wins.

### `TryMirrored`

```csharp
bool? TryMirrored
```

Gets whether to try mirrored symbols; null = the `Effort`'s default (Fast: no; Normal, Thorough: yes). An explicit value always wins.

### `Effort`

```csharp
ReadEffort Effort
```

Gets the effort level.

### `DefaultTextEncoding`

```csharp
DefaultTextEncoding DefaultTextEncoding
```

Gets how byte data with no ECI becomes text.

---

_Source: [`src/Chuvadi.Barcodes.Decoders/ReadOptions.cs`](../../../src/Chuvadi.Barcodes.Decoders/ReadOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
