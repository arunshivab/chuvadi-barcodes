# DataMatrixSize

**Class** in `Chuvadi.Barcodes` (Core)

A Data Matrix ECC 200 symbol size. Every instance is a real size: take one from `All`, or name one with `Find` or `TryFind`.

```csharp
public sealed class DataMatrixSize : IEquatable<DataMatrixSize>
```

## Properties

### `All`

__static__

```csharp
static IReadOnlyList<DataMatrixSize> All
```

Gets every size, ordered by data codewords, then rows.

### `Rows`

```csharp
int Rows
```

Gets the module rows, finder and timing patterns included.

### `Columns`

```csharp
int Columns
```

Gets the module columns, finder and timing patterns included.

### `IsSquare`

```csharp
bool IsSquare => Rows == Columns
```

Gets whether the size is square.

### `DataCodewords`

```csharp
int DataCodewords
```

Gets the number of data codewords the size holds. In ASCII encodation a codeword holds one character or two digits.

### `ErrorCorrectionCodewords`

```csharp
int ErrorCorrectionCodewords
```

Gets the number of error-correction codewords. The size fixes it; there is no level to choose.

## Methods

### `Find`

__static__

```csharp
static DataMatrixSize Find(int rows, int columns)
```

Returns the size with these rows and columns.

**Parameters**

- `rows` — The module rows.
- `columns` — The module columns.

**Returns:** The size. <exception cref="ArgumentException">There is no such size.</exception>

### `TryFind`

__static__

```csharp
static bool TryFind(int rows, int columns, [NotNullWhen(true)] out DataMatrixSize? size)
```

Looks for the size with these rows and columns.

**Parameters**

- `rows` — The module rows.
- `columns` — The module columns.
- `size` — The size, or `null` when there is none.

**Returns:** `true` when the size exists.

### `Equals`

```csharp
bool Equals(DataMatrixSize? other) => other is not null && Rows == other.Rows && Columns == other.Columns
```

Compares rows and columns.

**Parameters**

- `other` — The other size.

**Returns:** `true` when both are the same size.

### `Equals`

```csharp
override bool Equals(object? obj) => Equals(obj as DataMatrixSize)
```

<inheritdoc/>

### `GetHashCode`

```csharp
override int GetHashCode() => HashCode.Combine(Rows, Columns)
```

<inheritdoc/>

### `ToString`

```csharp
override string ToString() => string.Create(CultureInfo.InvariantCulture, $"
```

Returns the size as rows, `x`, columns: `24x24`.

**Returns:** The text.

---

_Source: [`src/Chuvadi.Barcodes/DataMatrixSize.cs`](../../../src/Chuvadi.Barcodes/DataMatrixSize.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
