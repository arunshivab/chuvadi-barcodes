# QrEncodeOptions

**Record** in `Chuvadi.Barcodes.Encoders` (Encoders)

Options for `QrEncoder`. Immutable; use `with` to change a copy.

```csharp
public sealed record QrEncodeOptions
```

## Properties

### `Default`

__static__

```csharp
static QrEncodeOptions Default
```

Gets the default options.

### `ErrorCorrection`

```csharp
QrErrorCorrectionLevel ErrorCorrection
```

Gets the error-correction level. Default `QrErrorCorrectionLevel.M`.

### `Version`

```csharp
int? Version
```

Gets an exact version (1–40), or `null` to use the smallest version from `MinVersion` to `MaxVersion` that fits. Can't be combined with those two.

### `MinVersion`

```csharp
int? MinVersion
```

Gets the smallest version allowed (1–40), or `null` for 1.

### `MaxVersion`

```csharp
int? MaxVersion
```

Gets the largest version allowed (1–40), or `null` for 40.

### `Mask`

```csharp
int? Mask
```

Gets a fixed mask (0–7), or `null` to choose the mask with the lowest penalty.

### `CharacterSet`

```csharp
QrCharacterSet CharacterSet
```

Gets how text is turned into bytes. Only `QrCharacterSet.Auto` is allowed with the byte and segment overloads. Default `QrCharacterSet.Auto`.

### `Fnc1`

```csharp
QrFnc1Mode Fnc1
```

Gets the FNC1 mode. Default `QrFnc1Mode.None`.

### `AimApplicationIndicator`

```csharp
string? AimApplicationIndicator
```

Gets the AIM application indicator for `QrFnc1Mode.Aim`: two digits `"00"`–`"99"` or one ASCII letter. Must be `null` otherwise.

### `BoostErrorCorrection`

```csharp
bool BoostErrorCorrection
```

Gets whether to raise the error-correction level when that doesn't make the symbol larger. Default `false`: the requested level is exactly what is encoded.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrEncodeOptions.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrEncodeOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
