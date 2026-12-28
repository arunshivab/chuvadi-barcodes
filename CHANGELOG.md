# Changelog

All notable changes to Chuvadi.Barcodes are recorded here. Versions follow SemVer; all
packages share one version (mono-versioning).

## [0.2.0] - 2026-12-29

Data Matrix encoding, and a reader that reads more real photos. No breaking change: every 0.1.0
call compiles and behaves as before, except that more codes are read.

### Data Matrix encoder (new)
- `DataMatrixEncoder` writes Data Matrix ECC 200 from text, bytes or explicit segments, in 29
  sizes: 23 squares, 10×10 to 132×132, and the 6 standard rectangles, 8×18 to 16×48. It uses all
  six encodations (ASCII, C40, Text, X12, EDIFACT, Base 256), chosen for the smallest symbol.
- GS1 and AIM FNC1, ECI numbers 0 to 999999, macros 05 and 06, and reader programming. Text is
  written as ISO-8859-1 without ECI when every character fits, else as UTF-8 with ECI 26.
- Nothing changes silently: characters that forced Latin-1 lacks are refused with their index,
  and characters an explicit segment can't finish in its encodation are refused unless
  `LeftoverHandling` is `WriteInAscii`.
- Not in 0.2.0: the 144×144 size (listed in `DataMatrixSize.All`, refused with
  `FeatureNotAllowed`, also when the data would need it, as 2,609 digits would), structured
  append, and DMRE, the extended rectangles. Data Matrix is
  encoded only; `BarcodeReader` does not read it.

### Reader
Real-photo reading, shoot 1's held-out half (measured, never tuned on): 156 → 180 of 273 codes
(57.1 % → 65.9 %); zxing-cpp 3.2.2 65.9 %. Synthetic camera corpus: QR 3,635 → 3,815 of 4,480
(81.1 % → 85.2 %), Micro QR 981 → 1,009 of 1,280 (76.6 % → 78.8 %). Wrong reads 0. For QR,
zxing-cpp 3.2.2 reads no camera image that this reader misses; for Micro QR it reads 15. Tables:
`docs/design/08-0.2.0-benchmark.md`.

- Finds finder patterns whose ring blur has joined to neighbouring dark modules: the core alone is
  accepted when the 1:1:3:1:1 runs through its centre pass on both axes (D-042). Camera corpus:
  QR 3,635 → 3,654, Micro QR 981 → 990; 0 wrong reads.
- In images over 4 MP, a failed attempt gets one more try with its finder patterns re-measured at
  full resolution, so small codes found on the reduced copy read more often (D-044). These retries
  run only after every first attempt, so they never use budget another code's first attempt needs
  (D-045).
- Reads Micro QR seen at a steep angle and blurred: a failed Micro QR finder gets a second look,
  after every first attempt, that finds the finder's edges without assuming square modules
  (D-053). Camera corpus Micro QR 990 → 1,002; tuning photos +3; none lost; 0 wrong reads.
- Reads large QR codes photographed at a steep angle, with one side much nearer the camera: the
  timing patterns are measured from each finder's own outer ring and followed as the module size
  changes, and the module grid is fitted through every timing module found (D-054). Camera corpus
  QR 3,654 → 3,670; tuning photos +2; none lost; 0 wrong reads.
- Finds finder patterns with a gap in the outer ring where the centre line crosses it (glare, a
  fold, a print gap) or a fleck in the core: when the usual test finds nothing, a lenient one
  tries the lines either side and ignores one-pixel specks, without changing any finder the
  usual test finds (D-055). Camera corpus QR 3,670 → 3,705, Micro QR 1,002 → 1,009; tuning
  photos +2; none lost; 0 wrong reads.
- Counts the timing patterns of QR codes squashed by a steep angle, whose modules are much longer
  along one axis than the finders' size suggests (D-056). Camera corpus QR +1; none lost.
- Reads small QR codes (versions 2–6) on a page that isn't flat: the module grid from the finders
  and the alignment pattern is corrected along the timing patterns (D-058). Tuning photos +2;
  none lost; 0 wrong reads.
- Reads QR codes where a hard shadow or heavy noise throws off the corner estimated from the
  finder edges: the map from the three finder centres is accepted when it fits the timing
  patterns and the other doesn't (D-059). Camera corpus QR 3,706 → 3,737; none lost; 0 wrong
  reads.
- Reads QR codes with one finder pattern hidden (a hard shadow edge, glare, a sticker): when only
  two finders are found, the third is placed where a square symbol puts it and the symbol is
  tried from its timing patterns, after every other attempt and within the same budget (D-060).
  Camera corpus QR 3,737 → 3,775; none lost; 0 wrong reads.
