# BitMatrix

**Class** in `Chuvadi.Barcodes` (Core)

An immutable rectangular grid of modules. `true` means dark.

```csharp
public sealed class BitMatrix : IEquatable<BitMatrix>
```

## Remarks

Instances are created by the encoders and the reader only. Equality compares size and every module.

## Properties

### `Width`

```csharp
int Width
```

Gets the number of modules per row.

### `Height`

```csharp
int Height
```

Gets the number of rows.

### `this[int x, int y]`

```csharp
bool this[int x, int y]
```

Gets whether the module at column `x`, row `y` is dark.

## Methods

### `Equals`

```csharp
bool Equals(BitMatrix? other)
```

<inheritdoc/>

### `Equals`

```csharp
override bool Equals(object? obj) => obj is BitMatrix other && Equals(other)
```

<inheritdoc/>

### `GetHashCode`

```csharp
override int GetHashCode()
```

<inheritdoc/>

### `ToString`

```csharp
override string ToString()
```

Returns the matrix as text: one line per row, `1` for dark and `0` for light, lines separated by `\n`.

**Returns:** The text form.

---

_Source: [`src/Chuvadi.Barcodes/BitMatrix.cs`](../../../src/Chuvadi.Barcodes/BitMatrix.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
