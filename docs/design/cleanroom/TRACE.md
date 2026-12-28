# Clean-room trace log — Chuvadi.Barcodes 0.1.0

For every table, constant, rule and algorithm: source, date read, the file/member that uses
it, and anything derived (and how). Source IDs refer to [`../SOURCES.md`](../SOURCES.md).

Status: T5 checkpoint 4 (30 Nov 2026). T1: core types, Reed–Solomon encoding, QR and Micro QR
encoders, rendering, fixture generator (sections 4–6). T2: PNG and JPEG readers, EXIF,
pixel inputs and read limits (sections 7–9). T3: the QR reader on clean images and scans
(sections 10–12). T4: the Micro QR reader, structured-append assembly and the owner's
Part A fixes (section 13). T4 fix: the rewrites after similarity check 3 (M-1, R-1, R-8) and
the owner's T3 review (section 14). T5: camera robustness, the camera benchmark, the photo
sheets and the misdecode fix on the erasure path (section 15).

## 1. Set-up log

| Date | Event |
|---|---|
| 2026-11-27 | Cloned `arunshivab/chuvadi-barcodes` at `0325bccc` (main) with a sparse checkout that never placed any file under `src/` except the six `.csproj` files, no `tests/**/*.cs`, no `examples/**/*.cs` (after the first listing), no `docs/design/03-m2a-core-qr.md`, no `docs/api/`. |
| 2026-11-27 | Branch `feat/barcodes-0.1.0`. Removed from the index, unread, via `git ls-files` lists that were never printed: 29 tracked non-csproj files under `src/`, 17 old test `.cs` files, `examples/Chuvadi.Barcodes.Cli/Program.cs` (this one had been checked out by the first sparse pattern; deleted without being opened). |
| 2026-11-27 | Read (allowed by brief §1.3): `README.md`, `CLAUDE.md`, `CONTRIBUTING.md`, `CHANGELOG.md`, `corpus/README.md`, `docs/design/00`, `01`, `02`, `DECISIONS.md`, build files (`Directory.*.props`, `global.json`, `.slnx`, `.editorconfig`, `.gitattributes`, `build/pack.ps1`, workflows, PR template), all `.csproj` files, `tools/*.py` (that is three files: `gen_zint_fixtures.py`, `check_style.py` and `gen_api_docs.py`; checker note P-2), the Zint fixture README and one fixture file. Not read: `docs/README.md`, `docs/setup/` (not on the allowed list; asked). |
| 2026-11-27 | While cleaning the index I printed `git status` once without filtering, which showed the **names** (paths only, no content) of 4 removed old files. From then on `git status` output is always filtered with `grep -v '^D '`. No old file content was seen. |
| 2026-11-27 | Note on `tools/gen_zint_fixtures.py`: it contains EC tables and a raw-module-count formula. Read because the brief allows `tools/`; **nothing from it is used in `src/`**. Rule 5 list B-73 proposes rewriting the generator so capacities come from Zint itself. |

Checker reports: similarity checks 1 and 2 (T1, T2) — **clean**, seven review items with no
code change (report `barcodes-0.1.0-similarity-t1-t2.md`, SHA-256 2ac726e2…5c0dc4e6). R-1 is
answered in §4 (zigzag placement row); P-2 in the read-list row above.

Similarity check of T5 checkpoint 1 (report `barcodes-0.1.0-similarity-t5a.md`, SHA-256
5eebfae0…d769161f6): **clean**; one review item, R-11 (a source for the mid-range threshold),
answered in §15 and SOURCES S-RD-7.

Similarity re-check of the T4 fix (report `barcodes-0.1.0-similarity-t4-fix.md`, SHA-256
252fb0d3…34568901): **clean**; M-1 resolved, R-1 and R-8 closed, T4 code clean.

Similarity check 3 (T3, cumulative; report `barcodes-0.1.0-similarity-t3.md`, SHA-256
10a8032b…7751bcf): **not clean**, one must-fix item M-1 (finder and alignment drawing, present
since T1), with R-1 and R-8 recommended for action. All three are rewritten or re-tuned in the
T4 fix; §14 records each one as P-3 asks.

## 2. Exposure log (search snippets that showed code)

| Date | URL | What happened | Action |
|---|---|---|---|
| 2026-11-27 | https://cdn.jsdelivr.net/npm/@zxing/library@0.23.0/cjs/core/microqr/decoder/MicroQRFormatInformation.d.ts | WebSearch result snippet (not opened) showed a doc comment from a ZXing-family type file: Micro QR format-info layout, a BCH generator value, an XOR mask value and a version-indicator mapping. | Closed unread (never fetched). None of the snippet's values are used. Micro QR format information is derived only from Zint output (oracle) and logged as such. |
| 2026-11-27 | https://docs.rs/crate/tuv/0.1.5/source/src/micro/format_info.rs and .../0.1.6/... | WebSearch result snippets (not opened) showed tuv source: a masked format-codeword table and coordinate list. tuv is on the brief's banned list. | Closed unread (never fetched). Nothing from the snippets is used; same oracle-only rule as above. |
| 2026-11-27 | https://dev.to/maxart2501/let-s-develop-a-qr-code-generator-part-vi-mask-optimization-20gj (and /comments) | Snippet mixed prose with JavaScript fragments of a penalty function. | Closed unread. Penalty rules are taken only from prose sources and fixed by oracle comparison. |
| 2026-11-27 | https://git.stuve.uni-ulm.de/.../goqr/qr_code.go, https://hexdocs.pm/qr_code/..., https://php-qrcode.readthedocs.io/..., https://tug.ctan.org/.../qrbill-qrencode.lua | Snippets from library source or library API docs. | Closed unread. Not used. |
| 2026-11-27 | https://www.nayuki.io/page/creating-a-qr-code-step-by-step | Appeared as a search result. | Not opened (D-427/D-429). |
| 2026-11-27 | https://digitalproc.github.io/2021/11/11/qrCode/qr_standard.pdf; https://law.resource.org/pub/us/cfr/ibr/inc/iec/iec.18004.2006.pdf; https://www.arscreatio.com/repositorio/images/n_23/SC031-N-1915-18004Text.pdf | Search snippets (not opened) showed ISO/IEC 18004 text (2000, 2006, 2004 draft), including misdecode-protection values. | Not opened. Nothing used. Source permission asked (Rule 5 rev 2, Q-22). `github.io` added to blocked hosts. |

| 2026-11-27 | http://www.schaik.com/pngsuite/pngsuite_xxx_png.html (PngSuite's page describing its corrupt files) | WebFetch refused (robots.txt unreachable). Not code in any case. | The expected failure reason for each corrupt PngSuite file was set from the bytes of the files themselves (signature, CRC, IHDR fields), not from any description. |

From here on every WebSearch call blocks code hosts (github.com, gitlab.com, docs.rs, jsdelivr, npmjs, unpkg, googlesource, sourcegraph, stackoverflow, dev.to, hexdocs, readthedocs, nayuki.io, ctan, pypi, nuget, crates.io).

## 3. Oracle observations (black-box runs, 2026-11-27)

| ID | Observation | Command / method |
|---|---|---|
| O-1 | ZXing.Net 0.16.11 has no Micro QR format (its `BarcodeFormat` names list none) and returns no result on a Zint Micro QR image; it reads the matching QR image. | scratch console app, `BarcodeReaderGeneric` on Gray8 pixels |
| O-2 | zxing-cpp reads the same Micro QR image (`MicroQRCode`). Its Python result exposes `bytes`, `ec_level`, `symbology_identifier`, `extra` (DataMask, Version) but no structured-append fields. | `zxingcpp.read_barcodes` |
| O-3 | zbarimg (Ubuntu 24.04) reads the QR image, not the Micro QR image. | `zbarimg -q` |
| O-4 | Zint rejects ECI and GS1 for Micro QR (errors 217, 220) and silently ignores `--structapp` for Micro QR (output identical with and without it). | `zint -b MICROQR ...` |
| O-5 | Zint without `--eci` picks its own character set (ECI 17 for "Ä€"; Shift JIS without ECI for kana/kanji, with warning 760). | `zint -b QRCODE -d ...` |
| O-6 | Zint with L (`--secure=1`) chooses M1 for "12345"; with M it chooses M2. | `zint -b MICROQR --secure=n --dump` |
| O-7 | Zint QR default level without `--secure` gives version 1 for "HELLO" (level not yet identified). | `zint --dump` |
| O-8 | .NET 10.0.203 with `CodePagesEncodingProvider`: CP437, 28591–28599, 28603, 28605, 874, 932, 936, 949, 950, 1250–1252, 1256, 20127, 20936, 51949, 54936, UTF-16/32 both orders are available; 28600, 28604, 28606 (ISO-8859-10/-14/-16) are not. | scratch app |
| O-10 | `djpeg -dct float -nosmooth` and `-grayscale` (libjpeg-turbo 2.1.5) give **bit-identical** Y planes to our exact separable IDCT on all 26 generated files (baseline, progressive, restart, non-interleaved, 4:2:0/4:2:2/4:1:1/4:4:0/4:4:4, grey, q5 to q100); RGB within ±1. `-dct int` differs by ±1 on 1.2–1.8 % of Y samples and up to ±3 in RGB; `-dct fast` up to ±24. | `tools/gen_jpeg_fixtures.py`, scratch comparison |
| O-11 | ImageMagick 6.9.12 writes CMYK JPEGs as **YCCK** (APP14 transform 2); Pillow 12.3.0 writes CMYK with APP14 transform 0. Both store the Adobe-inverted convention (U-17, see §8). | marker dump of the generated files |
| O-12 | cjpeg at quality 5 writes 16-bit quantisation tables (DQT Pq = 1) in an 8-bit SOF1 file, which T.81 B.2.4.1 does not allow; djpeg and Pillow read it. | marker dump; Rule 5 line T2-2 |
| O-13 | pypng 0.20220715.0 reads all 162 valid PngSuite files and rejects the 14 `x*` files. Our expected pixels are pypng's raw samples put through only our documented conversions (B-61, B-63, the luma formula). | `tools/gen_png_expectations.py` |
| O-14 | .NET 10 code pages 28597 (ISO-8859-7) and 28598 (ISO-8859-8) differ from the Unicode mapping files at 8 bytes: 28597 0xA1 → U+02BD (file U+2018), 0xA2 → U+02BC (U+2019), 0xA4/0xA5/0xAA → U+F7C2/F7C3/F7C4 (U+20AC/U+20AF/U+037A); 28598 0xAF → U+203E (U+00AF), 0xFD/0xFE → U+F7BF/F7C0 (U+200E/U+200F). All other single-byte pages used for ECIs match their files exactly. | `CharacterSetTests` (byte-by-byte against the files) |
| O-15 | Our reader decodes all 1,592 committed Zint QR fixture matrices (all modes, ECI, GS1, structured append, every version and level) to Zint's input bytes, with 0 corrected codewords. | `ZintFixtureReadTests` |
| O-9 | With `DecoderFallback.ExceptionFallback`, single-byte code pages don't throw on undefined bytes: 28593 0xA5 → U+F7F5, 28596 0xA1 → U+F7C8, 28597 0xAE → U+F7C5, 28598 0xA1 → U+F79C, 1252/874 0x81 → U+0081. US-ASCII throws on all 128 high bytes; UTF-8 and 932 throw on invalid sequences. | scratch app |

## 4. QR Code Model 2 items (T1)

| Item | Source | Read | Used by | Derived / how |
|---|---|---|---|---|
| Symbol size 4V+17 | S-QR-1 | 2026-11-27 | `QrLayout.SizeOf` | — |
| Finder, separator, timing, dark module (row 4V+9, col 8), format and version areas | S-QR-1; Thonky "Module Placement in Matrix", "Format and Version Information" | 2026-11-27 | `QrLayout.CreateGrid` | **Replaced in the T4 fix (M-1):** the finder and alignment patterns are now painted as the nested squares the sources describe (`QrLayout.PaintFinder`, `PaintAlignment`); the old members were deleted. See §14. |
| Alignment centres, versions 2–40 | Thonky "Alignment Pattern Locations" table | 2026-11-27 (page fetched as HTML; only the `<table>` cells parsed by a sandbox script) | `QrVersionFacts.AlignmentText` | Skips the three combinations that overlap finders (rule from the same page) |
| Block structure per version/level (check codewords per block, groups) | Thonky "Error Correction Code Words and Block Information" table | 2026-11-27 (same method) | `QrVersionFacts.BlockText` | Stored as compact text parsed at start-up; checked in `QrStructureTests` against free-module counts |
| Total codewords and remainder bits | — | — | test only | **Derived:** free modules of the drawn grid / 8, remainder = free mod 8; matched Thonky's remainder table for all 40 versions |
| GF(256), field polynomial 285, generator α^0…α^(n−1) | Thonky "Error Correction Coding" | 2026-11-27 | `GaloisField256`, `ReedSolomonEncoder` | Tables generated; generator expanded one factor at a time; remainder by long division. Checked against Thonky's 5-Q worked block |
| Mode indicators, ECI designator 1/2/3-byte forms, FNC1 indicators, structured-append header | S-QR-1 (encoding table) | 2026-11-27 | `QrBitStream`, `HeaderPlan` | — |
| Character-count widths per band | S-QR-1, Thonky "Data Encoding" | 2026-11-27 | `Segmenter.CountBits` | — |
| Numeric 10/7/4 bits; alphanumeric 11/6 bits and value table | Thonky "Numeric Mode Encoding", "Alphanumeric Mode Encoding" | 2026-11-27 | `QrBitStream`, `QrCharacters` | — |
| Kanji ranges and 13-bit compaction | S-QR-3 | 2026-11-27 | `ShiftJisText` | — |
| Terminator, bit padding, pad codewords 0xEC/0x11, interleaving | Thonky "Data Encoding", "Structure Final Message" | 2026-11-27 | `QrAssembler` | — |
| Zigzag placement | Thonky "Module Placement in Matrix" | 2026-11-27 | `QrLayout.PlaceBits`; since the T4 fix `QrLayout.PlacementOrder` (R-1, §14; `DataModuleOrder` deleted) | T1–T3 text, kept for the record: written as column pairs with a skipped column parameter (6 for QR). How the loop follows from the prose (checker review R-1): the prose places bits in two-module-wide columns starting at the right edge, alternating upwards and downwards, right module before left, skipping function modules and the vertical timing column; each clause is one loop element (pair index from the right, direction flip per pair, row step, the two columns of the pair, skip test). Bits are taken most significant first because codewords are written MSB first. |
| Eight mask conditions | S-QR-2 | 2026-11-27 | `QrMasks.Flips` | — |
| Penalty rules 1–4 | S-QR-2; D-018 reading of rule 3 | 2026-11-27 | `QrPenalty` | Rule 4 computed exactly in integers (|20·dark − 10·n| / n); boundary behaviour (exactly 45 %) fixed by tests and confirmed by 240 + 640 automatic-mask fixtures matching Zint |
| Format BCH(15,5) generator 10100110111, mask 101010000010010; version BCH(18,6) generator 1111100100101 | S-QR-4 | 2026-11-27 | `QrFormatInfo` | Remainders by GF(2) division; all 32 format and 34 version codewords match Thonky's tables (`QrStructureTests`) |
| Format and version bit placement | S-QR-4 (prose) | 2026-11-27 | `QrFormatInfo.WriteFormat`, `WriteVersion` | Confirmed by every Zint fixture |
| ECI 26 for UTF-8, ECI 20 for Shift JIS | S-ECI-1 | 2026-11-27 | `QrEncoder.TextUnits` | Shift JIS ECI rule per D-431 Q-16 (b) |
| GS1: '%' for GS in alphanumeric, "%%" for a literal '%', GS byte in byte mode | S-GS1-1, S-GS1-3 | 2026-11-27 | `DataUnits.Add` | Confirmed by 12 Zint GS1 fixtures (U-16 closed) |
| AIM application indicator: digits as value, letter as ASCII + 100 | — | — | `HeaderPlan.IndicatorValue` | **Inferred from oracle output (U-18):** Zint's CLI has no AIM FNC1 option, so checked by decoding our symbols with zxing-cpp: "00", "37", "99", "a", "Z" all decode with symbology ]Q5 and the right indicator |
| Structured-append parity = XOR of message bytes | S-QR-1 (field); value rule | 2026-11-27 | `QrStructuredAppendWriter` | Matches the committed fixtures; ZXing.Net reports the same parity. Bytes = the message in its encoded character set (U-9: no oracle can test other readings) |
| ECI header repeated in every structured-append part | — | — | `QrStructuredAppendWriter` | Confirmed by Zint fixtures `qr-sa/utf8-*` (U-10 closed) |
| Header order: structured append, FNC1, then ECI | — | — | `HeaderPlan.Write` | **Inferred from oracle output (U-8 closed):** Zint accepts GS1 with ECI 26 (with a warning); fixtures `qr-gs1/gs1-eci26-*` match only with FNC1 before ECI |
| Shortest segmentation | — | — | `Segmenter.Plan` | **Derived:** exact dynamic programme over (mode, packing phase); see the class remarks. Tie-break (walk back from the end, numeric < alphanumeric < byte < Kanji, stay in mode) **inferred from oracle output**: matches every Micro QR tie seen and 1,487 of 1,500 random QR inputs; Zint is not always shortest (U-1, `known-differences.txt`) |