- Reads large QR codes at a very steep angle where only one of the two timing patterns can be
  counted: when that pattern has counted the size, the other direction's perspective is found by
  trying where the symbol's half-way point lies, and the map is used only if it fits both timing
  patterns (D-067). Camera corpus QR +25; none lost; 0 wrong reads.
- Reads QR codes crossed by a hard, straight shadow edge: when the quiet zone shows such an edge,
  each side of it gets its own threshold, as a last try for each map (D-068). Camera corpus QR
  +12; none lost; 0 wrong reads.
- For small QR codes (versions 1–6) crossed by such an edge, the shadow-split try is repeated
  with the module grid moved by a fifth of a module in each direction, since a fraction of a
  pixel decides the modules next to the edge (D-069). Camera corpus QR +3; none lost; 0 wrong
  reads.

### Rendering
- SVG, PNG and raster output draw a rectangular module grid at its true width and height; before,
  the width was used for both sides (D-051). Square symbols render byte-identically. Needed for
  Data Matrix rectangles.

### Testing
- Every clean-image read test row now runs: eight rows repeated an earlier row and were skipped
  (D-052).
- Read limits are checked by count, not by the clock: an internal `ReadStats` records every
  detection pass and Thorough tile (candidates found and grouped, grouping evaluations, planned
  bytes) and every call (attempts, rejections, Micro QR finders tried, results). The flood tests
  keep their clock limits: 10 s on the finder flood (D-043) and a 60 s hang backstop on the 40 MP
  Thorough flood (D-041). No public API change.
- A conformance test checks every public member of the five packages against `docs/api` by
  reflection, so the API reference can't fall behind the code again (D-040).
- A second photo set for 0.2.0's held-out judgement: new sheets with the same layouts and new text
  (`corpus/photo-sheets-2`), a 160-shot list, a script that names the photos in capture order, and
  benchmark support for the new set (D-046).
- Data Matrix: 433 tests, among them a black-box round trip through outside decoders (422
  symbols) and 116 Zint digit fixtures matched module for module.

## [0.1.0]

A clean-room rewrite (D-022, D-023) of the QR Code and Micro QR encoder, plus a new reader and
our own PNG and JPEG readers, in one version. Written from free public descriptions of the
formats; other libraries are used only as test-only black boxes.

### Added
- **Encoders:** `QrEncoder` (QR Code Model 2, versions 1–40, levels L/M/Q/H, numeric,
  alphanumeric, byte and Kanji modes with optimal segmentation, ECI, GS1 and AIM FNC1,
  structured append, error-correction boost, automatic mask) and `MicroQrEncoder` (M1–M4).
  Character sets Auto (ISO-8859-1 without ECI when every character fits, else UTF-8 with ECI
  26), Latin1, Utf8 and ShiftJis.
- **Reader:** `BarcodeReader` for QR Code and Micro QR in clean images, scans and camera photos
  (rotation, perspective, blur, noise, uneven light, curl, creased paper, light-on-dark and
  mirrored codes), with `ReadOptions` (`Formats`, `Limits`, `Effort` `Fast`/`Normal`/`Thorough`,
  `TryInverted`, `TryMirrored`, `DefaultTextEncoding`) and `QrStructuredAppendAssembler`.
- **Results (Rule 5 A-208 (b′), D-026):** `BarcodeResult` holds format-neutral facts — `Format`,
  `Bytes`, `Text`/`TextError`/`TextSource`, `SymbologyIdentifier` (`]Q1`, `]Q3` GS1, `]Q5` AIM;
  D-027), `IsGs1`, `Eci`, `StructuredAppend`, `Corners`, `Mirrored`, `Inverted` — and `Qr`
  (`QrDetails`: version, mask, level, segments, FNC1, AIM indicator, padding, corrected and
  erased codewords).
- **Core:** `BarcodeFormats.Default` (QR and Micro QR in 0.1.0; may grow in minor versions;
  the `ReadOptions.Formats` default), `SymbologyIdentifier`, `LuminanceImage`, `PixelBuffer`,
  `ReadLimits` with safe defaults and `ForTrustedInput()`, `BarcodeLimitExceededException`.
  `MaxWorkingBytes` bounds every buffer and structure a read builds, finder detection and
  grouping included, even with `MaxFinderCandidates` and `MaxGroupingEvaluations` lifted (D-038).
- **Imaging:** `ImageReader`, `PngReader` and `JpegReader` (`Read`, `ReadLuminance`, `ReadInfo`):
  every PNG colour type and bit depth with Adam7 and CRC checks; baseline and progressive JPEG,
  greyscale, YCbCr subsampling, restart markers, CMYK/YCCK; EXIF orientation reported.
