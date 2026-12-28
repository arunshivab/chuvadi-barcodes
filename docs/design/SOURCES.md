# Sources — Chuvadi.Barcodes 0.1.0 (clean room)

Every source the clean-room author used. Descriptions only: no implementation source code
was read (brief §1, D-427, D-429). Per-item use is recorded in
[`cleanroom/TRACE.md`](cleanroom/TRACE.md).

Status: T1 checkpoint, 2026-11-27. Grows with each tier.

## QR Code and Micro QR (descriptions)

| ID | Source | Read | Used for |
|---|---|---|---|
| S-QR-1 | Wikipedia, "QR code", https://en.wikipedia.org/wiki/QR_code | 2026-11-27 | Symbol size 4V+17, mode indicators, character-count lengths, ECI/FNC1/structured-append header fields, format-information outline |
| S-QR-2 | Thonky, QR Code Tutorial, "Data Masking", https://www.thonky.com/qr-code-tutorial/data-masking (prose only) | 2026-11-27 | Four penalty rules as described; rule-3 ambiguity |
| S-QR-3 | Thonky, "Kanji Mode Encoding", https://www.thonky.com/qr-code-tutorial/kanji-mode-encoding (prose only) | 2026-11-27 | Shift JIS ranges and 13-bit compaction |
| S-QR-4a | Thonky tables used as data (2026-11-27, HTML fetched with curl; only `<table>` cells parsed): "Error Correction Code Words and Block Information", "Alignment Pattern Locations", "Format and Version Information Tables", "Structure Final Message" (remainder bits, worked RS block) | 2026-11-27 | Block table, alignment centres; test vectors |
| S-QR-4 | Thonky, "Format and Version Information", https://www.thonky.com/qr-code-tutorial/format-version-information (prose only) | 2026-11-27 | Format/version BCH generators, format XOR mask, dark module |
| S-QR-5 | DENSO WAVE, "Micro QR Code", https://www.qrcode.com/en/codes/microqr.html | 2026-11-27 | One finder pattern; 2-module quiet zone vs 4 for QR |
| S-QR-6 | DENSO WAVE, iQR page (Korean), https://www.qrcode.com/ko/codes/iqr.html | 2026-11-27 | QR/Micro QR feature table: structured append 16 (QR only), GS1 (QR only), mirror and reflectance reversal, margins 4 / 2 |
| S-QR-7 | DENSO WAVE, "QR Code Standardization", https://www.qrcode.com/en/about/standards.html | 2026-11-27 | Up to 16 symbols in structured append; patent waiver for standard QR |
| S-QR-8 | Accusoft, "Micro QR Description", https://help.accusoft.com/BarcodeXpress/v13.6/BxNet/micro-qr.html | 2026-11-27 | Micro QR capacity per version/level; modes per version |
| S-QR-9 | LEADTOOLS, Micro QR page, https://www.leadtools.com/sdk/barcode/2d-microqr.htm | 2026-11-27 (search snippet) | Micro QR data bits per version/level (20/40/32/84/68/128/…) |
| S-QR-10 | Scandit, Micro QR page, https://www.scandit.com/products/barcode-scanning/symbologies/micro-qr-code/ | 2026-11-27 (search snippet) | M1 detection only; Q only on M4 |

## ECI and GS1

| ID | Source | Read | Used for |
|---|---|---|---|
| S-ECI-1 | Wikipedia, "Extended Channel Interpretation", https://en.wikipedia.org/wiki/Extended_Channel_Interpretation | 2026-11-27 (full page) | ECI assignment table 0–35, 170, 899; Latin-1 default |
| S-GS1-1 | GS1, GSCN 16-477 "FNC1 vs GS", https://www.gs1.org/docs/barcodes/GSCN_16_477_FNC1.pdf | 2026-11-27 (search snippet) | GS1 QR separator is GS or '%' |
| S-GS1-2 | GS1, GSCN 15-306, https://www.gs1.org/docs/barcodes/GSCN_15-306_GSCN_ProcessingDataFromGS1Symbology.pdf | 2026-11-27 (search snippet) | Separator transmitted as GS (ASCII 29) |
| S-GS1-3 | IDAutomation, "GS1 QR-Code with FNC1", https://www.barcodefaq.com/2d/qr-code/aim-gs1-fnc1/ | 2026-11-27 (search snippet) | '%' in alphanumeric mode, GS in byte mode; first vs second position |