## 5. Micro QR items (T1) — free descriptions are thin; most inferred from Zint 2.13.0 output

| Item | Source | Used by | How |
|---|---|---|---|
| Size 2V+9, one finder, 2-module quiet zone | S-QR-5, S-QR-6 | `MicroQrFacts.SizeOf`, `MicroQrSymbol` | — |
| Data bits per version/level (20, 40, 32, 84, 68, 128, 112, 80) | S-QR-9 | `MicroQrFacts.DataBits` | Confirmed: data + 8 × check = free modules for every version |
| Modes per version | S-QR-8 | `MicroQrFacts.CountBits` | — |
| Function patterns (separator right/below only, timing on row 0 and column 0 from index 8, format area) | **Inferred:** modules constant across 40 random symbols per version | `MicroQrAssembler.CreateGrid` | sandbox script (`/home/claude/scratch/mq`), Zint `--dump` only |
| Format information: symbol numbers 0–7, BCH(15,5) as QR, XOR 100010001000101, bit order | **Inferred:** solved from 32 symbols (8 version/levels × 4 masks); consistent 32/32 | `MicroQrAssembler.Masked`, `MicroQrFacts.SymbolNumber` | linear fit; the earlier exposure (TRACE §2) was not used |
| Masks 0–3 = QR conditions 1, 4, 6, 7 | **Inferred:** the only permutation of the 8 QR conditions that unmasks four symbols of the same data to one grid, for every version/level | `MicroQrAssembler.MaskConditions` | exhaustive search over 1,680 assignments |
| Placement: QR zigzag with no skipped column | **Inferred:** RS-consistent placed codewords in every version/level | `QrLayout.PlacementOrder(grid, -1)` | Since the T4 fix the same §14 construction; with no skipped column the last single column (column 0, timing) holds no data |
| Check codewords 2, 5, 6, 6, 8, 8, 10, 14 | **Inferred:** RS consistency | `MicroQrFacts.CheckCodewords` | — |
| 4-bit final data codeword (M1, M3) in the high nibble for RS | **Inferred:** RS consistency with full-capacity data, all 4 masks | `MicroQrAssembler.Build` | — |
| Mode-indicator widths 0–3, count widths, terminator 2V+1 | **Inferred:** decoded Zint bit streams; then 50 capacity fixtures | `MicroQrFacts` | — |
| Automatic mask: 16·min(S1,S2) + max(S1,S2), highest wins, lower mask on ties | **Hypothesis tested against Zint**: 300/300 random symbols, then 37 + 60 fixtures | `MicroQrAssembler.EdgeScore` | The formula is my hypothesis for an edge-darkness score; accepted only because it reproduced every Zint choice (U-13) |

## 6. Imaging and rendering items (T1)

| Item | Source | Used by | How |
|---|---|---|---|
| PNG signature, IHDR, PLTE, tRNS, pHYs, IDAT, IEND layout | S-PNG-1 | `PngWriter` | — |
| CRC-32 | S-PNG-1 "CRC algorithm" | `Crc32` | Table generated from 0xEDB88320; checked against IEND's CRC and the standard check value 0xCBF43926 |
| zlib compression | BCL `ZLibStream` (D-431 Q-20) | `PngWriter` | — |
| SVG structure, merged runs, escaping | own design (Rule 5 B-30) | `SvgRenderer` | — |

## 7. PNG reader items (T2)

| Item | Source | Used by | How |
|---|---|---|---|
| Chunk layout (length, type, data, CRC), type letters, critical vs ancillary (bit 5 of the first letter), ordering of IHDR/PLTE/tRNS/IDAT/IEND, consecutive IDAT | S-PNG-1 §5.3–5.6 | `Png/PngDecoder.Parse` | Every rule in Rule 5 B-59a is a check; see `PngStructureTests` (43 single-rule files) |
| IHDR colour type / bit depth combinations, compression 0, filter 0, interlace 0/1 | S-PNG-1 §11.2.1 | `PngDecoder.ReadHeader` | — |
| PLTE length and entry limits, tRNS forms per colour type | S-PNG-1 §11.2.2, §11.3.1.1 | `PngDecoder.Parse`, `ReadTransparency` | — |
| zlib header: method 8, window ≤ 32 K, FCHECK, FDICT not allowed | S-PNG-1 §10.1 (zlib stream inside PNG) | `PngDecoder.CheckZlibHeader` | Bit layout of CMF/FLG as described there |
| Inflate | BCL `ZLibStream` | `PngDecoder.Decode` | Exact expected size from IHDR (L-7): one byte more is `TrailingData`, fewer is `Truncated` |
| Filters 0–4, Paeth predictor (nearest of a, b, c to a + b − c; ties a, b, c) | S-PNG-1 §9.2–9.4 | `PngDecoder.Unfilter`, `Paeth` | — |
| Adam7 pass origins and steps | S-PNG-1 §8.2 | `PngDecoder` pass tables | — |
| Sample unpacking (high bits first), low depths scaled ×255/(2^d − 1), 16-bit round(v × 255 / 65535) | S-PNG-1 §7.2, §13.12; Rule 5 B-61 | `PngDecoder.Sample`, `To8` | — |
| tRNS on 16-bit values before reduction | S-PNG-1 §11.3.1.1; B-61 | `PngDecoder.WritePixel` | — |
| eXIf chunk = a TIFF block | S-PNG-1 §11.3.3.6 | `PngDecoder.Parse` → `ExifReader` | — |
| Test images | PngSuite 2017jul19 (S-PNG-2 licence) | `tests/…/Fixtures/PngSuite` | All 176 files committed with the licence file |

## 8. JPEG reader items (T2)

| Item | Source | Used by | How |
|---|---|---|---|
| Marker codes, fill bytes, segment lengths, SOF/SOS/DQT/DHT/DRI/DNL/APPn/COM syntax | S-JPG-1 Annex B (B.1.1, B.2.2–B.2.5) | `Jpeg/JpegDecoder` | — |
| Process ↔ SOF marker mapping (SOF0/1/2 in; 3, 5–7, 9–11, 13–15 and DAC out) | S-JPG-1 Table B.1 | `JpegDecoder.Decode` | Confirmed against T.81 as promised in B-65/B-66 |
| Sampling factors 1–4, MCU ≤ 10 blocks for interleaved scans | S-JPG-1 B.2.2, B.2.3 | `ReadFrame`, `ValidateScanParameters` | Confirmed against T.81 as promised in B-70a |
| Huffman code generation and decoding (MINCODE / MAXCODE / VALPTR) | S-JPG-1 Annex C, F.2.2.3 | `Jpeg/HuffmanTable` | 9-bit look-up table derived from the same canonical codes |
| Byte stuffing, RECEIVE, EXTEND, DC prediction, AC run/size, ZRL, EOB | S-JPG-1 F.1.2, F.2.2.1–F.2.2.5 | `Jpeg/BitReader`, `ScanDecoder.DecodeSequential` | — |
| Restart intervals and RSTm sequence | S-JPG-1 B.2.4.4, F.2.1.3.1 | `ScanDecoder.HandleRestart` | — |
| Progressive decoding (DC first/refine, AC first with EOB runs, AC refine with correction bits) | S-JPG-1 G.1.2.1–G.1.2.3 (encoder), G.2 ("decoder reverses") | `ScanDecoder.AcFirst`, `AcRefine` | **Derived** by reversing the encoder text; checked against djpeg on 5 progressive files, including a hand-written scan script with successive approximation |
| MCU / block order, non-interleaved block grid | S-JPG-1 A.2.2, A.2.3 | `ScanDecoder.Run` | — |
| Zig-zag order | S-JPG-1 Figure A.6 | `Idct.ZigZag` | Generated by walking anti-diagonals |
| IDCT, level shift | S-JPG-1 A.3.1, A.3.3 | `Idct.Transform` | Exact formula in double precision; the even/odd split is derived from cos((2(7−x)+1)uπ/16) = (−1)^u cos((2x+1)uπ/16) |
| YCbCr → RGB | S-JPG-2 (T.871) clause 7 | `JpegColour.YccToRgb` | — |
| EXIF orientation (APP1 "Exif\0\0" + TIFF IFD0 tag 274) | S-EXIF-1 §4.6.2 (IFD structure), §4.6.4 (Orientation tag 274) | `ExifReader` | All B-64a checks |
| APP14 layout ("Adobe", version, flags0, flags1, transform) and meaning of transform 0/1/2 | **U-17, inferred**: S-JPG-3 could not be fetched; layout read from marker dumps of ImageMagick and Pillow output (O-11) | `JpegDecoder.ReadAdobe` | Byte 11 = transform, matched to what each tool says it wrote |
| CMYK stored inverted; YCCK's YCC converts to the complement of stored CMY | **U-17, inferred** from Pillow's CMYK and djpeg's RGB for the same files | `JpegColour.ConvertRows` | RGB identical to djpeg on 3 files; within ±2 of Pillow-based formula |
| 'R','G','B' component ids without APP14 mean RGB | **Inferred** from cjpeg `-rgb` output (ids 82, 71, 66) and djpeg's result | `JpegColour.IsRgb` | Rule 5 line T2-8 |

## 9. Core pixel inputs and limits (T2)

| Item | Source | Used by | How |
|---|---|---|---|
| BT.601 luma (299 R + 587 G + 114 B) / 1000, rounded | S-JPG-2 (T.871 clause 7, forward Y) | `LuminanceImage.Luma` | Integer form, + 500 for rounding |
| Alpha over white | Rule 5 B-63 | `LuminanceImage.OverWhite` | round((v·a + 255·(255 − a)) / 255) |
| Size validation with checked 64-bit arithmetic | Rule 5 B-81 | `PixelBuffer.Create`, `LuminanceImage.FromGray8` | — |
| Working-memory plan per decode path | Rule 5 §4b, L-11 | `PngDecoder.Decode`, `JpegDecoder.AllocateOnce` | Measured by `WorkingMemoryTests` within ±10 % |

## 10. Reader items (T3)

Written from the mathematics and the cited descriptions. Where an algorithm is a textbook
one (Q-1 (a)), the paper is named and the code was written from its equations as I know
them, not from any implementation; similarity checks should treat these as the places most
likely to resemble other code.

| Item | Source | Used by | How |
|---|---|---|---|
| Reed–Solomon decoding: syndromes, errors-and-erasures locator by shift-register synthesis started from the erasure locator, Chien-style root search by evaluation, Forney values | J. L. Massey, "Shift-register synthesis and BCH decoding", IEEE Trans. IT-15(1), 1969; G. D. Forney, "On decoding BCH codes", IEEE Trans. IT-11(4), 1965 (equations, recalled; no code) | `Core/ErrorCorrection/ReedSolomonDecoder` | Code roots α^0…α^(n−1) follow from our encoder (TRACE §4); position j has locator α^(N−1−j); value e = X·Ω(X⁻¹)/Λ′(X⁻¹) for first root α^0 (derived). Verified on 4,000 random blocks per test shape at and beyond capacity |
| Misdecode protection p | Rule 5 B-47a (D-431 Q-23) | `QrSymbolDecoder.Reserved` | v1 L/M/Q/H 3/2/1/1, v2–v3 3, else 0; 240,000 noise symbols give 0 results (`MisdecodeTests`) |
| Format information: nearest of 32 codewords, both copies, ≤ 3 bits | S-QR-1, S-QR-4 (TRACE §4) | `QrSymbolDecoder.ReadFormat`, `QrFormatInfo.NearestFormat` | Positions shared with the encoder (`QrFormatInfo.FormatPositions`), so writer and reader can't drift |
| Version information: nearest of 34 codewords, ≤ 3 bits | S-QR-4 | `QrSymbolDecoder.ReadVersion` | Same sharing (`VersionPositions`) |
| Data-module order and de-interleaving | TRACE §4 (encoder) | `QrLayout.DataModuleOrder`, `QrSymbolDecoder.Correct` | The encoder now writes through the same order list; the reader inverts the column-by-column interleave |
| Bit-stream parse and plausibility | S-QR-1, S-QR-3 (TRACE §4), Rule 5 B-47b, B-55 | `QrStreamParser` | Inverse of the encoder's packing; every range check of B-47b |
| Block thresholds: 8 × 8 block sums, prefix sums over the block grid, neighbourhood mean; global Otsu where the 3 × 3-block contrast is under 24 | N. Otsu, "A threshold selection method from gray-level histograms", IEEE Trans. SMC-9(1), 1979 (criterion); local mean thresholding as a general technique (S-RD-1 survey) | `Detection/BlockThreshold` | Own design within B-41 (a); window radius = shorter side / 16, 16–96 px. Block size 8 and minimum contrast 8 chosen on the tuning corpus (§14, R-8; minimum contrast was 24 until the T4 fix) |
| Connected components from row runs, union–find with path halving | Disjoint-set forests (textbook; Tarjan 1975 analysis), recalled | `Detection/RunLabeller` | 8-connected: runs of adjacent rows touch when their x ranges overlap or meet diagonally |
| Finder test: concentric ring and core components with area ratio 9 : 24, confirmed by 1 : 1 : 3 : 1 : 1 runs along row and column | S-QR-1 (finder = 7 × 7 / 5 × 5 / 3 × 3 squares) | `Detection/FinderDetector` | **Derived**: ring = 49 − 25 = 24 modules, core = 9; area ratios are affine-invariant; centroids of ring and core coincide |
| Grouping: right isosceles triangle, legs 4V + 10 modules, six lookup points per pair, bounded by L-3 and L-10 | S-QR-1 (symbol size 4V + 17, finders in three corners) | `Detection/FinderGrouper` | Derived (B-43); score = 4·|cos| + 4·(leg ratio − 1) + 2·size spread + finder fit + a tiny compactness term |
| Homography from 4 points (8 × 8 system, partial pivoting) | Plane projective transform definition (any projective-geometry text) | `Geometry/Homography` | Derived; Gaussian elimination written from the method |
| Fourth corner from finder edge directions | Lines map to lines under a projective map | `QrFamily/FinderEdges` | **Derived**: the right edge column through the top-right finder and the bottom row through the bottom-left finder meet at the image of (n − 3.5, n − 3.5) |
| Alignment pattern search (5 × 5 template, ±4 modules) | S-QR-1 (alignment pattern 5 × 5, centre positions TRACE §4) | `QrSampler.FindAlignment` | Own design. T4 fix: template written as nested squares, and the centre taken as the mean of the best-scoring plateau (§14, owner T3 A1-1) |
| Lattice-corrected sampling for v ≥ 7 | Alignment positions (TRACE §4) | `Geometry/LatticeCorrectedMap` | Own design: displacement at each alignment centre, bilinear between lattice nodes |
| Timing-pattern check | S-QR-1 (timing patterns alternate on row and column 6) | `QrSampler.TimingMatch` | Own design: a module is dark when darker than the mean of its two neighbours |
| Neighbourhood sampling decision | — | `QrSampler.Sample` | Own design: threshold = mean of block threshold and the 8 neighbouring module samples |

## 11. Text decoding items (T3)