- **Image decode warnings (T5-16, D-030, API approved D-962):** `ImageDecodeWarning` (`Kind`,
  `Offset`, `Length`, `Trailer`, `Message`), `ImageDecodeWarningKind.TrailingDataIgnored`,
  `[Flags] ImageTrailerContent` (`Unknown`, `EmbeddedJpeg`, `VendorTrailer`), and `Warnings`
  on `LuminanceImage` and `PixelBuffer` (`LuminanceImage.FromPixels` carries them over).
- **Rendering:** `SvgRenderer`, `PngRenderer` (exact integer module size, 1-bit indexed PNG) and
  `RasterRenderer`, with `RenderLimits`.
- **CLI example:** `encode`, `read` and `read-tsv`.

### Behaviour worth knowing
- A JPEG with data after its end-of-image marker (phone cameras append a preview JPEG and vendor
  blocks) is decoded, with one `TrailingDataIgnored` warning; PNG data after IEND is rejected.
- Text without ECI is read as UTF-8 when it is valid UTF-8, else as ISO-8859-1 (D-023).
- `ReadEffort.Normal` looks again with finer threshold blocks only when the first pass found
  nothing (T5-18, D-031); `Thorough` always does, and adds full-resolution tiles.

### Accuracy (conditions and per-level tables: `docs/design/06-0.1.0-benchmark.md`)
- Synthetic camera corpus (5,760 images, 8 conditions × 8 levels): QR 81.1 % (ZXing.Net 38.3 %,
  zxing-cpp 73.4 %), Micro QR 76.6 % (zxing-cpp 60.5 %); 0 wrong reads.
- Real phone photos, 104 held out from tuning (273 codes): 57.1 % (ZXing.Net 15.0 % of QR codes,
  zxing-cpp 65.9 %); ahead of ZXing.Net in every condition, behind zxing-cpp by about 9 points,
  most at 45° tilt and on dense pages; 0 wrong reads (D-033). The known causes are planned for
  0.2.0.

### Packaging and CI
- Package `Authors` "Arun", `Copyright` "Copyright © 2026 Arun" (D-034). `Chuvadi.Barcodes.Payloads`
  is empty and not packed.
- CI: the package check after pack (pure BCL, no third-party dependencies), a NativeAOT smoke job
  (linux-x64, win-x64; any trim or AOT warning fails it), the WebAssembly build, and fuzzing
  (about 4,000 encoder and reader cases, and 3,600 mutated image files each read three ways, per run;
  `CHUVADI_FUZZ_SCALE` for long runs). `release.yml` attaches the packages and `SHA256SUMS` to a
  GitHub release on a `v*` tag.
- The API reference in `docs/api` lists every public member: methods whose body starts after a
  trailing `=>`, indexers, and the parameters of positional record structs were missing (D-040).

### Removed
- The pre-rewrite encoder, tests and API pages (replaced unread, D-022), and QR Code Model 1
  from the roadmap (D-026).

## Before the rewrite (history; superseded by 0.1.0)

### Added — M2a
- Core: `BarcodeFormat` (all 42 planned formats), `BitMatrix`, `LuminanceImage`,
  `QrErrorCorrectionLevel`; internal `BitBuffer`, `GaloisField`, `ReedSolomonEncoder`.
- Encoders: `QrEncoder` (QR Code Model 2, versions 1–40, optimal mode segmentation,
  Latin-1 / UTF-8 + ECI 26 / Shift JIS Kanji, GS1 FNC1, structured append, error-correction
  boost, automatic mask selection matching Zint) and `MicroQrEncoder` (M1–M4).
- Rendering: `SvgRenderer`, `RasterRenderer`, `PngRenderer`; Imaging: `PngWriter`.
- CLI: `encode` command for QR and Micro QR to SVG or PNG.
- Tests: 131 Zint golden fixtures (module-for-module), ZXing.Net round trips for every
  QR version × level; `tools/gen_zint_fixtures.py`. Zint and ZXing.Net are test-only.
- Docs: M2a design note, decisions D-013 to D-021.

### Added — M1
- M1 scaffold: solution `Chuvadi.Barcodes.slnx`, six library projects
  (`Chuvadi.Barcodes`, `.Encoders`, `.Decoders`, `.Imaging`, `.Rendering`, `.Payloads`),
  one test project each plus `Chuvadi.Barcodes.Conformance.Tests`, the
  `chuvadi-barcodes` CLI example, and a WebAssembly smoke project.
- Build settings mirroring Chuvadi PDF (`Directory.Build.props`, `.editorconfig`,
  central package management); XML docs mandatory in `src/` from day one.
- CI workflows `ci.yml` and `build.yml` with the same check names as Chuvadi PDF.
- Tools: `tools/check_style.py` (with a new rule against namespace segments that
  shadow System types) and `tools/gen_api_docs.py`; `build/pack.ps1`.
- Documentation: M0 idea and design proposal, decision log, repository setup guide,
  M1 scaffold note.
