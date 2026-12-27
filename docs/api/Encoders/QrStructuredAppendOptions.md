# QrStructuredAppendOptions

**Record** in `Chuvadi.Barcodes.Encoders` (Encoders)

Options for `QrEncoder.EncodeStructuredAppend(string, QrStructuredAppendOptions?, System.Threading.CancellationToken)`. Immutable.

```csharp
public sealed record QrStructuredAppendOptions
```

## Properties

### `Default`

__static__

```csharp
static QrStructuredAppendOptions Default
```

Gets the default options.

### `ErrorCorrection`

```csharp
QrErrorCorrectionLevel ErrorCorrection
```

Gets the error-correction level of every symbol. Default `QrErrorCorrectionLevel.M`.

### `MaxVersion`

```csharp
int MaxVersion
```

Gets the largest version any symbol may use (1–40). Default 40. All symbols of a set share one version.

### `Count`

```csharp
int? Count
```

Gets a fixed number of symbols (2–16), or `null` for the smallest number that fits at `MaxVersion`.

### `Mask`

```csharp
int? Mask
```

Gets a fixed mask (0–7) for every symbol, or `null` to choose per symbol.

### `CharacterSet`

```csharp
QrCharacterSet CharacterSet
```

Gets how text is turned into bytes. Default `QrCharacterSet.Auto`.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrStructuredAppendOptions.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrStructuredAppendOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
