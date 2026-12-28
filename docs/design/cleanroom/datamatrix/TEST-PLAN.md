# Test plan and fixtures list: Data Matrix encoder, Chuvadi.Barcodes 0.2.0

Status: parts 1 to 6 written and passing (D-1159). Not in 0.2.0: 144×144 and part 7, structured append, for want of a source; part 8, DMRE, by Arun's final decision. Of the Zint sets, `dm-digits` exists. The end-of-data rules are built (D-1149), so the text, mixed and byte sets can now be made; they are not made yet.
Items marked **[source]** wait for the source decision (B-1). Items marked **[lean]** follow a coordinator lean that Arun can still correct.

## 1. Where expected values come from

A test may take its expected value from only one of these:

| Kind | Meaning |
|---|---|
| Spec | A clause, table or worked example in the approved source, cited in the test |
| Shape | The API shape, or a D-numbered decision |
| Maths | A property that can be checked without barcode knowledge, for example that a polynomial is zero at its roots |
| Oracle | A black-box tool's result, used to accept or fail. An outside decoder may also close a gap the approved sources leave, by the procedure in SOURCE-LIST.md (D-1098) |

## 2. Rule for fixtures: the author works blind

1. A script runs Zint and writes the fixtures. The author does not open the matrices.
2. A failing comparison prints only the fixture name, both sizes and the number of differing modules. It does not print positions or the expected matrix. This is stricter than the QR tests, whose `MatrixText.Diff` lists positions.
3. On a mismatch, the author rechecks the cited source. If the source doesn't settle it, the question goes to the coordinator. The code is never adjusted until a fixture passes.
4. A difference is accepted only if it is listed in `known-differences.txt` with a reason, the size is the same or smaller, and an outside decoder returns exactly the input. `dm-digits` can have no such entries.

## 3. Tests by build part

Each part's tests are written first and run red. The red run and the green run are both recorded in `CLEANROOM.md`.

### Part 1: public types, sizes, option validation

| ID | Test | Expected from |
|---|---|---|
| T1-01 | `DataMatrixSize.All` holds every approved size once: 24 squares and 6 rectangles | Spec [source] |
| T1-02 | `All` is in data-capacity order, with squares first on a tie | Shape [lean A-6] |
| T1-03 | Data and correction codewords for every size | Spec [source] |
| T1-04 | For every size, the mapping area holds data plus correction codewords, and any modules left over match the source | Maths + Spec [source] |
| T1-05 | A size not in `All` can be constructed, but the encoder rejects it with `ArgumentException` | Shape |
| T1-06 | `Size` with `MaxSize` is rejected | Shape |
| T1-07 | Undefined enum values are rejected, one case per enum | QR convention |
| T1-08 | `AimApplicationIndicator`: `"00"`, `"99"`, `"A"`, `"z"` accepted; null, empty, `"1"`, `"123"`, `"AB"`, `"é"` rejected; any value without `Aim` rejected | Shape |
| T1-09 | `FeatureNotAllowed`: macro + FNC1 [lean A-4], macro + reader programming, reader programming + FNC1 | Shape |
| T1-10 | `CharacterSet` other than `Auto` is rejected for bytes and segments | Shape |
| T1-11 | `DataMatrixFnc1Mode`, `DataMatrixSize` and `DataMatrixStructuredAppendInfo` are in the Core assembly | [lean A-3] |
| T1-12 | `DataMatrixStructuredAppendInfo`: `Index` 0 to `Count` − 1 [lean A-2]; file IDs 1 and 254 accepted, 0 and 255 rejected | Shape |
| T1-13 | `BarcodeFormats` and `BarcodeFormats.Default` are unchanged | Shape |

### Part 2: Reed–Solomon

| ID | Test | Expected from |
|---|---|---|
| T2-01 | Every non-zero field element has an inverse; log and antilog agree for all 255 | Maths |
| T2-02 | Each block's polynomial is zero at every generator root, for every correction length in the size table. The test evaluates it with its own bitwise multiplication, not the encoder's tables | Maths, parameters from Spec [source] |
| T2-03 | The source's worked example, if it has one | Spec [source] |
| T2-04 | Interleaving: every codeword lands in exactly one block, for every multi-block size | Maths |
| T2-05 | 144×144: block of the first correction codeword | Spec [source, S-1] |
| T2-06 | QR's Reed–Solomon results are unchanged | Existing suite |

