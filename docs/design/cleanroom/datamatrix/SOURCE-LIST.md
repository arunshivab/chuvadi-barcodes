# Proposed sources: Data Matrix encoder (for approval, D-1098 step 1)

**Status since this proposal:** DM-1, DM-6 to DM-10 and DM-12 were approved (D-1101); DM-7 and DM-10 were closed again (D-1106); DM-2 to DM-5, the free previews only, were allowed and read (D-1149); DM-11 is refused for good (D-1149). The text below is the proposal as sent.

**None of these pages has been read.** They were found by title in a web search. A script then downloaded each one and printed only counts: code tags, code-like lines, pages and how often a topic word appears. "Covers" below is therefore inferred from those counts, the title and the search extract, not from reading.

"No code" means the script found no code listing. It can't see code inside a picture. If I meet any code while reading, I will stop, close the page and tell you.

## A. Main sources

| ID | Page | Covers (inferred) | Code check |
|---|---|---|---|
| DM-1 | Wikipedia, "Data Matrix": https://en.wikipedia.org/wiki/Data_Matrix | Codeword values, text-mode tables, Base 256, field polynomial, some placement | No code. 15 one-line formatted strings, mostly digits |
| DM-2 | ISO/IEC 16022, newest edition, free preview (14 pages): https://cdn.standards.iteh.ai/samples/80926/31ac5afee7fe4af3b5e38be426efe3a9/ISO-IEC-PRF-16022.pdf | Encodation rules, C40, unlatch, padding, ECI, macros, structured append, interleaving near a mention of 144 | None found |
| DM-3 | ISO/IEC 16022:2006, free preview (19 pages): https://www.sis.se/api/document/preview/907850/ | The same for the 2006 edition, plus the field polynomial and randomising | None found |
| DM-4 | ISO/IEC 21471:2025 (DMRE), free preview (10 pages): https://cdn.standards.iteh.ai/samples/84783/2b8424b0fff84ea6a816d67c909a4901/ISO-IEC-21471.pdf | DMRE sizes, with a number table on page 10 | None found |
| DM-5 | ISO/IEC 21471:2020 (DMRE), free preview (15 pages): https://cdn.standards.iteh.ai/samples/70947/0f3aebf21ed34e51a6fe918c46516c4d/ISO-IEC-21471-2020.pdf | Encodation rules as they apply to DMRE | None found |
| DM-6 | GS1 DataMatrix Guideline 2.4.0 (62 pages): https://ref.gs1.org/guidelines/datamatrix/2.4.0/ | Standard size table, FNC1, GS1 separators | None found |
| DM-7 | AIDC Report 2020, European Data Capture (40 pages): https://e-d-c.info/images/edc/documents/AIDCReport-2020-r1014E.pdf | DMRE sizes, with a number table on page 11 | None found |
| DM-8 | Wikipedia, "Extended Channel Interpretation": https://en.wikipedia.org/wiki/Extended_Channel_Interpretation | ECI numbers (already a 0.1.0 source) | None found |

## B. Cross-check only: never the sole source for a rule

| ID | Page | Covers (inferred) | Code check |
|---|---|---|---|
| DM-9 | Free-Barcode, "DataMatrix Decoded (P10)": https://free-barcode.com/barcode/barcode-types-f/deep-dive-datamatrix-decoded-p10.asp | Interleaving, 144×144 blocks, placement. A software seller's article | None found |
| DM-10 | Barcoder, "DMRE": https://docs.barcoder.ai/docs/standards/dmre | DMRE size list. A software seller's page | None found |

## C. Only if the code check can be completed

| ID | Page | Why wanted | Problem |
|---|---|---|---|
| DM-11 | US patent 10318781 B2: https://patents.google.com/patent/US10318781B2/en | Its figure list includes codeword placement for 14×14 and for a general 10×10 symbol. Best lead for the placement gap | The site returned error 503 twice, so it is unchecked |
| DM-12 | GS1 change notice GSCN 16-477, "FNC1 vs GS": https://www.gs1.org/docs/barcodes/GSCN_16_477_FNC1.pdf | Settles N-3. 0.1.0 cited it from a search extract | The site refuses my script (403), so it is unchecked |

## D. Rejected

| Page | Reason |
|---|---|
| Wikipedia, "Finite field arithmetic" | Contains C and D code |
| Wikipedia, "Reed–Solomon error correction" | Contains a 10-line algorithm listing |
| JpGraph, TEC-IT and Zint manuals | Documentation of barcode implementations |
| ISO/IEC 16022:2000 preview; iTeh's 2006 preview; German Wikipedia; GSCN 26-081 | Older, shorter copies of the above, or little on encoding |

## Decision needed on DM-2 to DM-5

These are official free extracts, but they are ISO text. D-023 says "no ISO text" for 0.1.0, and Arun chose "free public descriptions". They need a clear yes or no.

- **Yes:** the encodation rules get an authoritative, citable source. ISO text enters the project's sources, though only facts are taken and no wording is copied.
- **No:** D-023 stays intact. The encodation and end-of-data rules then rest mostly on Wikipedia, and more has to be settled by decoder tests.

My lean is yes.

## Gaps I expect to remain

| Gap | Why | Plan |
|---|---|---|
| Placement at the corners | Previews usually stop before the annexes | DM-11 if cleared, then decoder tests |
| 144×144 interleaving | Mentioned, perhaps not settled | DM-2 and DM-9, then decoder tests |
| End of data for C40, Text, X12, EDIFACT | May be only partly in the previews | Decoder tests |

## How decoder tests will close a gap

1. The candidate rule is written in CLEANROOM.md **before** any decoder runs.
2. Decoders only. Zint's encoder output is not used to settle a rule.
3. **A plain successful read is not proof.** Error correction can hide a wrong rule. So the test also damages as many codewords as the symbol should be able to repair. The symbol still reads only if it had no hidden errors to start with.
4. ZXing.Net and zxing-cpp share a family history, so their agreement isn't independent. I propose adding `dmtxread` (Ubuntu package `dmtx-utils`) as an unrelated third decoder, run as a black box.
5. If decoders disagree, I stop and bring it to you.