| Item | Source | Used by | How |
|---|---|---|---|
| ECI assignments | S-ECI-1 | `Text/CharacterSet.ForEci` | Table of Rule 5 B-56 |
| Single-byte character tables (CP437, CP874, Windows-1250/1251/1252/1256, ISO-8859-2…9, 13, 15) | S-UNI-1 mapping files | `Text/SingleByteTables` (generated by `tools/gen_charset_tables.py`) | Byte → character exactly as the files say; undefined bytes rejected (U-21; O-14 for why not the BCL) |
| ISO 646 invariant set (ECI 170) | S-ISO646-1 | `CharacterSet.Invariant` | ASCII minus 0x23, 0x24, 0x40, 0x5B–0x5E, 0x60, 0x7B–0x7E; **flag**: the 82-character count is from the source, the 12 positions as the source's IRV description gives them (Rule 5 line T3-7) |
| Kanji mode bytes | S-QR-3 (inverse of the compaction) | `QrStreamParser.ReadKanji` | Inverse derived from the encoder's formula |
| No-ECI policy | D-431 Q-6 | `Text/TextAssembler` | UTF-8 when all no-ECI byte data is valid UTF-8 with a byte ≥ 0x80 |

## 12. Test-only tools (T3)

| Tool | Purpose |
|---|---|
| `tests/…Decoders.Tests/Support/Scene` | Places renders through a projective map (4 × 4 supersampling), Gaussian blur, light gradients, noise, contrast. Test code only; written for the tests. |
| `tools/gen_charset_tables.py` | Generates `SingleByteTables.cs` from the Unicode files. |
| `tools/gen_zint_images.py` (T4) | Runs Zint (black box) to render 22 QR and Micro QR PNGs with their inputs, for `ZintImageReadTests`. |

## 13. Micro QR reader, structured append, owner fixes (T4)

No new outside source was read for T4. Micro QR structure comes from section 5 (T1, mostly
inferred from Zint output); the reader inverts it.

| Item | Source | Used by | How |
|---|---|---|---|
| Micro QR structure shared by writer and reader (size, mask conditions, data bits, check codewords, symbol numbers, format positions, grid) | Section 5 | `QrFamily/MicroQrStructure` | Moved out of the encoder so the reader uses the same tables; the encoder's 2,598 tests still pass unchanged |
| Format word: nearest of 32 codewords, ≤ 3 bits | Section 5 (format codewords as the encoder writes them) | `MicroQrStructure.NearestFormat` | Derived: exhaustive nearest-codeword search, as for QR |
| Stream parse (mode indicator width, count widths, M1/M3 half codewords, terminator lengths) | Section 5 | `QrStreamParser.ParseMicro`, `StreamLayout.ForMicro` | Inverse of the encoder's packing |
| Misdecode reserve p for Micro QR | Rule 5 B-47a, extended (line T4-3) | `MicroQrSymbolDecoder` | M1 accepts no errors (2 check codewords give no margin); M2–M4 p = 3. 60,000 Micro QR noise symbols give 0 results |
| Locating from one finder: rays to the timing patterns, axes from the finder edges, scale search per axis, timing score ≥ 0.85, top 4 placements | S-QR-1 (finder shape), section 5 (timing patterns on row and column 0) | `QrFamily/MicroQrLocator` | Own design (line T4-2) |
| Keystone variants: the far corner (n − 0.5, n − 0.5) moved ±1.5 modules along each axis in half-module steps (7 × 7 − 1 = 48), finder centre and timing ends fixed | Lines map to lines under a projective map | `BarcodeReader.Keystones` | Own design: a small search over the projective map instead of estimating it from one finder |
| Structured-append assembly: group by (Count, Parity), duplicates once, conflicts reported, XOR parity over all message bytes, text across parts as one stream | Section 4 (U-9 parity), Rule 5 B-53 | `QrStructuredAppendAssembler` | Own design (line T4-4) |
| Too-short input check before allocation (owner A1-1) | Deflate's maximum ratio 1032 : 1 (S-DEF-1, recalled: the best case is a 258-byte match coded in 2 bits, so 4 bytes of input give at most 4 × 258 bytes); JPEG: at least 2 bits per sequential block, 1 bit per progressive DC block (T.81 entropy coding, S-JPG-1) | `PngDecoder.RequirePlausibleLength`, `JpegDecoder.RequirePlausibleScan` | Derived bounds; tiny headers that declare huge images now fail as `Truncated` with < 1 MB allocated (`AmplificationTests`) |

## 14. Rewrites after similarity check 3, and the owner's T3 review (T4 fix)

P-3: each line names the item, the source text the new code follows, and what happened to the
old member. No outside source was read for these rewrites beyond the pages already listed
(S-QR-1; Thonky "Module Placement in Matrix"). No ISO text was read (Q-22 (a)); the
descriptions used are the free ones the brief allows.

