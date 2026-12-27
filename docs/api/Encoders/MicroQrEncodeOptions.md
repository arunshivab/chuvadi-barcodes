# MicroQrEncodeOptions

**Record** in `Chuvadi.Barcodes.Encoders` (Encoders)

Options for `MicroQrEncoder`. Immutable; use `with` to change a copy.

```csharp
public sealed record MicroQrEncodeOptions
```

## Properties

### `Default`

__static__

```csharp
static MicroQrEncodeOptions Default
```

Gets the default options.

### `ErrorCorrection`

```csharp
MicroQrErrorCorrectionLevel ErrorCorrection
```

Gets the error-correction level. Default `MicroQrErrorCorrectionLevel.L`. `MicroQrErrorCorrectionLevel.DetectionOnly` means M1 (the only version without correction); any other level never selects M1.

### `Version`

```csharp
int? Version
```

Gets an exact version (1–4 for M1–M4), or `null` for the smallest that fits. Version 1 requires `MicroQrErrorCorrectionLevel.DetectionOnly`.

### `Mask`

```csharp
int? Mask
```

Gets a fixed mask (0–3), or `null` to choose automatically.

### `CharacterSet`

```csharp
QrCharacterSet CharacterSet
```

Gets how text is turned into bytes: `QrCharacterSet.Auto` and `QrCharacterSet.Latin1` mean ISO-8859-1; `QrCharacterSet.ShiftJis` uses Kanji mode where it can. `QrCharacterSet.Utf8` is not available (Micro QR has no ECI).

---

_Source: [`src/Chuvadi.Barcodes.Encoders/MicroQrEncodeOptions.cs`](../../../src/Chuvadi.Barcodes.Encoders/MicroQrEncodeOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