## Error correction (descriptions)

| ID | Source | Read | Used for |
|---|---|---|---|
| S-EC-1 | Comcomponent, "QR Code Error Correction and Validating the Value", https://comcomponent.com/en/blog/qr-decoded-value-validation/ | 2026-11-27 (search snippet) | Version 1-M: p = 2 misdecode protection codewords |
| S-EC-2 | LinkUTM, "QR Code Error Correction", https://linkutm.com/glossary/qr-code-error-correction | 2026-11-27 (search snippet) | Version 1 correctable codewords L/M/Q/H = 2/4/6/8 with 7/10/13/17 EC codewords |

## Images

| ID | Source | Read | Used for |
|---|---|---|---|
| S-PNG-1 | W3C, PNG Specification (Third Edition), REC 24 June 2025, https://www.w3.org/TR/png-3/ | 2026-11-27 | Chunk list, ordering, CRC, unknown chunks, tRNS, Adam7, APNG default image, 16-bit reduction, error handling (§13) |
| S-PNG-2 | PngSuite 2017jul19 (Willem van Schaik) and its licence file `PngSuite.LICENSE`: "Permission to use, copy, modify and distribute these images for any purpose and without fee is hereby granted. (c) Willem van Schaik, 1996, 2011" | 2026-11-27 (archive and licence file) | Test images (committed under `tests/Chuvadi.Barcodes.Imaging.Tests/Fixtures/PngSuite`) |
| S-JPG-1 | ITU-T T.81 (09/92) — copy hosted by W3C, https://www.w3.org/Graphics/JPEG/itu-t81.pdf (allowed, D-431 Q-2) | 2026-11-27 (full text: Annexes A, B, C, F.1–F.2, G.1–G.2) | JPEG decoding |
| S-DEF-1 | P. Deutsch, RFC 1951 "DEFLATE Compressed Data Format Specification", 1996, https://www.rfc-editor.org/rfc/rfc1951 | format known; not re-read in this session (decompression itself is the BCL's `ZLibStream`) | The 1032 : 1 bound in the too-short PNG check (T4, owner A1-1) |
| S-JPG-2 | ITU-T T.871 (05/11) JFIF, https://www.itu.int/rec/T-REC-T.871-201105-I (free) | 2026-11-27 (full text, clause 7) | YCbCr ↔ RGB equations |
| S-JPG-3 | Adobe Technical Note #5116, https://pdfa.org/norm-refs/5116.DCT_Filter.pdf | not readable (2026-11-27: HTTP 403) | APP14: replaced by oracle inference, TRACE U-17 |
| S-EXIF-1 | CIPA DC-008-2012 (Exif 2.3), https://www.cipa.jp/std/documents/e/DC-008-2012_E.pdf | 2026-11-27 (full text: §4.6.2 IFD structure, §4.6.4 Orientation) | IFD structure; Orientation tag 274, SHORT, 1–8 |

## Character sets

| ID | Source | Read | Used for |
|---|---|---|---|
| S-UNI-1 | Unicode Consortium mapping files, https://unicode.org/Public/MAPPINGS/ (ISO8859/8859-2…9, 11, 13, 15; VENDORS/MICSFT/WINDOWS/CP874, CP1250, CP1251, CP1252, CP1256; VENDORS/MICSFT/PC/CP437). Data files, Unicode terms of use (http://www.unicode.org/terms_of_use.html); copies committed under `tests/Chuvadi.Barcodes.Decoders.Tests/Fixtures/Unicode` | 2026-11-27 (downloaded) | Single-byte ECI tables; undefined bytes |
| S-ISO646-1 | Wikipedia, "ISO/IEC 646", https://en.wikipedia.org/wiki/ISO/IEC_646 | 2026-11-27 | Invariant set of 82 graphic characters, 12 national-variant positions |

## Reader (papers)

