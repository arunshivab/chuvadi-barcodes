# ReadLimits

**Record** in `Chuvadi.Barcodes` (Core)

Safety limits for reading images and symbols. `Default` applies unless a caller passes another instance; `ForTrustedInput` lifts them for input the caller trusts. Single limits are changed with `with`, e.g. `ReadLimits.Default with { MaxPixels = 12_000_000 }`; every value must be 1 or more.

```csharp
public sealed record ReadLimits
```

## Properties

### `Default`

__static__

```csharp
static ReadLimits Default
```

Gets the default limits (D-429, D-431).

### `MaxPixels`

```csharp
long MaxPixels
```

Gets the largest image allowed, in pixels.

### `MaxWidth`

```csharp
int MaxWidth
```

Gets the largest width allowed, in pixels.

### `MaxHeight`

```csharp
int MaxHeight
```

Gets the largest height allowed, in pixels.

### `MaxFinderCandidates`

```csharp
int MaxFinderCandidates
```

Gets the most finder-pattern candidates kept per image.

### `MaxSymbolAttempts`

```csharp
int MaxSymbolAttempts
```

Gets the most symbol decoding attempts per image.

### `MaxResults`

```csharp
int MaxResults
```

Gets the most results returned per image.

### `MaxGroupingEvaluations`

```csharp
long MaxGroupingEvaluations
```

Gets the most finder-grouping evaluations (pair tests plus triples scored) per image.

### `MaxWorkingBytes`

```csharp
long MaxWorkingBytes
```

Gets the most working memory, in bytes, that any one buffer or structure a call builds may take: image copies, thresholds, decode buffers, and the runs, components, candidates and groupings of finder detection. Each is planned before it is built (and, for the ones that grow, again as it grows) and the call throws `BarcodeLimitExceededException` when a plan passes this limit, whatever the other limits are set to.

### `MaxAncillaryChunkBytes`

```csharp
int MaxAncillaryChunkBytes
```

Gets the largest PNG ancillary chunk accepted, in bytes.

## Methods

### `ForTrustedInput`

__static__

```csharp
static ReadLimits ForTrustedInput()
```

Returns limits with no caps beyond what the formats themselves allow.

**Returns:** The trusted-input limits.

---

_Source: [`src/Chuvadi.Barcodes/ReadLimits.cs`](../../../src/Chuvadi.Barcodes/ReadLimits.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