| Item | Source text followed | New member | Old member | How |
|---|---|---|---|---|
| **M-1** finder pattern and separator | S-QR-1 and Thonky "Module Placement in Matrix": the finder is a dark 7 × 7 square containing a light 5 × 5 square containing a dark 3 × 3 square; a light separator one module wide surrounds it | `QrLayout.PaintFinder` (with `PaintSquare`) | `QrLayout.DrawFinder` and `DrawFinderAt` **deleted**, not edited | The description read literally: paint a light 9 × 9 square (finder plus separator), then the dark 7 × 7, the light 5 × 5 and the dark 3 × 3, each over the last, clipped to the symbol. No distance formula. Micro QR uses the same member (its separator falls inside the symbol on two sides) |
| **M-1** alignment pattern | Same sources: a dark 5 × 5 square containing a light 3 × 3 square with one dark centre module | `QrLayout.PaintAlignment` | `QrLayout.DrawAlignment` **deleted** | Painted as nested squares, outside in |
| M-1, same construction elsewhere | — | `QrSampler.TemplateScore` (the reader's alignment template); `ReaderLimitsTests.FinderFloodStaysBounded` (test pictures) | The ring-distance test inside `FindAlignment` and the test's ring formula **deleted** | Both now state the nested squares directly ("inside the light 3 × 3 square, except the centre"; three filled squares). Not named by the checker; changed so that no copy of the construction is left |
| **R-1** data-module order | Thonky "Module Placement in Matrix" placement prose: start at the bottom right; two-module-wide columns; right module before left; up the first column, down the next, alternating; the next two-wide column is the next two columns to the left; the vertical timing column is never part of one; function modules are passed over | `QrLayout.PlacementOrder` | `QrLayout.DataModuleOrder` **deleted** (callers renamed) | A new shape that follows the sentences in order: (1) list the columns right to left with the timing column dropped, (2) cut that list into consecutive pairs, (3) pair k runs upwards when k is even, (4) within each row visit the pair's columns in list order (right first), (5) pass over reserved modules. Dropping the column before pairing is what "the next column starts to the left of the timing pattern" means; it replaces the old in-loop column adjustment |
| Proof that M-1 and R-1 changed nothing | — | — | — | Before the rewrite, every grid (40 QR versions, M1–M4; dark, light and reserved per module) and every placement order was hashed; after it, all 44 grids and 44 orders hash identically. All 2,598 encoder tests (1,592 module-for-module Zint fixtures) and all reader tests pass unchanged |
| **R-8** block size and minimum contrast | Measured, not taken from any source | `BlockThreshold.BlockSize`, `MinContrast` | `MinContrast` changed 24 → 8; `BlockSize` kept at 8 after re-tuning | See the tuning record below |
| Owner T3 A1-1: clean v ≥ 7 renders needed error correction | Own diagnosis | `QrSampler.FindAlignment` | The single-best-offset choice **deleted** | Diagnosis: through a mathematically exact map every clean render samples with 0 errors, so the decisions were sound; the reader's bottom-right corner was 0.4–0.55 module off, the other three exact. The template search scores every offset within about half a module of the true centre as a full match, and the tie went to the offset nearest the prediction, i.e. to the plateau's edge. Now the centre is the mean of the best-scoring offsets within one module of the best one, which is the true centre on a clean image. Before: 65/69/61/2 of 159 renders at 2/3/4/6 px needed corrections (worst 60 codewords); after: 0 of 1,120 at 2–8 px (`CleanRendersNeedNoErrorCorrection`) |
| Owner T3 T3-10/T3-11: worst case per image | Own count | `BarcodeReader.Attempt` | Unbounded version additions **replaced** by at most one per attempt | See the 05 design note's worst-case table; measured false acceptance 0 of 8,000,000 noise grids (`MisdecodeRateTests` with `CHUVADI_LONG=1`) |

### Tuning record for R-8

- **Corpus:** `Tuning/ThresholdTuningCorpus` (test code), 8 conditions × 16 cases.
  - It is harder than the T3 bar on purpose: blur 0.45–0.75 module, contrast 10–25 %, light falling to 5–24 %, a hard shadow across the symbol (factor 0.25–0.55), noise σ 30–54, 1.25–2 px per module, a combined case, and 10–24 px modules at 20 % contrast under a light gradient.
  - It also has 24 images with no symbol.
  - Versions 2, 5, 7, 10, 15, 25, level M.
- **Tool:** `tools/tune_threshold.py` rebuilds with each pair on a copy of the tree and appends one line per pair.
- **Sweep:** block 4, 6, 8, 10, 12, 16 × minimum contrast 8, 16, 24, 32, 48, then block 6, 8, 12 × 0, 4, 12. All 39 pairs gave 0 results on the 24 images with no symbol.

| Block \ min. contrast | 0 | 4 | 8 | 12 | 16 | 24 | 32 | 48 |
|---|---|---|---|---|---|---|---|---|
| 4 | | | 62 | | 56 | 56 | 56 | 50 |
| 6 | 70 | 70 | 70 | 64 | 60 | 56 | 56 | 51 |
| 8 | 68 | 68 | **68** | 67 | 63 | 54 | 54 | 51 |
| 10 | | | 66 | | 65 | 52 | 52 | 51 |
| 12 | 69 | 69 | 69 | 69 | 69 | 55 | 55 | 54 |
| 16 | | | 65 | | 65 | 51 | 51 | 50 |

Reads out of 128.

**What the numbers say:**
- **Minimum contrast** is the setting that matters. Values from 24 up switch local thresholding off on the low-contrast, large-module case: there the symbol's own dark–light difference is about 24–46 grey levels, so block 8 reads 0 of 16 there, against 13–14 of 16 at 0–12. The other conditions barely move.
- **Block size** matters little: 62–70 of 128 at the best contrast for each size.

**Speed** (12 MP photo-like JPEG, CLI `bench`, `Read` median, Release; this machine varies ±15 % between rounds):
- block 6 is about 186 ms against 131–151 ms for block 8;
- with no contrast gate at all, block 8 is about 5–15 % slower than with one, because flat areas break into speckle;
- between minimum contrast 8 and 24 the difference is inside the noise (142/148 ms, then 173/156 ms).

**Choice:**
- **Block size 8:** within 2 cases of the best, and at minimum contrast 8 the fewest corrected or erased codewords per read of any size (14.2, against 14.6–16.1 for 4, 6, 10, 12 and 16). It is also about 1.4× faster than 6, and a power of two.
- **Minimum contrast 8:** the largest value that reads exactly as many cases as no gate (68 = 68), so it gives up nothing on the corpus. It still keeps local thresholds off in truly flat areas, and it sits well below the weakest contrast the reader is meant to binarise locally.
- **Regression floor:** `ThresholdTuningCorpus` asserts at least 66 of 128 (the chosen 68, less 2 for platform floating-point differences) and 0 results on the images with no symbol.
- **Honest note:** block size 8 is the value the checker found in a reference. It stays because the measurement supports it, not because of that.

## 15. Camera robustness, benchmark and the erasure reserve (T5, checkpoint 1)

No outside source was read and no code was seen in T5 so far. ZXing.Net 0.16.11 and zxing-cpp
3.2 ran only as black boxes on images we made; Pillow (test tooling only) wrote JPEGs and laid
out the photo sheets.

### Found by checking the printed photo sheets (before any photo was taken)

`tools/gen_photo_sheets.py` lays out 61 codes on 5 A4 pages. Read as page images, zxing-cpp
read all of them and our reader missed 11. Each miss led to a fix:

| Miss | Cause found | Fix (own design) |
|---|---|---|
| A18, v30 at 5 px/module on a page reduced for detection | The finder module size came out 9 % high on the reduced copy, so the version estimate (v27) ± 2 never reached v30; the local pass failed, and the global pass that happened to reach it is skipped once other codes are found. The version information is only read after a version passes the timing check | **Count the timing patterns** (`QrSampler.TimingSize`): along the timing row, between the two finders' long dark runs, modules 7 … n − 8 alternate one module at a time, so there are n − 14 runs. Both timing patterns are counted and their sizes tried first, then the estimate ± 1 or 2 (at most 5 versions, plus at most one from the version information: the worst case stays 6). A count is refused when any run between is not 0.4–1.6 modules long |
| B09–B16, eight Micro QR codes | The attempt budget (L-4, 64) ran out: every junk QR triple formed from Micro QR finders counted as an attempt, even when the timing check rejected it in microseconds | **An attempt counts only when a grid is decoded.** Candidates turned away before decoding (a triple failing every version's timing gate, a Micro QR finder with no placement) count against a separate internal cap of 16 per allowed attempt (1,024 by default), so a finder flood stays bounded. The worst-case number of decodes, which L-4 protects, is unchanged |
| — (needed by the line above) | `Maps` ran the alignment search for every version before the timing check, so turning a triple away wasn't cheap | **A cheap timing gate first:** the timing check (≥ 0.6) through the perspective basis (finder centres plus the corner where the finders' edge lines meet: no alignment search), then the full maps and the existing ≥ 0.75 check. Gating on the plain affine map lost 7 of 24 tilted scenes; the basis keeps all 24 |
| C17, C18, inverted codes next to normal ones | The inverted pass ran only when the normal pass found nothing (T3-13) | **Both polarities are always searched** (Normal and Thorough), and results never overlap: the T3-13 "per region in T5" step |

### F-4 (b): Micro QR keystones

- **First try: ranking by centring (dropped).** I ranked the 49 maps per placement by how cleanly module centres land (distance of each sample from its threshold, relative to the local range) and decoded the best 3. On the photo sheets the map that decodes ranked 0th to 21st. Variants shifted a whole module at the far corner score as well as the right one, and the score mostly follows the threshold's local structure. Recorded as a negative result; not shipped.
- **Shipped: the owner's suggestion.** Each keystone variant is decoded only if its own timing patterns pass the same gate as the placement (≥ 0.85).
- **The bound.** The variants keep the finder centre and both timing ends fixed, so this gate cuts the decodes on real images and noise, but not the theoretical worst case (25,088 per image). The per-decode bound was tightened with evidence instead: 10,000,000 Micro QR noise grids per version (`MisdecodeRateTests`, `CHUVADI_LONG=1`).
- **Also tried: wider keystone spacing**, 0/±0.75/±1.5/±2.5 and 0/±1/±2/±3 modules (same count). It read fewer tilted Micro QR codes (65 and 64 of 160, against 68). Not shipped.
- **The long run showed the residue is M1's.** M2–M4 accepted 0 of 30,000,000 noise grids. M1 accepted 2 of 10,000,000: M1 is detection only, with two check codewords and nothing else.
- **Three changes followed, each measured on the 1,280 Micro QR benchmark images:**

  | Change | Rule 5 | Effect |
  |---|---|---|
  | M1 refuses non-standard padding | T5-6 | M1 has no error correction, so the padding is its only further check. 2 of the 3 accepted M1 grids in a 30-million run had non-standard padding. After the change: 1 in 10,000,000. No read lost (our M1 symbols carry standard padding) |
  | At most 17 maps decoded per placement (the affine map plus the 16 nearest timing-passing variants) | F-4 | A real cap on the worst case: 25,088 → 8,704 decodes per image. Measured cost: none at 16 or 24 variants; 8 lost 7 tilted reads, 4 lost 12 |
  | At most 4 maps for M1 | T5-7 | M1 worst case 2,048 decodes per image. Cost: 1 read of 1,280. 1 map would cost 5, and 17 costs none but bounds M1 at about 0.41 % |

- **Resulting bounds per worst-case image:** QR 0.23 %, Micro QR M2–M4 0.09 %, M1 0.10 %. These are 95 % bounds from the long run, not measured rates.
- **A slip of mine, caught by its own numbers:** one experiment set a shell variable to an empty string, which still counts as set, so both runs of a comparison used the same setting. I spotted the mismatch and reran.

### The erasure reserve: a misdecode hole since T3, fixed

| Item | Source | Member | How |
|---|---|---|---|
| Found | The camera benchmark, after the mid-range threshold change below: 1 to 4 wrong reads in the blur condition (v4-L with 20 erasures and 0 errors; v7 with 38–40 erasures) | — | The acceptance rule 2t + e ≤ n − p (T3-4) lets erasures use every check codeword when p = 0 (version 4 and up). Then RS "solves" the erased bytes with nothing left to check them, and any received word passes |
| Fix | RS theory: each erasure spends one check codeword and each error two; what is left unused is the check | `ReedSolomonDecoder.ErasureReserve` = 4; the callers' erasure caps | With erasures, accept only if 2t + e ≤ n − max(p, 4). Errors-only decoding keeps the p rule; M1 keeps "no errors". A random word passes a block with 4 unused check codewords with probability about 256⁻⁴ ≈ 2 × 10⁻¹⁰ |
| Proof | — | `MisdecodeRateTests.QrNoiseWithErasuresNeverDecodes`, `MicroQrNoiseWithErasuresNeverDecodes` (new) | Random data with random modules marked unsure. With the reserve at 0 (the T3–T4 rule), v4-L accepted 73 and v7-L 70 of 5,000 noise grids (about 1.4 %); with 4, none. The earlier noise tests never marked modules unsure, so they never reached this path: a test gap, now closed |

### Binarisation: mid-range instead of mean (T5-3)

**Change:** each block's local threshold is now the mid-range, (min + max) / 2, of its 3 × 3 blocks. B-41 (a) and T3 used the mean over a wider window.

**Source (R-11, similarity check of T5a):** a local mid-range threshold with a contrast limit is Bernsen's method (S-RD-7, 1986). I knew it as a standard binarisation method; the paper itself wasn't read, and the bibliographic data and prose description were checked in a published overview. Our composition is our own: the extremes over 3 × 3 blocks of 8 pixels rather than a per-pixel window, the tuned limit of 8, and global Otsu (S-RD-4) for blocks below it.

**Why:** a mean is pulled off by a nearby bright or dark area. A hard shadow edge pulled the threshold up for pixels on the dark side, so a finder's light ring binarised dark and merged with its core.

**Measured on the full camera corpus**, with the erasure reserve in place (reads per condition, mean → mid-range):

| Condition | QR | Micro QR |
|---|---|---|
| perspective | 353 → 366 | 65 → 68 |
| blur | 140 → 194 (σ 0.5 module: 0 % → 77 %) | 40 → 44 |
| noise | 203 → 263 | 59 → 70 |
| scale | 507 → 558 (1.5 px/module: 24 % → 97 %) | 141 → 158 |
| light | 355 → 454 | 98 → 101 |
| rotation, jpeg, curl | 560, unchanged | 160, unchanged |

- No condition got worse. A smaller mean window (a 32nd of the shorter side) and a mean/mid-range blend were also measured, on the light, noise and blur conditions: both were better than the mean, and both worse than mid-range.
- **Minimum contrast re-checked under mid-range** (4, 8, 16, 24). The camera corpus doesn't move. The R-8 tuning corpus reads 83, 84, 81 and 70 of 128, so 8 stays, and that corpus's regression floor rises from 66 to 82.
- **Code:** the prefix sums and the window radius are gone. Memory falls from about 8 bytes per block plus the prefix tables to 4 bytes per block.

### The camera benchmark

| Item | Detail |
|---|---|
| Corpus | `Camera/CameraCorpus` (Conformance.Tests): 8 conditions × 8 levels × (70 QR + 20 Micro QR) = 5,760 images, made from fixed seeds by our encoder and the test `Scene` (new: `PlaceOnCylinder` for curl, `Vignette`, `Tilted` for a real 3-D tilt seen through a pinhole camera). Every image has a camera baseline: any rotation, light blur (0.35 module), a little noise, print contrast |
| Tool | `tools/bench_camera.py` writes the corpus, makes the JPEG condition with Pillow, runs zxing-cpp (Python), runs our reader and ZXing.Net (`Camera/CameraBenchmark`), and writes the report. Every reader gets the same pixels; a read counts only with the exact expected bytes |
| Oracle settings | ZXing.Net 0.16.11 with TryHarder, QR only (it has no Micro QR, F-4 of Rule 5). zxing-cpp 3.2 with its defaults (rotate, downscale, invert) plus try_denoise, and the format filter |
| Harness check | ZXing.Net's low rate on easy images (about 59 % at the easiest level) was checked before reporting it: it reads perfect renders at v4, v10 and v25, and a standalone run agrees with the harness image for image. Its misses climb with version on rotated, lightly blurred codes at 4 px/module. zxing-cpp's misses at the easiest level are codes near 45° at 4 px/module |
| Results | In `docs/design/06-0.1.0-benchmark.md` |

### Photo sheets and shot list (Rule 5 Q-11, overdue from T2)

- **Sheets:** `corpus/photo-sheets/`. 5 A4 pages and 61 codes, fictional text only, with a manifest of every exact text.
- **Shot list:** 200 photos over 3 lightings, 3 angles, 2 phones, curl, crumple and screen.
- **Regression test:** `PhotoSheetTests` reads every page exactly, including the structured-append set assembling to its whole message.

### Not done, by choice (T5-5)

The factorised IDCT. The 12 MP total is already 181 ms in this sandbox against the 400 ms target. A factorisation would save perhaps 15–20 % of `ReadLuminance`, and the checker names fast IDCTs as a similarity hot spot. It waits for Arun's bench run; if that misses the target, it will be derived from a cited paper, as the checker suggests.

### T5 checkpoint 2 (no photos yet)

| Item | Detail |
|---|---|
| R-11 source | Bernsen 1986 (SOURCES S-RD-7), cited in the binarisation paragraph above and in `BlockThreshold` |
| Photo split (owner A1-1) | Rule fixed before any photo exists; see `06-0.1.0-benchmark.md` and `tools/bench_photos.py split` |
| Photo benchmark | `tools/bench_photos.py run` and `Camera/PhotoBenchmark` (Conformance.Tests), dry-run on 6 synthetic "photos". ZXing.Net and zxing-cpp black box as before |
| Package check (owner A1-2, B-95) | `tools/check_packages.py`: explicit `PackageReference` and hint-path `Reference` items in the src projects and the repository-wide props, plus each packed nuspec's dependencies (only our own packages allowed). The restore graph isn't checked, because it lists SDK build tooling such as `Microsoft.NET.ILLink.Tasks`. Proven to fail on a planted package reference, hint path and nuspec dependency. CI wiring in T6 |
| Block size under mid-range (re-check) | Measured, not changed. Camera corpus: 8 → 6 → 4 reads +21, +71 of 5,760 (shadow, blur, tilt up; noise and 1.5 px/module down). R-8 tuning corpus: 84, 79, 80 of 128. 12 MP `Read`: 133, 141, 167 ms. Too mixed to decide on synthetic data; block 4 is the first candidate for the photos' tuning half |
| T6 notes found on the way | The nuspec still says "Chuvadi Contributors" (owner A1-4, B-4); `Chuvadi.Barcodes.Payloads` is packed although B-1 says `IsPackable=false` |

### T5 checkpoint 3: D-436 and `ReadEffort.Thorough`

- **D-436 (Arun, 27 Nov 2026):** every lean approved, T5-1 to T5-10, including T5-1 (the erasure reserve, as a bug fix), T5-3 and T5-8. The record goes into `DECISIONS.md` with the other D-entries at T6 (B-93).
- **A gap I found:** `ReadEffort.Thorough` was declared and documented, as adding "full-resolution tiled detection … and more sampling variants", but it behaved exactly like Normal. Built now (T5-12), within B-82, with one item dropped:

| Item | How | Evidence |
|---|---|---|
| Fine pass | A second local mid-range pass with 4-px blocks after the 8-px one. In B-82's place for "the Sauvola pass": the mid-range rule already replaced the mean, and the block-4 measurements (§15) show where it helps | Camera corpus, Normal → Thorough: more reads in every condition, fewer in none, 0 wrong (`06-0.1.0-benchmark.md`) |
| Full-resolution tiles | When detection ran on a reduced copy: 2,000-pixel squares overlapping by 400, the last moved in to the edge. Each is a view of the same pixels (`GreyImage.Tile`); its thresholds address the full image through an origin (`BlockThreshold.At`); candidates are converted to full-image pixels once | `ThoroughTests`: six small codes (QR v2 and Micro QR M3) at 2.2 px/module in a 12 MP image, all found by Thorough, not all by Normal |
| One budget | Every pass and tile spends the image's attempt budget and rejection cap (`Budget`), so the worst-case decode count per image, and with it the misdecode bound, is the same for every effort | A 40 MP finder flood under Thorough ends with no result in about 9 s |
| No repeats | A triple with a finder inside a symbol already read is skipped before any attempt. That applies to every effort, and changes no Normal result (camera corpus identical, read for read) | Normal's 12 MP time unchanged within this machine's noise (128 vs 188 ms for T5a on the same run pair) |
| Dropped: "more sampling variants per attempt" | More versions or keystones per attempt would raise the worst case that the stated misdecode bounds rest on | — |

### Arun's speed run (30 Nov 2026, T5a build)

- **Targets met on the i7-1255U.** 12 MP photo: median 218 ms, p95 309 ms (targets 400 ms and 1.5 s). Clean 1 MP PNG: 11.8 ms (target 25 ms). Full table in `06-0.1.0-benchmark.md`.
- **T5-5 is closed:** the factorised IDCT isn't built. No speed need, and it avoids the similarity hot spot.
- **T5-8 is confirmed:** the inverted pass stays on in `Normal`.
- **A CLI fix:** step 8 of the guide (an own photo, optional until the photos exist) showed that the CLI crashed with a stack trace on a missing file. It now prints a one-line error and exits with code 2.

### Photo sheets: layout fix before printing (owner request of 30 Nov 2026)

Request `barcodes-photo-sheets-fix-request.md` (SHA-256 0c2e8ffc…4b627cc9): layout only; the content check (D-60) had passed. Done in `tools/gen_photo_sheets.py`:

| # | Request | Done |
|---|---|---|
| 1 | Every code's full quiet zone (and an inverted code's dark surround) and every label ends ≥ 10 mm from every edge; codes not scaled | Codes are now laid out by a shelf packer, in the same order, inside a 10 mm margin (119 px, rounded up: 118 px would be 9.99 mm). Each item is as wide as its code or its label, whichever is wider. The tool refuses to write a page that doesn't fit. Module sizes are unchanged (whole pixels at 300 dpi) |
| 2 | No data change; `manifest.tsv` byte-identical | `b1fd8965…5f57` before and after. IDs, format, version, level, module size, mask and text are unchanged, and so are the labels |
| 3 | A 100 mm scale bar with 10 mm ticks on every page; new README check | Ticks are placed by their centres; first to last measures 99.99 mm at 300 dpi and 100.00 mm at the PDF's exact page size. README: "measure the scale bar … 100 mm ± 1 mm. If not, reprint at Actual size." |
| 4 | Exact A4 portrait pages (595.28 × 841.89 pt) | The PDF is now written by the tool itself: one 8-bit grey image per page, an explicit MediaBox and `/Rotate 0`, no metadata. Pillow can't give both A4 dimensions exactly from whole pixels. `pdfinfo`: 5 pages, each 595.28 × 841.89 pt, rotation 0 |
| 5 | No personal path in the README | Now "a folder outside the repository" |
| 6 | Regenerate and re-verify | The PNGs and PDF are regenerated, and the generator is deterministic (a second run gives identical bytes). The PDF rendered at 300 dpi (`pdftoppm`): every code reads exactly with ours and with zxing-cpp, and the nearest ink is 10.1 mm from an edge. New test `PhotoSheetTests.EverythingStaysTenMillimetresFromTheEdges`: no ink within 10 mm, and every code's reader-found outline grown by its quiet zone ends ≥ 10 mm from every edge. It caught the scale bar's first tick 1 px inside the margin before release |

Superseded: `sheets.pdf` `f0df5779…92774` (withdrawn) and the README `fa97a9ed…3cab8`.

### T5e: Micro QR timing-pattern tracking (B-48 (2), 30 Nov 2026)

**Why.** The one camera condition where zxing-cpp led ours on Micro QR was perspective (41.9 %
against 48.1 %). A Micro QR placement is an affine map from the finder's axes and a scale, and
the keystone variants (F-4 (b)) only guess at perspective around it.

**What a tilted symbol looks like.** Under perspective, row 0 and column 0 converge towards a
vanishing point, so they aren't parallel to the finder's centre lines. A first version walked the
timing patterns along the placement's axes and measured each module's centre along the walk
only. It drifted across the row and tracked only 3 of 18 tilted test renders. Measured, not
assumed: logging where each walk stopped showed it leaving the row into the data or the quiet
zone.

**Construction (own, from the Micro QR structure as already used in `MicroQrStructure`).**
1. Row 0 and column 0 are the finder's outer edge (modules 0–6, dark), the separator (7, light),
   then alternate from 8 (dark on even) to n − 1, with the quiet zone (at least two modules)
   outside. So every dark module of row 0 shows a dark-to-light step into the quiet zone at
   exactly v = 0; likewise column 0 at u = 0.
2. Across the pattern: a point on a dark module is moved so it sits half a module inside that
   step. The search runs from one module inside to 1.5 modules outside and takes the last
   dark-to-light step with only light beyond it, so a point that starts slightly outside the
   module, or on row 1, still lands on the symbol's own edge (`ToEdge`).
3. Start and direction: two such points on the finder's outer edge, at modules 1 and 5.
4. Along the pattern: each module's centre is predicted from the last centre and step, and taken
   as the middle of the run of the expected colour nearest the prediction, sampled every tenth of
   a module over ±1 module (`RunCentre`). A run shorter than half or longer than 1.6 modules, or
   one reaching the window's end, stops the walk (no map). Dark modules are then moved across as
   in step 2. The step is the mean of the last step and the measured move.
5. The map: a least-squares projective fit through every measured centre (both patterns), plus
   the finder's inner 3 × 3 module centres from the placement's map, where the affine map is
   reliable. `Homography.FitLeastSquares` builds the same two linear equations per point as
   `FromPoints` (§10), sums them into the 8 × 8 normal equations, and solves with the existing
   elimination, with the image points centred for conditioning (SOURCES S-RD-8 for the method).

**Where it's used.**
- In `MicroQrLocator.Locate`, a placement whose affine map fails the 0.85 timing gate is tracked,
  and the tracked map faces the same gate. Logging showed this was the bottleneck: at strong tilt
  the affine map can't pass, so the placement was dropped before tracking ran.
- In `BarcodeReader.Candidates`, the tracked map is tried first, then the placement's map and the
  keystone variants. A placement that already came from tracking isn't tracked again.
- The caps are unchanged (4 placements per finder; 17 maps decoded per placement, 4 for M1; each
  map must pass the gate itself), so the worst-case decodes per image and the F-4 bounds stay as
  they were (0.09 % M2–M4, 0.10 % M1). The symbol decoder is untouched, so the measured noise-grid
  rates still apply.

**Measured.**

| | Without tracking | With tracking |
|---|---|---|
| Tilted renders, far row and column within (`TrackingFindsTheFarCornerOfATiltedMicroQr`, 18 cases, tilt 30–50°, camera 1.5 code widths away) | affine map off by 1.9–6.8 modules | tracked in 16 of 18, worst 0.61 modules |
| Tilted scenes read (`ReadsStronglyTiltedMicroQr`, 24 scenes, M2–M4, tilt 30–45°) | 0 of 24 | 11 of 24 |
| Camera corpus, Micro QR perspective (160) | 67 | 76 (zxing-cpp 77) |
| Camera corpus, Micro QR overall (1,280) | 920 (71.9 %) | 930 (72.7 %) |
| Camera corpus, QR overall (4,480) | 3,515 | 3,515 |
| Wrong reads, whole corpus | 0 | 0 |
| Speed, 12 MP photo-like JPEG / clean 1 MP PNG, `Normal` median | 119 / 17.0 ms | 123 / 12.4 ms (within run-to-run noise) |

