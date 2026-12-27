# Changelog

All notable changes to Chuvadi.Barcodes are recorded here. Versions follow SemVer; all
packages share one version (mono-versioning).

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