| ID | Source | Read | Used for |
|---|---|---|---|
| S-RD-1 | Karrach, Pivarčiová, Božek, "Identification of QR Code Perspective Distortion Based on Edge Directions and Edge Projections Analysis", J. Imaging 6(7):67, 2020 (open access), https://www.mdpi.com/2313-433X/6/7/67 | 2026-11-27 (abstract) | Detection survey; perspective estimation |
| S-RD-2 | Li et al., "A Correction Algorithm of QR Code on Cylindrical Surface", J. Phys. Conf. Ser. 1237 022006, 2019 (CC BY 3.0) | 2026-11-27 (abstract) | Curl / cylinder rectification |
| S-RD-3 | Lay, Wang, Wang, "Rectification of QR-code images using the parametric cylindrical surface model", ISNE 2015 | 2026-11-27 (abstract only; full text paywalled) | Cylinder model (abstract only) |
| S-RD-4 | N. Otsu, "A threshold selection method from gray-level histograms", IEEE Trans. Systems, Man, and Cybernetics SMC-9(1), 62–66, 1979 | criterion known; not re-read in this session | Global threshold |
| S-RD-5 | J. L. Massey, "Shift-register synthesis and BCH decoding", IEEE Trans. Information Theory IT-15(1), 122–127, 1969 | equations known; not re-read in this session | Error-locator synthesis |
| S-RD-6 | G. D. Forney, "On decoding BCH codes", IEEE Trans. Information Theory IT-11(4), 549–557, 1965 | equations known; not re-read in this session | Error values; erasures |
| S-RD-7 | J. Bernsen, "Dynamic thresholding of grey-level images", Proc. 8th International Conference on Pattern Recognition (ICPR), Paris, 27–31 Oct 1986, pp. 1251–1255. Bibliographic data and a prose description (threshold = mean of the local minimum and maximum; a contrast limit below which the local value isn't trusted) checked in the overview "Improvement of Image Binarization Methods Using Image Preprocessing with Local Entropy Filtering for Alphanumerical Character Recognition Purposes", Entropy 21(6) 562, 2019, §2 (https://pmc.ncbi.nlm.nih.gov/articles/PMC7515051/) | 2026-11-27: method known; the paper itself not read; the overview's prose read | `BlockThreshold`'s local mode (T5-3, R-11). Our composition differs: the extremes are taken over 3 × 3 blocks of 8 px (not a per-pixel window), the contrast limit is tuned (8, TRACE §14–15), and low-contrast blocks fall back to global Otsu (S-RD-4) |
| S-RD-8 | R. Hartley and A. Zisserman, *Multiple View Geometry in Computer Vision*, 2nd ed., Cambridge University Press, 2004, ch. 4 (estimating a 2D projective transformation from point correspondences) | method known; not re-read in this session | Least-squares homography from more than four points (TRACE §15, timing tracking) |
| S-RD-9 | R. C. Gonzalez and R. E. Woods, *Digital Image Processing*, 4th ed., Pearson, 2018, ch. 2 (image interpolation: bilinear) | method known; not re-read in this session | Sub-pixel (bilinear) sampling in Micro QR timing tracking (TRACE §15, T5-15) |

## Data Matrix (0.2.0)

Data Matrix: every source is in [`cleanroom/datamatrix/CLEANROOM.md`](cleanroom/datamatrix/CLEANROOM.md), part A2. It was written by a separate clean-room author (D-061).

## Oracles (run as black boxes only)

| Tool | Version | Where |
|---|---|---|
| Zint | 2.13.0 (Ubuntu package) | author sandbox; same version as the committed fixtures |
| zxing-cpp | Python wheel from pip (2026-11-27) | author sandbox |
| ZXing.Net | 0.16.11 (NuGet, scratch project outside the repo) | author sandbox |
| zbarimg | Ubuntu 24.04 package | author sandbox |
| djpeg / cjpeg | libjpeg-turbo-progs 2.1.5 | author sandbox; JPEG corpus and expectations (`tools/gen_jpeg_fixtures.py`) |
| Pillow | 12.3.0 | author sandbox; CMYK writer and reader |
| ImageMagick | 6.9.12-98 Q16 (`convert`) | author sandbox; YCCK writer, 3 MP sources |
| pypng | 0.20220715.0 (pip) | author sandbox; PngSuite expectations (`tools/gen_png_expectations.py`) |