### Part 3: module placement and patterns

| ID | Test | Expected from |
|---|---|---|
| T3-01 | For every size, each mapping module is assigned once; each codeword has exactly 8 modules, bits 1 to 8 once each | Maths |
| T3-02 | Leftover modules hold the source's fixed pattern | Spec [source] |
| T3-03 | Finder and timing modules for every region of every size | Spec [source] |
| T3-04 | The source's placement diagrams, transcribed as test data | Spec [source] |
| T3-05 | `Matrix` is `Rows` × `Columns`, with rectangles not transposed; `QuietZoneModules` is 1 | Shape |

### Part 4: codeword writer

| ID | Test | Expected from |
|---|---|---|
| T4-01 | Every ASCII value 0–127, every digit pair 00–99, every value 128–255 | Spec [source] |
| T4-02 | C40 and Text: every value 0–255 | Spec [source] |
| T4-03 | X12 and EDIFACT: every allowed character; every other character is rejected | Spec [source] |
| T4-04 | Base 256: both sides of each length-field boundary; the randomising step at the first and last positions | Spec [source] |
| T4-05 | ECI: both sides of each range boundary, plus 0 and 999999 | Spec [source] |
| T4-06 | FNC1 in first and second position; macro 05 and 06; reader programming; order when combined with an ECI | Spec [source] |
| T4-07 | Padding: none, one and many pad codewords | Spec [source] |
| T4-08 | End of data: each of C40, Text, X12, EDIFACT with 0, 1, 2 and 3 codewords free, for each possible remainder. **Done** in `DataMatrixEndingTests` | Spec (DM-2, DM-3) and Oracle (G-17, G-18) |

### Part 5: `Encode(segments)`

| ID | Test | Expected from |
|---|---|---|
| T5-01 | Factories validate content, copy their bytes, and reject null and empty input | QR convention |
| T5-02 | Segments are kept in order and not re-segmented | Shape |
| T5-03 | With `WriteInAscii`, leftover characters go in ASCII, and the payload bytes are exactly the input. **Done** | Arun, 28 Dec (D-1183) |
| T5-04 | By default leftovers are refused, naming the caller's segment, unless the symbol ends exactly there. **Done** | Arun, 28 Dec (D-1183) |
| T5-05 | The case where no split point exists (see N-2) | [source, S-3] |
| T5-06 | A null segment is an `ArgumentException` naming its index; too much data is `DataTooLong` | QR convention |

### Part 6: optimiser, text and bytes

| ID | Test | Expected from |
|---|---|---|
| T6-01 | For every string up to length 4 over seven characters chosen to touch every encodation, the codeword count and the tie-break equal a separate search of every split. **Done** | Maths |
| T6-02 | The same for 1,500 seeded strings of length 5–16, where the longer encodations start to win; count only for 60 of length 20–89. **Done** | Maths |
| T6-03 | The same input gives the same matrix 100 times and across threads | Shape |
| T6-04 | `Auto`, `Latin1`, `Utf8`: ECI written or not; first unencodable index reported; lone surrogates rejected with their index | Shape |
| T6-05 | Data integrity: NUL, U+FFFD, leading, trailing and double spaces, CR/LF, composed and decomposed accents all come back byte for byte | Shape |
| T6-06 | All 256 byte values, and seeded random bytes, come back exactly | Shape |
| T6-07 | `Shape`: square, rectangle, any (tie goes to the square). Extended: not built, as part 8 | Shape |
| T6-08 | `MaxSize` and `Size` honoured at capacity, and `DataTooLong` one codeword over | Shape |
| T6-09 | 50 million characters are rejected before any work; a cancelled token stops the call | QR convention |
| T6-10 | Empty text and empty bytes behave as in the QR encoder | QR convention |
| T6-11 | GS1: separators carried as given (see N-3) | Shape + Spec [source] |

### Part 7: structured append

