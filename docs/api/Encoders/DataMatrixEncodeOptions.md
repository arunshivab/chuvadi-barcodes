# DataMatrixEncodeOptions

**Record** in `Chuvadi.Barcodes.Encoders` (Encoders)

Options for `DataMatrixEncoder`. Immutable; use `with` to change a copy. There is no error-correction option: the size fixes it (`DataMatrixSize.ErrorCorrectionCodewords`).

```csharp
public sealed record DataMatrixEncodeOptions
```

## Properties

### `Default`

__static__

```csharp
static DataMatrixEncodeOptions Default
```

Gets the default options.

### `Shape`

```csharp
DataMatrixShape Shape
```

Gets which sizes may be chosen. Not used when `Size` is set. Default `DataMatrixShape.Square`.

### `Size`

```csharp
DataMatrixSize? Size
```

Gets an exact size, or `null` to use the smallest area that fits. Can't be combined with `MinSize` or `MaxSize`.

### `MinSize`

```csharp
DataMatrixSize? MinSize
```

Gets the smallest capacity allowed: only sizes with at least as many data codewords are used. Its shape doesn't matter. `null` for no limit.

### `MaxSize`

```csharp
DataMatrixSize? MaxSize
```

Gets the largest capacity allowed: only sizes with at most as many data codewords are used. Its shape doesn't matter. `null` for no limit.

### `CharacterSet`

```csharp
DataMatrixCharacterSet CharacterSet
```

Gets how text is turned into bytes. Only `DataMatrixCharacterSet.Auto` is allowed with the byte and segment overloads. Default `DataMatrixCharacterSet.Auto`.

### `LeftoverHandling`

```csharp
DataMatrixLeftoverHandling LeftoverHandling
```

Gets what happens to characters at the end of an explicit segment that its encodation can't finish there. No effect on text and bytes, which never leave any. Default `DataMatrixLeftoverHandling.Throw`.

### `Fnc1`

```csharp
DataMatrixFnc1Mode Fnc1
```

Gets the FNC1 mode. Default `DataMatrixFnc1Mode.None`.

### `AimApplicationIndicator`

```csharp
string? AimApplicationIndicator
```

Gets the AIM application indicator for `DataMatrixFnc1Mode.Aim`: two digits `"00"`–`"99"` or one ASCII letter. Must be `null` otherwise.

### `Macro`

```csharp
DataMatrixMacro Macro
```

Gets the macro. Can't be combined with `Fnc1`, `ReaderProgramming` or an ECI. Default `DataMatrixMacro.None`.

### `ReaderProgramming`

```csharp
bool ReaderProgramming
```

Gets whether the symbol holds a message that programs the reader. Can't be combined with `Fnc1`, `Macro` or an ECI. Default `false`.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixEncodeOptions.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixEncodeOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