Per level, perspective: 100 100 85 40 10 0 0 0 → 100 100 95 65 20 0 0 0 (zxing-cpp 75 85 85 65
50 20 0 5). Under `Thorough`: 79 of 160. Light also gained one image (101 → 102, a level-4
shadow).

**Lead for the rest of the gap (not done here).** At 26–32°, logging the stages on the corpus
images (modules 3.3–4.7 px) showed that wrong sizes pass the timing gate: `BestScale` can
stretch a 13 or 15 grid by up to 15 % over a tilted 17. The four placement slots then fill with
wrong-size hypotheses (often a mirror pair each), and the true size doesn't reach decoding.
Raising the slot count would change the F-4 worst case, so it isn't touched. Ranking placements
so that each size keeps at most one slot is the candidate, and needs its own Rule 5 line.

**Negative results kept.** Along-only tracking (3 of 18 tracked); keeping a point unchanged when
it starts outside the dark module (12 of 18).

**Found on the way: an internal type in the public API docs (existing since T5a).**
`tools/gen_api_docs.py` matched every `public` type declaration line by line, without looking
at the type around it. `MicroQrLocator.Placement` is a `public` record nested in an `internal`
class, so it had a page (`docs/api/Decoders/Placement.md`) and a line in the index, naming the
internal `Homography`. The generator now skips the whole body of any type that isn't public.
Regenerated: exactly that page and its index line go, and nothing else changes. The page must
be deleted in the repository, not just left out of the copy.

**Shot list correction (14 Dec 2026, D-518).** `corpus/photo-sheets/README.md` §3 gave `SD01_L2_30_P1.jpg` as a whole-page example, but the shot list (§4) photographs D01 and D02 as single codes, and no whole-page shot of page D exists. The example now reads `D01_L2_30_near_P2.jpg`, under its own line, and the whole-page line says page C is the only whole-page target. Text only: the shot list, the manifest, the sheets and `tools/bench_photos.py` are unchanged (the tool already reads `D01_…` as target D01).

### T5f: T5-13 approved; T5-14 measured and not kept (25 Dec 2026, D-910)

**T5-13 (timing-pattern tracking, T5e) is approved as built** (D-910, Arun). No change.

**T5-14 (placement ranking): built behind a scratch switch, measured, and not kept,** as D-910 asked ("measure before keeping it").
- **What was tried:** two readings of "each size keeps at most one placement slot". v1: one slot per size across both mirror sides. v2: one slot per size and mirror side. Both kept the 4-slot cap (now the named constant `MicroQrLocator.MaxPlacements`, no behaviour change) and the 17/4 maps per placement, so the F-4 bounds were untouched.
- **Camera corpus, Micro QR (1,280 images):** baseline, v1 and v2 all read **930**, condition by condition identical (perspective 76/160 each), with 0 wrong reads.
- **Why:** on 60 new test scenes (M1–M4, 4 px modules, tilt 20–32°, blur and noise; `PlacementRankingTests`), logging every candidate *before* the cut showed that **the cut never removed the true size**. In each of the 10 scenes it missed, the true size never passed the timing gate at all. The T5e reading ("wrong sizes fill the slots") was taken from the list after the cut and was wrong for these scenes; it's corrected here.
- **The real cause, measured on those misses:** for the true size, `TrackTiming` returned no map in every case, and the affine timing score was 0.41–0.82 against the 0.85 gate. `BestScale` often sat at its +15 % search limit (scale 1.14–1.15), so the size estimate at ~4 px modules under tilt falls outside the search range.
- **Kept:** the two tests, pinned at today's levels (true size reaches a slot in 50 of 60, floor 49; reads 29 of 60, floor 28; wrong reads 0). A later fix shows as a gain, a regression as a failure.
- **Proposed next (T5-15, needs a Rule 5 decision, not built):** make tracking and scale search work at small modules. Candidates: sub-pixel (bilinear) sampling in `RunCentre`/`ToEdge` instead of nearest-pixel; starting the timing walk from a measured module size rather than the affine one; and, only if those aren't enough, a wider `BestScale` range, which risks more wrong-size passes and must be measured against the misdecode tests.

### T5g: T5-15 (a), small-module tracking (26 Dec 2026, D-915)

**Approved:** T5-15 option (a) only (D-915, Arun): sub-pixel sampling in tracking's run and edge measurements, and the timing walk starting from a measured module size. Measured, with caps and misdecode limits unchanged, and kept because it helps. (b), a wider scale search, isn't approved and wasn't touched.