| ID | Test | Expected from |
|---|---|---|
| T7-01 | Sets of 2 and 16: index, count and file IDs in each symbol | Spec [source] |
| T7-02 | All symbols share one size; the joined payload equals the input | Shape |
| T7-03 | No UTF-8 character is split across symbols | QR convention: `QrStructuredAppendWriter` splits between whole characters |
| T7-04 | File ID: given values kept; derived values stable and 1–254; only one given is rejected [Q-3] | Shape |
| T7-05 | `Count` of 1 or 17, a message too short for `Count`, and data too long for 16 symbols | QR convention |
| T7-06 | ECI written in every symbol, as the QR encoder does | [lean S-4, source] |

### Part 8: DMRE

**Not built (D-1149, final).** Every mention of DMRE in this plan is inactive.

### Part 9: outside tools

| ID | Test |
|---|---|
| T9-01 | Module-for-module comparison with the Zint fixtures (section 4) |
| T9-02 | zxing-cpp round trip: every size in every encodation that fits it, up to 180 for the 30 standard sizes |
| T9-03 | zxing-cpp round trip: ECI, GS1, AIM, macro and structured append, checking the reported properties too |
| T9-04 | ZXing.Net round trip in-process, for the cases it reads |
| T9-06 | Of all divisions of each rectangle's codewords into data and check, only the table's reads (G-14). The whole search is committed as a script and a result file. **Done** |
| T9-05 | The three renderers accept the symbol, rectangles included |

T9-02 and T9-03 follow the QR pattern: a committed TSV with matrix hashes, which the tests check against the current encoder. That needs Data Matrix support in the example CLI's `encode-batch`.

## 4. Fixtures list

Tool: Zint 2.13.0, the version the QR fixtures use. Folder: `tests/Chuvadi.Barcodes.Encoders.Tests/Fixtures/Zint/`. The script finds capacities and size numbers by asking Zint, so none are written into it.

| Set | Files | Contents | Zint options beyond `-b` and `-d` | Must match exactly? |
|---|---|---|---|---|
| `dm-digits` (**done**, 116: 144×144 left out until S-1) | 120 | Even-length digits at each of 30 sizes: full, one pad, half full, one pair over (refused) | `--vers` | Yes, no exceptions. All 116 match |
| `dm-144` | 3 | The three accepted 144×144 cases again, without `--dmiso144` | `--vers` | Decided by S-1's source, not by which one passes |
| `dm-text` | 60 | Upper case, lower case, X12-type and EDIFACT-type text, 15 lengths each | `--square` | Or listed difference |
| `dm-mixed` | 120 | Seeded random mixed text | `--square` | Or listed difference |
| `dm-bytes` | 24 | Seeded binary, 12 lengths × 2 | `--binary --square` | Or listed difference |
| `dm-eci` | 10 | ECI numbers across the range boundaries | `--eci` | Or listed difference |
| `dm-gs1` | 16 | 8 element strings, with each separator form | `--gs1`, with and without `--gssep` | Only the separator form chosen in N-3 |
| `dm-sa` | 14 | Sets of 2, 3 and 9 with fixed file IDs | `--structapp` | Yes, once the ID mapping is known from Zint's manual |
| `dm-init` | 2 | Reader programming | `--init` | Or listed difference |
| **Total** | **369** | | | |
| `dm-dmre` | 4 per size | As `dm-digits`, for each DMRE size | `--dmre --vers` | Yes, no exceptions |

Digits are the strict set because, as I understand the encodations, an even-length digit string has only one shortest encoding. A mismatch there means a real fault in the size table, correction, placement or padding. This will be confirmed from the source.

**Not covered by Zint's documented options:** AIM (FNC1 second), macros, and forcing one encodation. Those rely on Spec tests and decoders.
**Pending the revised API shape (D-1096 S-1 to S-8):** tests that depend on it will be updated when it arrives.
**Not yet known:** whether zxing-cpp and ZXing.Net read DMRE. This will be found by running them.

## 5. Full gate

Build with 0 warnings; all suites; `dotnet format --verify-no-changes`; `tools/check_style.py`; API docs regenerated with no difference; pack plus `tools/check_packages.py`; NativeAOT and WASM smoke builds, as in CI. Existing QR results must not change.

## 6. New questions found while planning

- **N-1.** Where the A-5 report lives. The shape has no place for it. *Closed: no report; the caller chooses (D-1159).*
- **N-2.** A C40 or Text leftover can be longer than two characters.
- **N-3.** Which GS1 separator is written.

Details and leans are in the reply that came with this file.
