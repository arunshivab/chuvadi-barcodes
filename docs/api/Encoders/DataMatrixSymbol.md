# DataMatrixSymbol

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

An encoded Data Matrix symbol.

```csharp
public sealed class DataMatrixSymbol : MatrixSymbol
```

## Properties

### `Size`

```csharp
DataMatrixSize Size
```

Gets the size encoded. The matrix is `DataMatrixSize.Columns` wide and `DataMatrixSize.Rows` high.

### `Segments`

```csharp
IReadOnlyList<DataMatrixSegment> Segments
```

Gets the segments actually encoded, in order, ECI and GS1 separators included. The FNC1 mode, macro and reader-programming marks are not segments; the properties below report them.

### `Fnc1`

```csharp
DataMatrixFnc1Mode Fnc1
```

Gets the FNC1 mode encoded.

### `Macro`

```csharp
DataMatrixMacro Macro
```

Gets the macro encoded.

### `ReaderProgramming`

```csharp
bool ReaderProgramming
```

Gets whether the symbol is marked as reader programming.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixSymbol.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixSymbol.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