**Construction (own):**
1. **Sub-pixel sampling** (`IsDark`): the grey value at a point is interpolated bilinearly from the four nearest pixel centres (pixel x covers [x, x + 1), centre at x + 0.5; S-RD-9) and compared with that pixel's threshold. `RunCentre` and `ToEdge` use it in place of nearest-pixel samples, so at 4 px modules a run's length and an edge's position aren't rounded to whole pixels.
2. **Measured module size** (`FinderRun`): along row 0 (and column 0) the finder's outer edge is one dark run exactly 7 modules long, from the corner (quiet zone before it) to the separator (light after it). From the cross-corrected point on module 1, the run's two ends are found by sub-pixel steps of a twentieth of the affine module, and the module size is the run's length / 7 (accepted within 0.5–1.6 × the affine estimate). The points on modules 1 and 5 are then re-taken at the measured spacing, so the walk's first step is measured, not inherited from the affine scale (which T5f found pinned at the scale search's ±15 % limit).

**Measured (tests first; before → after):**

| | Before (T5f) | After |
|---|---|---|
| `SmallModuleTrackingTests`: tracking from an affine scale off by 15–25 %, 240 cases at 4 px modules | 7 tracked, 4 on the grid | 199 tracked, 185 on the grid |
| `PlacementRankingTests`: true size reaches a slot (60 small tilted scenes) | 50 | 60 |
| `PlacementRankingTests`: reads (same 60) | 29 | 51 |
| `ReadsStronglyTiltedMicroQr` (24 scenes, 30–45°) | 11 | 23 |
| Camera corpus, Micro QR (1,280) | 930 | **953 (74.5 %)** |
| Camera corpus, Micro QR perspective (160) | 76 | **93** (zxing-cpp 77) |
| Camera corpus, QR (4,480) | 3,515 | 3,515 |
| Wrong reads, whole corpus | 0 | 0 |
| Speed, 12 MP photo-like / 1 MP clean, `Normal` median, alternating A/B runs | 112–117 / 14–15 ms | 110–113 / 14–15 ms (no measurable cost) |

Micro QR per condition: blur 44 → 46, noise 70 → 71, light 102 → 105, perspective 76 → 93; the rest unchanged. `Thorough`: perspective 96, blur 56, noise 72, scale 160, light 117.

**Variants measured and not kept** (all on the same tests and the corpus):
- Sub-pixel sampling alone: corpus not run; tests 43/60 small reads, 16/24 strongly tilted, 1/240 from a wrong scale. The measured start is what fixes the wrong-scale case.
- Measured start alone (nearest-pixel): 46/60, 21/24, 160/240.
- Starting from the separator's own length (module 7) instead of the 7-module average: corpus 945; tests 50/60, 21/24, and one fewer strong-tilt track (15/18).
- Using the measured start only when it differs from the affine scale by more than 10 %: corpus 947; 45/60, 20/24.
- **Kept:** the plain version above (corpus 953), which is also the approved description.

**One test guard re-pinned, and why.** `TrackingFindsTheFarCornerOfATiltedMicroQr` (9 px modules, up to 50° at 1.5 code widths) still tracks 16 of 18. Its worst tracked case went from 0.61 to 0.84 modules: in that one extreme render, strong perspective makes the 7-module average differ from the module size where the walk starts. Its limit moves from 0.75 to 0.9 modules, with the reason in the test. The end-to-end guard on the same kind of scenes, `ReadsStronglyTiltedMicroQr`, went from 11 to 23 of 24, and its floor rises from 10 to 22. `PlacementRankingTests` floors rise to 59 and 50; `SmallModuleTrackingTests` floors are 195 tracked and 180 on the grid.

**Bounds:** unchanged. The caps (4 placements per finder, 17 maps per placement, 4 for M1, each map through the gate) are untouched, so the worst-case decodes per image and the F-4 bounds stay at 0.09 % (M2–M4) and 0.10 % (M1). The symbol decoder is unchanged, so the noise-grid rates still apply.


### T5h: T5-16, JPEG data after EOI decoded with a warning (26 Dec 2026, D-918)

**Why.** All 197 pre-check photos (both phones, the same model) failed with `TrailingData` "Data after EOI.": each has a second, smaller JPEG after the main image's EOI, then a vendor block ending in ASCII "SEFT". The pre-check ran on sandbox copies cut at EOI; the reader itself could not open the photos.

**Arun's decision (D-918), option (a) with a warning,** per his standing "no silent drops, only add warnings" rule: decode the main image, ignore everything after its EOI, keep the existing size and time limits, and report what was ignored. Pixels unchanged; no new option.

**What changed.**
- `JpegDecoder`: at EOI with bytes after it, records the offset instead of throwing. Nothing after EOI is parsed; segments before EOI are checked as before.
- `JpegReader.Read` / `ReadLuminance` (and so `ImageReader`): attach one `ImageDecodeWarning` (Kind `TrailingDataIgnored`, Offset, Length, Trailer, Message). The trailer kind is by signature only: FF D8 FF at the start gives `EmbeddedJpeg`, "SEFT" at the end gives `VendorTrailer`, both can be set, otherwise `Unknown`.
- New public API in Core: `ImageDecodeWarning`, `ImageDecodeWarningKind`, `[Flags] ImageTrailerContent`; `LuminanceImage.Warnings` and `PixelBuffer.Warnings` (empty by default, and for images made from the caller's pixels). `LuminanceImage.FromPixels` carries the buffer's warnings over.
- `ReadInfo` is header-only and unchanged. PNG data after IEND is still rejected (not part of D-918; question to Arun).
- The CLI's `read` prints the warnings.

**Tests (written first).** `JpegTrailingDataTests`: trailers built from the photos' structure, no photo bytes: one zero byte, 64 zero bytes (Unknown); an embedded baseline JPEG (EmbeddedJpeg); filler + "SEFH" + 8 bytes + "SEFT" (VendorTrailer); embedded JPEG + that block (both). Each checks pixels equal the plain file's through `JpegReader.Read`/`ReadLuminance` and `ImageReader.Read`/`ReadLuminance`, the warning's fields, and that `FromPixels` keeps it; plus no warnings on a plain file or on `FromGray8`. `JpegStructureTests.Broken()` loses its two `TrailingData` cases ("byte after EOI", "second image after EOI"), which now decode.

**Results.**

| | Before | After |
|---|---|---|
| Pre-check photos opened by the reader (original files) | 0 of 197 | 197 of 197, each with one warning (embedded JPEG + vendor trailer) |
| Target reads, ours, original files vs cut-at-EOI copies | — | P1 170 = 170, P2 129 = 129; no photo differs |
| Wrong reads | 0 | 0 |
| Speed, one 4000×1848 photo, `ReadLuminance` median, original vs cut copy | — | 79.6 vs 72.4 ms (run-to-run noise; `Read` 83.8 vs 82.5 ms) |

**Bounds and limits:** unchanged. Size, memory and time limits apply to the main image exactly as before; the trailer is only scanned for two fixed signatures (3 bytes at the start, 4 at the end).

### T5h (cont.): photo tuning on the tuning half (96 photos, 239 target codes), 26–27 Dec 2026

The photo set is final (200 scored; split `corpus/photo-split.tsv` `6ca5904e…6f95`, 96 tuning / 104 held out, made once by the file-name rule before any tuning). Everything below is measured on the tuning half only; the held-out half is untouched until the Q-19 report. zxing-cpp is run as a black box (version 3.2.2 after the rebuild below; the earlier runs used the version then installed, which read 176 of 239 here against 178 now).

**Baseline:** ours 161, zxing-cpp 176, wrong reads 0 / 0. Of the 19 codes zxing-cpp read and we didn't: 7 read when cropped (the whole-image search loses them: small page-C codes, A04, B16, C18); the rest failed in grouping, finder detection under blur, or sampling (crumpled C05: 4.2 % of modules wrong at a crease; A03 at 45°: 11 % wrong along one edge). Not the cause: detection size (8 MP and 12 MP read 156 and 149: the block threshold and finder detector are matched to the 4 MP scale) and limits (`ForTrustedInput` +1).

**T5-17 (kept, D-933): finder size agreement 1.5 → 2.0.** Under 30–45° tilt at close range the near finder measured 1.53–1.54 times the far one (A13, A16), so the right triple was rejected. Camera QR 3,515 → 3,556 (perspective 366 → 407 of 560); 1.75 gave 3,544, 2.5 gave 3,558. Tuning half +1 (A13). Wrong reads 0; corpus time 44.1 / 44.3 s against 45.2 / 42.3 s (alternating runs). Grouping and attempt caps unchanged. Pinned by `FinderGroupingTests` (up to 2.0 times groups; 2.05 and 2.5 times don't).

**T5-18 (kept, D-933): Normal's 4-px second look only when the 8-px pass found nothing.** Always-on in Normal: camera Micro QR 953 → 981, QR 3,556 → 3,632, tuning 165, but real photos +70 % (median 90 → 160 ms). Only-when-nothing-found: the same camera gains (Micro QR blur 46 → 56, light 105 → 117; QR blur 194 → 210, light 454 → 487, perspective 407 → 427), tuning 162 (sheet photos usually find some code first), corpus 44 → 50 s, photos 93–110 ms against 90–94 ms. Wrong reads 0. Worst case: an image with no code runs one more detection pass; the attempt budget is shared, so worst-case decodes are unchanged. Pinned by `FineSecondLookTests` (60 blurred, unevenly lit scenes: 29 without, 33 with; floor 33).

**T5-19 (measured, not kept): Micro QR axis fallback.** Under blur the finder's light separator closes and the edge-line refinement swings one axis (B03: refined axes 148° apart; B08: 26°), so no placement passes the timing gate (0.45–0.71 against 0.85). A guard keeping a refined axis only within 15°/20°/30° of the ray grid read 158 / 161 / 162 on the tuning half (the refinement is usually right). A fallback tried only when no placement passed (each refined axis with its square, then the ray grid's axes; same gate and cap) read camera Micro QR 986 but lost B11 (161). Re-measuring each fallback axis's length from the finder's outer edge (the length came from the ray grid's angle, so a turned axis kept the wrong length and the ±15 % scale search could not reach the 45° foreshortening): camera 985–986, tuning 160 (lost B11, B12). Not kept: it loses tuning photos. The cause (axis length not re-measured after refinement) is noted for 0.2.0.

**T5-20 (kept, D-979 coordinator lean under Arun's overnight rule, pending his confirmation): shifted grid for creased paper, v ≤ 6.** Crumpled C05 (v2-M) got the right triple and an anchored map with timing 0.88, but 26 modules wrong (4.2 %): a column shifted about 0.4 module by a crease, and the far corner drifting half a module, beyond Reed–Solomon. `ShiftedModuleMap`: from the best map, windows of 5 × 5 modules every 3 modules; in each, the shift (≤ 0.4 module, coarse 0.2 then fine 0.07) maximising mean centre distance from the local threshold minus mean boundary distance; kept only if it beats no shift by ≥ 2 grey levels; blended bilinearly; measured lazily. The first score (centres only) slid edge windows into the quiet zone (C05 far corner 16 → 19 wrong); subtracting the boundary term fixed that (C05: 17 wrong, decodes).

Placement within the B-49 cap of 4 grids per version, measured:

| Variant | Tuning half | Camera QR | Camera time |
|---|---|---|---|
| Baseline (T5-18) | 162 | 3,632 | 50 s |
| (a) shifted replaces the second map | 167 | 3,617 (blur −3, light −4, noise −8, scale −2) | 104 s |
| (b) slots: best T+N, second T, shifted N | 168 | 3,630 | 54 s |
| **(c) slots: best T+N, second N, shifted N** | **168** | **3,635 (perspective +3, no losses)** | **52 s** |
| (d) slots: best T+N, second T, shifted T | 166 | 3,628 | 53 s |

(c) gains C08 (crumpled L1), C04 and C08 (crumpled L3), C03 (SC_L1_30), C02 and C09 (SC_L3_0) and loses none; Micro QR unchanged (981); wrong reads 0. Real photos, three alternating rounds of 12: totals 1,321 / 1,302 / 1,345 ms without, 1,459 / 1,281 / 1,298 ms with (noise). Pinned by `CreaseTests` (60 synthetic creased v2–v6 codes: 26 without, 31 with, none lost; floor 31). Misdecode bound unchanged: at most 4 grids per version, same decoder.

**Small page-C codes (D-979: left as is for 0.1.0).** After T5-20, page C on the tuning half is level with zxing-cpp (98 of 154 each); T5-20 itself picked up C03, C04 and C09. The every-image 4-px pass on top of T5-20 adds no page-C code (tuning +1, B13) for +40–70 % time per photo (12 photos: median 117–147 → 190–204 ms; page-C photos 138–157 → 218–224 ms, slowest 632–661 → 899–978 ms). Remaining against zxing-cpp on page C: C11 (45°), C05 (crumpled L1), C18 (Micro QR, both crumpled shots).

**Sandbox rebuild (27 Dec 2026).** The sandbox was reset after the work above. It was rebuilt from `main` at `0325bccc`: the 66 unread removals done again from `git ls-files` lists with only counts printed (29 old `src` files, the 17 old test `.cs` files, the old CLI `Program.cs`, 18 old `docs/api` pages, `docs/design/03-m2a-core-qr.md`; the six root images stay for the final APPLY, B-90), then the T5h zip (`fb1d9137…`) on top. All suites matched T5h exactly (Decoders 2,216). The photo set was rebuilt from Arun's zips by SHA-256 (200 scored) and the split regenerated by the same rule: identical file. T5-17, T5-18 and T5-20 were applied again and reproduced the reported numbers exactly (981 / 3,632 / 162, then 981 / 3,635 / 168 with the same six photo gains). The temporary diagnostic test used during tuning was not recreated.

## T6: hardening, release and docs (27 Dec 2026)

**`BarcodeResult` reshape (A-208 (b′), Q-202; D-026).** Top level: `Format`, `Bytes`, `Text` / `TextError` / `TextSource`, `SymbologyIdentifier`, `IsGs1`, `Eci`, `StructuredAppend`, `Corners`, `Mirrored`, `Inverted`, `Qr`. `QrDetails`: `Version`, `Mask`, `QrLevel` / `MicroQrLevel`, `Segments`, `NonStandardPadding`, `Fnc1`, `AimApplicationIndicator`, `CorrectedCodewords`, `ErasedCodewords`. One path per fact (pinned by `ResultShapeTests.QrFactsHaveOnePathOnly`). Every use was found by the compiler (25 sites in tests and the CLI, 1 in the assembler). **Same reads before and after:** camera corpus identical per condition (981 / 3,635), tuning photos identical code for code (168). `BarcodeFormats.Default` added (QR | Micro QR) and made the `ReadOptions.Formats` default.

**Symbology identifier (U-210; D-027).** ISO/IEC 15424 is paid, so the QR-family modifiers were taken from zxing-cpp 3.2.2 as a black box on symbols our encoder made: plain `]Q1`, UTF-8 with ECI 26 `]Q1`, GS1 `]Q3`, GS1 with ECI `]Q3`, AIM `]Q5`, AIM with ECI `]Q5`, Micro QR `]Q1`. In its ECI text mode zxing-cpp re-sends every payload with ECI escapes and reports `]Q2`, `]Q4`, `]Q6` (base + 1), even for symbols without an ECI, so the even modifiers describe the transmission, not the symbol. Our result bytes carry no ECI escapes, so we report the base modifier. GS1's `]Q3` is also in the GS1 General Specifications. Pinned by `ResultShapeTests`.

**Fuzzing (brief §5).** FsCheck 3.0.0-rc3 (API checked with a compile probe outside the repo). `FuzzTests`: QR encoder 1,500 cases and Micro QR encoder 800 (strings biased to lone and reversed surrogates, U+FFFD, NUL, Kanji, emoji, Latin-1, digits × every option including out-of-range versions, masks and AIM indicators): only `BarcodeEncodingException`, `ArgumentException` or `BarcodeLimitExceededException`; Auto-charset successes read back byte for byte through our reader. Reader: 1,000 noise and module-texture images give no result and no exception; 700 damaged renders (filled, cleared or noised rectangles) never give a result other than the original. The existing image `MutationTests` (9 files × 400 rounds × 3 read paths) take the same `CHUVADI_FUZZ_SCALE`. Runs here: CI size clean; 20× (about 64,000 encoder and reader cases) clean; images 5× (18,000 mutated files) clean. One failure on the first run was a test bug (a fixed version 1-H too small for the text); fixed to `MinVersion`.

**NativeAOT and WASM (B-78).** `tests/Chuvadi.Barcodes.AotSmoke` (not in the solution): QR Latin-1, QR Kanji (CP932), QR UTF-8 with ECI and Micro QR round trips through PNG and our readers, SVG, and a JPEG read. `PublishAot` linux-x64: zero trim or AOT warnings, all checks pass. Size: 2.61 MB against 1.15 MB for an empty AOT console app, so the five libraries add 1.46 MB. The CP932 tables can't be measured apart: the binary is the same size without the Kanji call, because the encoder and the reader's text decoding reach `CodePagesEncodingProvider` on every path; the framework's code-page assembly is 0.85 MB of IL. The WASM smoke project compiles the same `Program.cs` and builds with the wasm-tools workload. The publish needed SDK 10.0.405: with 10.0.203 the NativeAOT compiler package for runtime 10.0.7 fails NuGet audit (a published high-severity advisory), and audit warnings are errors here; CI uses the newest 10.0 SDK.

**Packages and CI (B-1, B-4, B-93, B-95; D-034).** `Authors` "Arun", `Copyright` "Copyright © 2026 Arun", tags trimmed; the Encoders description no longer claims symbologies 0.1.0 doesn't have; Payloads `IsPackable=false`. `dotnet pack` gives exactly five packages, and `tools/check_packages.py src <dir>` passes. `ci.yml`: the package check after pack; an `aot-smoke` job (linux-x64, win-x64) failing on any `IL`/`IL3` warning and running the binary. `release.yml` on `v*`: tag must equal `<Version>`, build, test, pack, package check, `SHA256SUMS`, `gh release create` (no third-party actions).

**Benchmark label (D-033).** `PhotoBenchmark` and `bench_photos.py` now get every sheet code (`photos-known.txt`) and report wrong reads (bytes matching no sheet code, nor a piece of one) apart from other sheet codes read (neighbours in frame). Before, neighbours counted as wrong reads (272 ours, 373 zxing-cpp on the 200 photos); the true wrong reads were 0 and 0.

**Docs.** README rewritten (its quick start no longer compiled; now compiled and run): what 0.1.0 does, accuracy per condition on both corpora with the gap to zxing-cpp stated plainly, the known causes, packages, roadmap without Model 1. CHANGELOG 0.1.0 section. D-025 to D-034. The benchmark doc's "Final numbers" from a fresh run of both corpora with both oracles on the final build.

**Arun's answers (D-1009, 27 Dec 2026).** All leans approved: T5-20 kept; page C left as is; 0.1.0 ships with the gap to zxing-cpp written plainly; symbology identifiers `]Q1`/`]Q3`/`]Q5` only; PNG data after IEND stays rejected (D-035); the "SEFT" trailer flag renamed `VendorTrailer` and the phones' maker no longer named anywhere in the repo (D-036); D-436 covered every tier line as built, and the bytes overload has no ECI option (D-025). The rename changes one enum member's name only (value 2 unchanged); the trailing-data tests pass under the new name.

**Flaky timing test (D-037).** In the APPLY rehearsal one Decoders test failed once and passed on rerun. Under deliberate CPU load it reproduced: `FinderFloodStaysBounded` took 2,730 ms against its 2,500 ms wall-clock limit (typical 0.6–1.7 s). The limit is now 10 s, test file only; the reader is unchanged.

## T6c: working memory of finder detection and grouping (D-1023)

**Rule 5 line (written before the change).** B-42/B-43 and L-11: `MaxWorkingBytes` bounds the working memory of finder detection and grouping whatever L-3 (`MaxFinderCandidates`) and L-10 (`MaxGroupingEvaluations`) are set to. Each structure the stage builds gets a planned-bytes figure that is an upper bound on what it allocates (array doubling and the copy made while growing included). The figure is checked against `MaxWorkingBytes` before the structure is built and again every 65,536 entries. Passing the limit throws `BarcodeLimitExceededException` with `LimitName` "MaxWorkingBytes". No public API changes; default reads are unchanged (measured peaks: 547k runs and 43.5k blobs per pass, under 30 MB per structure against 256 MB). Count-based checks: grouping reports its evaluations, the candidates it used and its planned bytes internally, so tests check L-10 by exact count, L-3 by candidate index, and the planned bytes against measured allocation.

**Why.** Auditor-2 lifted L-3 and L-10 together and the process ran out of memory: grouping kept every scored triple in a set and a list, and neither was counted against `MaxWorkingBytes`. The defaults (256 candidates, 131,072 evaluations) cap both at a few MB, which is why they were safe. Reviewing the same stage found the run store counted at 16 bytes per run against a real peak of about 48 (four doubling int arrays, old and new alive together while growing), and the blob and candidate structures not counted at all.

**Tests first.** `WorkingMemoryLimitTests.LiftedFinderAndGroupingLimitsStillStopAtMaxWorkingBytes` (the 10,000-square flood, L-3 and L-10 lifted, `MaxWorkingBytes` 64 MB, on the default and on the trusted limits) was run against the T6b code with the heap capped at 2 GB: both cases failed with `OutOfMemoryException` after about 30 s, reproducing Auditor-2's finding. With the change they throw `BarcodeLimitExceededException` ("MaxWorkingBytes") in about a second.

**Change.**
- `FinderGrouper`: plan = 208 bytes per candidate (grid cell) + 120 per triple scored + 72 per triple kept; checked before the grid is built and every 65,536 scored triples, one step ahead. Evaluations are counted so that exactly `MaxGroupingEvaluations` are made at most. The two small arrays made for every triple examined (the sort key and the corner order) are now locals; the order and the scores are unchanged.
- `RunLabeller`: 64 bytes per run (was 16: four int arrays that double, every size allocated on the way) and 232 per component, checked every 65,536 runs and every 65,536 components.
- `FinderDetector`: 440 bytes per component (the component, its grid cell, a candidate and the caller's copy), checked before the grid is built.
- The per-entry figures allow for prime-table growth in .NET hash sets and dictionaries: capacity can end at about 2.4 times the count, and every size on the way is allocated, so 5 times the slot size. A first figure of 4 times was 2.4 % short of the measured allocation for grouping, which the test caught.

**Measured.** On the camera corpus and all 200 photos the peaks per pass are 547k runs and 43.5k components, under 30 MB per structure against the 256 MB default. Planned bytes are at least the allocation measured on the thread and under 4 times it, for grouping (a 225-candidate lattice) and for detection (the flood, and 1,600 × 1,600 noise). Reads are identical: the camera corpus per condition, the tuning photos code for code, and the full real-photo report (held-out and tuning tables, wrong reads 0/0).

**API pages (D-039).** Regenerating `docs/api` for the new `MaxWorkingBytes` text showed the generator skipped properties written with an accessor block on the following lines: the `ReadLimits` and `RenderLimits` pages listed only `Default`. The generator now recognises them; only those two pages change, and regeneration is stable.

## 0.2.0, T1: count-based checks (D-1046)

0.2.0 is built as a delta on the 0.1.0 candidate (t6c), which stays as Auditor-2 checked it. T1 only extends what 0.1.0 does: no new public API, no new symbology.

**Rule 5 line (written before the change).** L-3, L-4, L-10, L-11 and `MaxResults`: an internal `ReadStats`, filled by an internal overload of `BarcodeReader.Read`, records for every detection pass (and every Thorough tile) the candidates found and grouped, the grouping evaluations and the planned bytes of each stage, and for the whole call the attempts, rejections, Micro QR finders tried and results. The public `Read` passes nothing and behaves exactly as before. Tests use it to check each limit by count; the clock stays only as a hang backstop. No public API change, no change to what is read.

**Tests first.** `ReadStatsTests` (7 tests) was written against a stub overload that recorded nothing: all 7 failed. With the counters wired in, 6 passed and one failed on my own expectation: I expected four passes for a readable code (8 px, then inverted 8 px and 4 px), but `found` is shared by both polarities, so once the code is read Normal skips the 4-px and global passes in the inverted search too (T5-18): two passes. The test now states that. The flood tests check counts: the 1,600 px flood fills L-3 exactly (256 grouped) and stays within L-10 and L-4; the 7,700 × 5,100 Thorough flood runs exactly 6 passes and 30 tiles (5 × 3 per polarity). Their clock limits are now a 60 s hang backstop (D-041).

**API pages (D-040).** A reflection check of every public member of the five packages against `docs/api` found 10 members with no entry: `ImageReader.Read`, `ReadLuminance` and `ReadInfo` and `ReadLimits.ForTrustedInput()` (body after a trailing `=>`), `PixelBuffer.BytesPerPixel` (`=> format switch` continuing on the next lines), the `BitMatrix` indexer, and the parameters of `SymbologyIdentifier` and `ImagePoint` (a `record struct` was not treated as a record). The generator handles all three forms now; six pages gain the entries, no other page changes, and regeneration is stable. Constructors that are not declared (the options classes) have nothing to document.

**API reference test (D-040).** `ApiReferenceTests.EveryPublicMemberHasAnEntry` (Conformance) reflects over the five packages and checks each public member against its `docs/api` page: methods, properties, fields, enum values, indexers, declared constructors, and the parameters of positional records (implicit constructors and compiler-generated record members are skipped). Run against the t6c pages it failed with exactly the 10 members listed above; with the regenerated pages it passes.

## 0.2.0, T2: QR reader gaps (D-1053), tuning photos and synthetic images only

The 104 held-out photos are not used: tuning works on the 96 tuning photos and synthetic images only, until Arun decides on a new shoot (plan §3).

**Diagnosis.** On the tuning half, zxing-cpp reads 16 targets we miss and we read 6 it misses. Cropping each missed target from zxing-cpp's position (a black-box result only) and reading the crop: 5 crops read (the miss is in the full image) and 11 don't. In the 11, the finder detector finds 0 or 1 of the three finders; on the clean, flat A04 (v4-H, about 16 px per module) the global binarisation shows all three finders plainly, yet only one is accepted. Cause: blur closes the light separator, the finder's dark ring joins neighbouring dark modules, and the ring–core pair fails its area-ratio and shape tests. The 1:1:3:1:1 run test through the centre stays inside the finder and still passes.

**Rule 5 line (written before the change), T2-1: core-led finder confirmation.** B-42: a dark component that is solid and square-ish (fill at least 0.6 of its box, aspect at most 2) and that no ring has claimed as its core becomes a finder candidate when the 1:1:3:1:1 run test passes along both the row and the column through its centre. Its module size is the mean run unit of the two axes; its score is the run error plus a fixed penalty, so ring-confirmed candidates rank first within L-3. Decoding still verifies every symbol (no change to the wrong-read guards). Measured on the camera corpus and the tuning photos; kept only with no lost reads beyond noise and no wrong reads.

**T2-1 measured (kept).** Camera corpus: QR 3,635 → 3,654, Micro QR 981 → 990, wrong reads 0. Tuning photos: 168 → 170 of 239 (A04 and page-C C05 gained, none lost), wrong reads 0. Camera run time about 9 % longer. On the blur sweep (v4-H, 6–16 px modules, blur 0.3–0.7 module), finders are now found in nearly every case; reads are unchanged there, because the remaining failures come after detection.

**T2-2 (measured, not kept): a symbol-scaled threshold.** Hypothesis: with large modules the pass threshold's 3 × 3-block neighbourhood (24 px) spans only about two modules, so under blur its mid-range falls inside one module. Built as a per-symbol local threshold whose neighbourhood spans four modules. On the blur sweep it lost 8 and 10 px modules at blur 0.6 module (read before) and gained nothing: a wider window is dominated by large solid areas at full contrast, while an isolated blurred module keeps only about a third of its contrast, so the small window adapts better. Reverted.

**T2-1 tests first.** `JoinedFinderTests` paints short dark bridges across each finder's separator into the next modules, away from the centre lines, so every ring joins its neighbours while the runs through the centre stay intact (the bridges cost a few format and data modules, which error correction absorbs). With the t6c detector, 4 of its 5 tests fail (the three reads and "finds all three finders"); with T2-1 all 5 pass. The fifth, that ring-confirmed finders still rank first, passes either way and guards the penalty.

## 0.2.0, review fold-ins (D-1058)

- **Checker F-1 (D-043).** `FinderFloodStaysBounded` keeps Arun's 10 s limit (D-037) next to the count checks, so a slowdown under 60 s still fails a test; only the 40 MP Thorough flood keeps the 60 s backstop.
- **Checker N-1.** `ApiReferenceTests` now keys each `docs/api` page by the full type name it documents (its `# Name` heading and the namespace in its first line), not by file name, and reports a duplicate instead of throwing, so two public types sharing a name in different namespaces can't collide.
- **Auditor-2 N-1.** `FinderDetector.BytesPerComponent` is 441: the T2-1 `claimed` flags (1 byte per component) are now part of the plan.
- **Held-out photos, measured once for the record (D-1058; not used for tuning).** Full photo benchmark on the T1 tree (reads identical to 0.1.0) and on T2: held-out 57.1 % → 58.6 % of 273 targets (zxing-cpp 65.9 %); 3 photos read 4 more targets, none fewer; no condition lower; wrong reads 0 and 0. Tuning half: 2 photos read 2 more, none fewer. No change was made after seeing these numbers.

## 0.2.0, T3 (Data Matrix encode): clean-room exposure, work paused (D-1064)

**What happened (28 Dec 2026).** Starting T3, I ran two web searches for public descriptions of Data Matrix ECC200 (symbol-size tables and the module placement). The search tool's result snippets, which it prints without a page being opened, included implementation code from sources on the 0.2.0 banned list: a docs.rs listing of Data Matrix placement code (functions named `utah` and `corner1`, with their module offsets), and TCPDF's `datamatrix.php` source, one listing on sources.debian.org. I did not open any of those pages, but I read the snippets. The `utah`/`corner` snippet is the module-placement routine itself.

**What I did.** No Data Matrix code was written before or after. All Data Matrix work is paused. The exposure is reported to the coordinator for a decision (a fresh author for Data Matrix placement, or another remedy). Nothing from the snippets is used anywhere. Searches from here on are limited to named domains with prose descriptions (for example `allowed_domains`), never open web searches on implementation topics.

**What is not affected.** The QR reader work (T2) uses no Data Matrix material and continues.

## 0.2.0, T2 continued: full-resolution refinement (tuning photos and synthetic images only)

**Diagnosis of the five tuning targets that read when cropped but not in the full photo** (black-box outlines from zxing-cpp; our pipeline run at the target):
- **A24 (large QR):** a triple forms at the target and is tried, but fails.
- **B16 (Micro QR):** its finder is found and tried, but fails.
- **C11:** only 2 of its 3 finders are found on the reduced copy (about 1.7 px per module there).
- **C18:** nothing is found on the reduced copy.
- **C05:** its triple ranks 11th of 2,314 on page C.

The crops read because a crop under 4 MP is searched at full resolution, while a photo over 4 MP is searched on a reduced copy. Each finder's centre and module size then come from a copy two or three times smaller, and the attempt samples the full image from them.

**Rule 5 line (written before the change), T2-3: refine finders at full resolution before an attempt.** B-42/B-45: when detection ran on a reduced copy (scale > 1), each finder an attempt is about to use (the three of a QR triple, or a Micro QR finder) is re-measured in the full image: finder detection runs on a window of about eight estimated modules around it, and the nearest full-resolution finder (within 1.5 estimated modules, module size within 1.5×) replaces the estimate. If none is found, the estimate stays. Refinement runs only for candidates actually attempted, so its cost is bounded by L-4 and the rejection cap; each window's threshold is planned against L-11. Images at or under 4 MP (scale 1) are unchanged.

**T2-3 measured.**
- **(a) Replace each estimate with its full-resolution re-measure before the first attempt:** tuning 170 → 168 (gained B16 and C05, lost A05, B01, C08 and C02). Where the reduced copy's estimate was good, the re-measure (blurrier at full size, or a weaker core-led match) was worse. Not kept.
- **(b) Second try only:** 171, but B01 was lost. Refinement overwrote the shared candidate list, so B01's Micro QR attempt started from a finder already refined for a failed QR triple. Not kept.
- **(c) Second try from a separate cache (kept):** every first attempt uses the reduced copy's estimates, and the cached re-measures are used only on a second try after a failure. Tuning photos 170 → 172 (B16 and C05), none lost; camera corpus unchanged (all its images are under 4 MP, so refinement never runs); wrong reads 0. The memory plan counts the cache (450 bytes per component).

**T2-3 tests first.** `FullResolutionRetryTests`: Micro QR M4 at 3.5 px, Micro QR M2 at 5 px and QR v2 at 2.5 px per module, blur 0.45 module, noise, in a 3,000 × 2,000 image (detection on a 2× reduced copy), at four placements each. With the T2 reader all three cases fail (0/4, 2/4 and 2/4 of the placements in the sweep); with T2-3 all pass. The sweep behind it (three codes, five module sizes, two blurs, three angles, four placements) showed gains only, no losses.

**Held-out photos after T2-3, measured once for the record (not used for tuning).** Held-out 58.6 % → 60.1 % of 273 targets (zxing-cpp 65.9 %): 4 photos read 5 more targets and 1 photo (`SC_L2_0_crumpled_P1`, page C) reads 1 fewer; wrong reads 0. Tuning half: 2 photos read 2 more, none fewer (72.0 %). Photo reading time about 3 % longer. The held-out loss is reported, not investigated: looking into it would be tuning on the held-out half.

## 0.2.0, t2d: retries after every first attempt (Checker F-1 on t2c, D-1071)

**Finding (Checker D-1069), reproduced here.** On the Checker's synthetic `sheet-C-crumple-blur` (8.7 MP; made from our sheet C with its generator, seeded), at Thorough with the default 64 attempts, t2b reads C18 and t2c doesn't; with 96 attempts both do (Normal reads C18 in both at every budget). Cause: a T2-3 retry runs straight after its failed first attempt and spends the shared attempt and rejection budget before later candidates get their first attempt. (The Checker's `budget-probe-output.txt` in its evidence zip holds only "dotnet: command not found" for both runs; the table above is from my own run of the same image.)

**Rule 5 line (written before the change), T2-3 revised.** B-45, L-4: a failed first attempt in an image detected on a reduced copy is recorded (its finder estimates and its pass's threshold) instead of retried at once. After every first attempt of the read, all passes, both polarities and all tiles, the recorded retries run in order on the budget that is left, each skipped if a symbol already read covers it or `MaxResults` is reached. So every candidate gets its first attempt within the same budget as before T2-3, and retries can't take a first attempt's place. Full-resolution re-measurements are cached per finder estimate. The retry list holds at most one entry per failed first attempt, so it is bounded by L-4 and the rejection cap. `ReadStats` counts the retries run.

**t2d tests first.** `RetryBudgetTests` uses the Checker's `sheet-C-crumple-blur` as a fixture (pixels identical, recompressed losslessly to 759 KB; provenance in its folder's README). On t2c: the Thorough read misses C18 and the retries test fails (t2c doesn't count retries); Normal passes either way and guards. On t2d all three pass, and the T2-3 tests (`FullResolutionRetryTests`) still pass.

**t2d measured.**
- **The Checker's 35 synthetic sheets,** regenerated with its generator (`sheet-C-crumple-blur` byte-identical to its file), at Normal and Thorough. Against t2b: 0 codes lost, 5 gained, wrong reads 0 and 0. t2c was 1 lost, 4 gained.
- **Camera corpus:** unchanged (QR 3,654, Micro QR 990, wrong 0).
- **Tuning photos:** 171. That's t2b's 170 plus B16, none fewer than t2b. It's one below t2c: C05 on `SC_L1_0_crumpled_P1` was read by t2c's immediate retry, and its retry now waits until every first attempt is done, when the dense page C has used the budget. That is the intended order.
- **Held-out, measured once for the record (not used for tuning):** 165 of 273 (60.4 %), against t2b 160 and t2c 164, with no photo reading fewer than in either; t2c's lost held-out target is read again. Wrong reads 0.

## 0.2.0: shoot-2 sheets (D-1076, D-046)

**Sources.** None new. The sheets reuse this repo's own generator and encoder; the rename script reads the EXIF capture time with a small parser written from the public structure of a JPEG APP1 "Exif" segment and a TIFF IFD (byte order, IFD0, the Exif IFD pointer 0x8769, DateTimeOriginal 0x9003, SubSecTimeOriginal 0x9291), which the 0.1.0 JPEG reader work already covered. No barcode or image-codec source was read.

**What was built.** `tools/gen_photo_sheets.py --set=2` (new text for every code; same pages, versions, levels and module sizes; labels prefixed "S2"; the 160-shot list in capture order), `corpus/photo-sheets-2/` (sheets, manifest, shot list, `rename-shoot2.ps1`, README), and `S2_` support in `tools/bench_photos.py`.

**Checked.**
- Set 1 regenerates byte-identical (PDF, five PNGs, manifest). Set 2 regenerates byte-identical too.
- Set 2 has the same 61 ids, formats, versions, levels and module sizes as set 1, and no code text in common with set 1.
- The shot list has 160 unique names, P1 84 and P2 76, matching the plan's tables.
- The rename script, under pwsh on 160 synthetic JPEGs (camera numbers out of capture order, pairs sharing a second, both EXIF byte orders): 0 out of order, copies byte-identical, originals kept. It copies nothing, and says why, for a wrong count, a non-JPEG, a photo without a capture time, a missing folder, or a non-empty `photos` folder.
- The benchmark scores three set-2 sheet renders named `S2_...` as held out, with page C's structured-append message assembled; it refuses a folder mixing the shoots. All 200 shoot-1 names parse exactly as before, and the set-1 manifest loads identically.
- No reader change. The gate is as for t2d.

## 0.2.0: rectangular rendering (D-1099, D-051) and test rows (D-052)

**Sources.** None new: the change is to this repo's own renderer code, found by Auditor-2's review of the Data Matrix API shape (S-1).

**Failing first.** `RectangularMatrixTests` (13 cases) was written against an internal matrix-based entry with the old square layout still in place: all 13 failed. With width and height kept apart in `RenderLayout`, all 32 Rendering tests pass.

**Unchanged output.** QR and Micro QR symbols rendered to SVG and PNG at module sizes 1 and 3 by the c1 build and by this build are byte-identical (16 files). The raster path is exercised by every decoder suite.

**D-052.** The eight repeated rows were found from xUnit's duplicate-ID warnings in Arun's 0.1.0 run; with the fix no duplicate warning remains.

## 0.2.0 T2-4: Micro QR second looks (D-053)

**Sources.** None new. The finder geometry (a 7 × 7 pattern: 3 × 3 core, light ring, dark ring) and the ray method are this reader's own from 0.1.0 (TRACE §13); the change is how the ring edge and the axes are measured on one second look.

**Diagnosis (tuning photos only).** B03, B08 and B13 at 45° in harsh light fail even when cropped, where zxing-cpp reads them at every scale. A scratch diagnostic (not shipped) showed:
- the finder is found;
- `Locate` returns no placement: the downward and upward rays came back NaN, because on the squashed axis (modules about 8 px against 15 px) the ring edge sits nearer than the search's start at 2.75 × 11.9 px;
- with the edge found, the four-way ray sum still preferred 45° on a finder squashed to about half with blur-rounded corners.

**What was tried, and measured on the camera corpus and the 96 tuning photos:**
- **The new edge walk and smoothing for every finder:** +2 net on camera, but 14 camera images lost. Not kept.
- **An immediate fallback when the first look gives no placement:** 997 on camera, but tuning B11 and B12 lost, through budget spent on junk finders before real codes' first attempts. Not kept.
- **Deferred second looks** for every failed Micro QR finder, after every first attempt and retry (as D-045), with the minimum-sum axes. Then the second axis taken as a local minimum, because at squash 0.5 the smallest sum in the 60°–120° range sits at the range's edge. Kept.

**Failing first.** `MicroSecondLookTests`: 5 squashed (0.5–0.6), keystoned, blurred, low-contrast M2 scenes, rotated 0°, 15°, −20° and 90°, plus a stats check. All 6 failed on c2. zxing-cpp reads the scenes.

**Measured (kept version):**
- **Camera:** Micro QR 990 → 1,002 (blur +2, light +5, noise +5), 0 lost; QR 3,654 unchanged; wrong 0.
- **Tuning photos:** 171 → 174 (B03, B08, B13), none lost.
- **Held-out, measured once and not tuned on:** 165 → 171 of 273 (62.6 %), no photo reading fewer, wrong 0.
- **Fuzz and misdecode at 5×:** 46/46.

## 0.2.0 T2-5: timing walks under strong perspective (D-054)

**Sources.** None new. The timing patterns (row 6 and column 6 alternating between the finders, n − 14 one-module runs) and the least-squares homography are this reader's own from 0.1.0 (TRACE §15, B-48 (2)); the finder's run structure from its centre (core, light ring, dark ring, separator) is the published finder description already used for detection.

**Diagnosis (tuning photos only).** zxing-cpp's corner positions (black box) gave crops of A03, A16, A22, A24 and D02; ours failed on each crop. A scratch diagnostic (not shipped) showed, for A22 and A24:
- the right triple is found and the version estimate is right (v10, v20);
- neither timing count succeeded: the walk started light, in the separator, because the offset was 3 × the average module size while the near finder's modules are 1.4 times the far ones;
- the cheap gate scored 0.33–0.59 at the right version through the finder-centre basis, and 1.00 through a homography from the true corners, so the map, not the sampling, was wrong.

On the full A24 photo the column walk also broke on a one-sample fleck at the last module (87 runs, an invalid size); the speck rule fixes that.

**Not touched here.** A16 (one finder heavily defocused and not detected), A03 (walks count v3 correctly; decoding still fails), D02 (v40, the row walk breaks on damage) and page C remain for later.

**Failing first.** `PerspectiveTimingTests`: QR v10-M and v20-H placed on the two photo quads (geometry only, scaled 0.35 and 0.5, turned 0–3 quarter turns, blur 0–2, noise 3): all 11 cases failed on c3; a probe over 48 such scenes went from 26 to 47 read, none lost. The speck test failed with the speck rule disabled. Walk refusal and outer-ring position tests added.

**Measured:**
- **Camera:** QR 3,654 → 3,670 (perspective 430 → 445, light 504 → 505), 16 images gained, 0 lost; Micro QR 1,002 unchanged; wrong 0.
- **Tuning photos:** 174 → 176 (A22, A24), none lost.
- **Held-out, measured once and not tuned on:** 171 → 173 of 273 (63.4 %; A09 and A22 at 30°), no photo reading fewer, wrong 0.
- **Fuzz and misdecode at 5×:** 46/46; long misdecode run 39/39.

## 0.2.0 T2-6 and T2-7: lenient finder confirmation and squashed timing runs (D-055, D-056)

**Sources.** None new. The finder's run structure (1 : 1 : 3 : 1 : 1) and the timing pattern are the descriptions already used (TRACE §10, §15); a line parallel to the centre line within the core crosses the same rings.

**Diagnosis (tuning photos only; scratch diagnostics, not shipped).**
- **A16.** On a crop, the near-side finder had a whole ring (area 2,775 px) and core (581 px), ratio 0.21 and centred, but the run test failed. At full resolution a one-pixel fleck split the core run (12 then 1 light then 1 dark). At the reduced detection scale (1/2 and 1/3) the bottom of the outer ring was broken by glare exactly on the centre column, so the vertical run went light for 16 px into the data. Lines 0.6–1.0 module to the side pass, and the finder is then found at every scale.
  - On the full photo, all three of A16's finders are now found and grouped correctly (v25). But neither timing walk counts: the defocus spreads the timing modules into runs of 1.5–3 modules. The basis gate stays at 0.47–0.53. **A16 is not read by c5.**
- **A03.** The right triple is found. The column walk counts v3; the row walk alternates cleanly (17 runs) but its runs measure 1.1–1.8 finder modules, because the symbol is squashed to about 0.65 and the finders' module size comes from their area. With D-056 both walks count v3 and the timing-tracked map scores 1.00, but decoding still fails. **A03 is not read by c5**; the decode step is next.
- **D02** (v40): not reached in c5. The row walk breaks on damage (c4 TRACE); unchanged.

**First version, rejected.** Letting a lenient confirmation claim its core, so it replaced the core-led candidate there, lost camera image qr-noise-5-063: same three candidates, but the ring-confirmed centre and size differed from the core-led ones and the one attempt was rejected. The deferred form keeps every strict and core-led find unchanged.

**Failing first.**
- `LenientFinderTests`: a QR v2 with one finder damaged by a gap in the outer ring on its centre column or row, a fleck in the core crossing the centre row, or a gap and a fleck together. All 8 damaged cases (read, and detector finds-and-ranks) failed on c4; the whole-finder guard passes on both.
- `SquashedTimingTests`: a v3 timing pattern with modules 12 × 4 and 10 × 4 failed on c4's walk; 4 × 12 and the joined-run refusal pass on both.

**Measured:**
- **Camera:** QR 3,670 → 3,706 (noise 271 → 302, light 505 → 509, perspective 445 → 446), 36 images gained, 0 lost; Micro QR 1,002 → 1,009 (noise 77 → 84), 0 lost; wrong 0.
- **Tuning photos:** 176 → 178 (C11 in SC_L2_45, C18 in SC_L3_0_crumpled), none lost; zxing-cpp also reads 178 of the 239.
- **Held-out, measured once and not tuned on:** 173 → 177 of 273 (64.8 %; zxing-cpp 65.9 %), wrong 0.
  - Gains in A09, A17, SC_L1_0 and SC_L3_45 (two in SC_L3_45). (Corrected in c6: the c5 text also listed SC_L2_45 and SC_L3_0_crumpled, which are tuning photos; the held-out total of 177 was right.)
  - **One held-out code is lost: A14 in A14_L1_45_far_P2.** Under the held-out rule I have not looked at why. Reported to the coordinator.
- **Fuzz and misdecode at 5×:** 46/46; long misdecode run 39/39.

## 0.2.0 T2-8: the timing-corrected map (D-058)

**Sources.** None new: the timing patterns (TRACE §15), the alignment pattern position (TRACE §14) and the homography (B-48 (2)) are already this reader's. The correction is linear interpolation of measured residuals.

**Diagnosis (tuning photo A03; notes in `claude/barcodes-0.2.0-a03-findings-2026-12-28.md`).**
- The format information read exactly (Q, mask 3) from every grid.
- Compared with the same text encoded by our own encoder, the grids had 73–118 wrong modules out of 841.
- The anchored map's corners matched the black-box corners to about 2 px, but it fitted the timing patterns at only 0.38. The timing-tracked map drifted 2 modules at the far corner.
- Module-mean decisions on three maps (scratch only): tracked 119–128 wrong, anchored 117–127, timing-corrected **9–11**.

**First version, rejected.** Always putting the corrected map first lost camera image qr-scale-0-041. Requiring a timing fit at least 0.1 better than the anchored map loses nothing.

**Failing first.** `TimingCorrectedMapTests`: a v5-Q code wrapped round a cylinder of radius 0.6 × its width (module 6 and 9 px; axis 0°, 30° and 90°; each without blur and with blur 1.5). All 6 cases failed on c5. A probe over 96 such scenes went from 85 to 96 read, none lost. The exactness test (finder centres, alignment, every walked module) and the length refusal are controls.

**Measured:**
- **Camera:** QR 3,706 and Micro QR 1,009, the same images as c5; wrong 0.
- **Tuning photos:** 178 → 180 (A03; C04 in SC_L1_0_crumpled), none lost.
- **Held-out, measured once and not tuned on:** 177 → 178 of 273 (65.2 %; zxing-cpp 65.9 %; the gain is in SC_L2_0_crumpled), no photo fewer than c5, wrong 0. The A14 loss against c4 still stands (D-057, ruling open).
- **Fuzz and misdecode at 5×:** 46/46; long misdecode run 39/39.

## 0.2.0 T2-9: affine fallback at the timing gates (D-059)

**Sources.** None new.

**Which misses to work on.** zxing-cpp (black box) was run over the 4,480 camera-corpus QR images:
- it reads 3,285; c6 reads 3,706;
- only 13 images are read by zxing-cpp and not by c6: light 11, noise 1, perspective 1;
- every other c6 miss is missed by zxing-cpp too.

So the camera-corpus work here targets those 13.

**Diagnosis (camera corpus, synthetic).**
- **qr-light-6-000** (v1, a hard shadow edge across the code): the three finder centres were right to a pixel against the black-box corners.
  - The affine map fitted the timing patterns at 1.00; the basis, with its fourth point from the finder edges, at 0.50. Its far corner was 21 px off.
  - Through the black-box corners the fit is also 1.00.
- **The lost image in the first version (qr-noise-4-057, v15):** with the basis replaced by the affine map, the alignment search started from it and found a point whose anchored map fitted 0.99 instead of 1.00, and the decode failed. The kept rule never replaces the basis; it only rescues versions that were skipped.

**D02 (v40, tuning photo), not changed.**
- The right triple is found, and its finders are correct against the black-box corners.
- The column walk alternates well except one blurred spot (a 2.7-module run).
- The row walk starts clean but meets runs of 4–6 modules after about 20 modules: the 1,050 px timing line bends away from the straight line between the two finders' rings.
- A walk anchored piecewise on the alignment patterns that sit on row 6 and column 6 (v40 has five on each) is the likely fix; it is planned, not written.

**Failing first.** `EdgeCornerFallbackTests` (in the conformance project, which holds the corpus generator) reads 9 of the gained camera cases: light 5/11, 6/0, 6/49, 7/18; noise 3/8, 3/27, 4/3, 4/18; scale 0/29. All 9 fail on c6. Probes with synthetic hard shadows, uneven light and vignette in the decoder tests read the same on c6 and c7 (109 of 160), so the corpus cases are the failing-first evidence.

**Measured:**
- **Camera:** QR 3,706 → 3,737 (light 509 → 514, noise 302 → 327, scale 559 → 560), 31 gained, 0 lost; Micro QR 1,009, same images; wrong 0.
- **zxing-cpp-only images:** 13 → 8 (light 5/21, 5/35, 6/11, 6/14, 6/24, 6/40, 6/41; perspective 5/48). c7 now reads 460 camera images that zxing-cpp misses.
- **Tuning photos:** 180, the same codes.
- **Held-out, measured once and not tuned on:** 178 → 179 of 273 (65.6 %; zxing-cpp 65.9 %; the gain is in SC_L2_0_crumpled), no photo fewer than c6, wrong 0.
- **Fuzz and misdecode at 5×:** 46/46; long misdecode run 39/39.

## 0.2.0 T2-10: two-finder inference (D-060)

**Sources.** None new: three finders at three corners of a square symbol is the published structure already used by grouping (B-43).

**Diagnosis (camera corpus, synthetic).** Of the 8 images zxing-cpp reads and c7 did not, the first detection pass found only two finders in 6 (light 5/21, 6/11, 6/14, 6/24, 6/40 and 5/35; in 5/35 and 6/41 a later pass grouped a triple that failed). In qr-light-6-040 (v1) the image shows the third finder sitting exactly on a hard shadow edge. c8 reads 5 of the 8 (light 5/21, 5/35, 6/11, 6/14, 6/24); 6/40, 6/41 and perspective 5/48 remain.

**Design choices.**
- Run last, like the second looks, so it uses only budget nothing else needs.
- Placements are ordinary attempts, so the timing walks and gates reject wrong ones as for any triple.
- Bounded by the best 4 unused finders per pass, one try per pair across passes, and at most 24 placements per read.
  - Without the 24 cap and with 6 finders, the gains were the same (38).
  - The damaged-codes fuzz test took 45 s with or without the cap, so the cost is per placement, not in their number.

**Failing first.** `PairInferenceTests`: QR v1, 2, 3, 5, 7 and 10 with one finder (top-left, top-right or bottom-left in turn) painted out, turned 0° to 50°. All 6 fail on c7. The whole-symbol control checks that no inference runs when a triple reads.

**Measured:**
- **Camera:** QR 3,737 → 3,775 (light 514 → 533, noise 327 → 346), 38 gained, 0 lost; Micro QR 1,009, same images; wrong 0.
- **zxing-cpp-only images:** 8 → 3 (light 6/40 and 6/41, perspective 5/48). c8 reads 493 that zxing-cpp misses.
- **Tuning photos:** 180, the same codes.
- **Held-out, measured once and not tuned on:** 179 → 180 of 273 (65.9 %, level with zxing-cpp; the gain is D02 in D02_L2_0_near_P2), no photo fewer than c7, wrong 0.
- **Fuzz and misdecode at 5×:** 46/46 (57 s, was 35 s); long misdecode run 39/39.
- **Cost:** camera-corpus run 61.5 s → 63.9 s.

## 0.2.0 T2-11: one-walk rescue and shadow split (D-067, D-068)

**Sources.** Nothing new. The homography least-squares fit, the timing walks and the timing check are the reader's own (B-44, D-054). Otsu's threshold is the published method already used for the global pass (Otsu 1979; B-41). That a symbol's quiet zone is light is the published structure.

**Diagnosis (camera corpus, synthetic; tuning photos only for checks).**
- **perspective 5/48 (v20).** The row walk counted 97 modules. The column walk found 77 runs with merged ones near the far finder (2.8 px modules), so it failed, and nudging its ends by up to 0.6 modules did not help. With one walk, the basis map fitted the timing at 0.54, below the cheap gate.
- **light 6/40 (v1) and 6/41 (v2).** The three-finder map fits the timing patterns at 1.00, but a hard shadow edge crosses the symbol. Comparing the sampled grid with the symbol encoded from the corpus text:
  - for 6/40, 25 modules were wrong by block threshold and 3 by neighbourhood;
  - for 6/41, 43 and 13;
  - every wrong module was a light one in the shadow, next to the edge.
  - With the edge split off, both had 0 wrong.

**Design choices.**
- **One-walk rescue (D-067):**
  - It only rescues versions the cheap gate turns away. A first version used it as the tracked map whenever one walk counted, and lost A15 in A15_L1_45_far_P2 (tuning), because the search fits only the timing lines.
  - It must meet the full timing check, not just the cheap gate.
- **Shadow split (D-068):**
  - It runs last, so a code read before is read exactly as before.
  - The edge is found from the sharpest rise and fall, not from the split that best separates two levels, because the latter cut through the middle of a light gradient on 6/40.
  - Each edge is judged against its own brighter side, not the brightest sample of the ring. The brightest-sample version missed 6/40 when the map moved by a third of a pixel.
- **Tried and dropped:** one Otsu threshold for the whole symbol (91 wrong on 6/40); finer block thresholds (6/40 reads with 4-px blocks, 6/41 never below 8 wrong); nudged walk ends.

**Failing first.**
- `OneWalkAndShadowTests` (Conformance, camera corpus): perspective 5/9, 5/48, 6/11, 6/33, 7/18 and 7/42; light 6/41, 7/1, 7/5, 7/20 and 7/50; noise 4/19. **All 12 fail on c8** and pass here.
- `ShadowSidesTests` (Decoders): a hard shadow is found and splits the modules along its line; even light and a smooth 55 % gradient give no edge. These test a new internal method, so they do not compile on c8.

**Measured:**
- **Camera QR:** 3,775 → 3,812, 37 gained, 0 lost; wrong 0.
  - Perspective 446 → 471.
  - Light 533 → 544.
  - Noise 346 → 347.
  - Micro QR 1,009.
- **zxing-cpp-only images:** 3 → 1 (light 6/40).
- **Tuning photos:** 180, the same codes.
- **Held-out, measured once and not tuned on:** 180 of 273 (65.9 %). All 200 photos read the same codes as c8. Wrong 0.
- **Fuzz and misdecode at 5×:** 46/46. Long misdecode run 39/39. Imaging mutation at 5×: 9/9.
- **Cost:**
  - The camera QR run took 71.6 s and 63.9 s on c8, and 63.2 s and 62.5 s here (two runs each, alternating).
  - 40 photos took 11.8 s and 11.6 s on c8, and 11.5 s and 11.5 s here.
  - The damaged-codes fuzz test took 14 s on c8 and 16 s here.

## 0.2.0 T2-12: shadow split with the map moved (D-069)

**Sources.** None new.

**Diagnosis (camera corpus, synthetic).** light 6/40 (v1, 4-px modules) was the last image zxing-cpp reads and c9 did not.
- The shadow split reads it on the map from the finder centres (0 wrong modules).
- The reader's two maps were 0.3–0.6 px off at the far corner.
- Moving that map by up to half a pixel changed the count of wrong modules from 0 to 5, all of them next to the shadow edge.
- v1-L corrects 2 errors with the misdecode reserve (B-47a).

**Design choices.**
- Only up to v6, where the map rests on the finder centres and at most one alignment pattern.
- Only the best map, and only when it shows a shadow edge. 8 moves of 0.2 module (u, v and both diagonals), after every other grid.
- Tried and dropped: the shadow split on the locally shifted map (`ShiftedModuleMap`), which did not read 6/40.

**Failing first.** `OneWalkAndShadowTests.ReadsASmallSymbolAcrossAHardShadowEdgeWithTheMapMoved`: light 6/1, 6/40 and 7/40. All 3 fail on c9 and pass here.

**Measured:**
- **Camera QR:** 3,812 → 3,815, 3 gained, 0 lost; Micro QR 1,009; wrong 0.
- **zxing-cpp-only images:** 1 → 0. We read 530 images that zxing-cpp misses.
- **Tuning photos:** 180, the same codes.
- **Held-out, measured once and not tuned on:** 180 of 273 (65.9 %). All 200 photos read the same codes as c9. Wrong 0.
- **Fuzz and misdecode at 5×:** 46/46. Long misdecode run 39/39.
- **Cost:**
  - The camera QR run took 72.1 s and 64.5 s on c9, and 69.6 s and 62.7 s here.
  - 40 photos took 12.4 s and 12.1 s on c9, and 11.7 s and 12.1 s here.
  - The damaged-codes fuzz test took 12 s.

## 0.2.0 final cut (D-070)

**Sources.** None new. The Data Matrix files were not opened by the cutter: unpacked, hashed (`datamatrix-files.sha256`, all 182 intact), built and tested only.

**Union.** c10 (`799aabc2`) plus the Data Matrix zip `1d963be8…` (D-1186) gives `8d2ef05d`: 174 added and 8 modified against c10, no file in common with c10's 48. The 8 modified files are the shared ones the hand-off lists. The earlier zip `093997a8…` gave `a1600fb0` (reproduced by Auditor-2, D-1179); the new one differs only in `07-0.2.0-datamatrix.md`, `CLEANROOM.md` and `TEST-PLAN.md`, which now record Arun's decisions, so the union differs in those three files and nothing else. On c7 the new zip gives `1cf5f255`, as its hand-off states.

**Release changes**, all to the cutter's own or shared hand-written files:
- `Directory.Build.props`: version 0.2.0;
- CHANGELOG `[0.2.0]`, with the Data Matrix section as the hand-off wrote it;
- DECISIONS D-061 to D-066 (Arun, D-1182; the Data Matrix author's record cites the same decisions as D-1183) and D-070;
- README, the Encoders and Rendering csproj descriptions, `SOURCES.md`, `docs/README.md`;
- the new `08-0.2.0-benchmark.md`;
- the page-C fix in `corpus/photo-sheets-2/README.md`.

No reader or encoder code changed after the union.

**Final measurement, once, on this tree:**
- **Camera:** QR 3,815 of 4,480, Micro QR 1,009 of 1,280. Every image the same as c10 (QR) and c8 (Micro QR). Wrong 0.
- **Photos (shoot 1):** held-out 180 of 273 (65.9 %) and tuning 180 of 239. Every one of the 200 photos the same as c10. Wrong 0.
- **zxing-cpp 3.2.2:** reads no QR camera image that we miss, and 15 Micro QR images.

**A14 (D-066):** accepted on record. Looked into after the shoot-2 seal, by `A14-FOLLOWUP-PLAN-barcodes-0.2.0.md`.

