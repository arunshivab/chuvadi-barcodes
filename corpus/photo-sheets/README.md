# Photo corpus: test sheets and shot list (Chuvadi.Barcodes 0.1.0, T5)

The reader's ship bar (Rule 5 Q-19) is measured on real photos as well as synthetic images: our
read rate must be at least ZXing.Net's on every condition, and the gap to zxing-cpp is reported.
These sheets and this shot list make that photo set.

Every code holds **fictional text only**. `manifest.tsv` holds each code's exact text, so no
photo needs a hand-written expected file: the file name says which code it targets.

## 1. Print

- Print `sheets.pdf` (5 A4 portrait pages) on plain white A4 at **100 % / "Actual size"**, not "Fit to page". Every code, label and the scale bar keeps at least 10 mm clear of each paper edge, so nothing needs shrinking to fit.
- **Check the scale:** measure the scale bar at the bottom of any page, from the first tick to the last. It must be 100 mm ± 1 mm. If not, reprint at Actual size.
- A laser printer is best. An inkjet is fine if the black is solid.

## 2. Camera

- Use the normal photo mode at full resolution (about 12 MP), with no zoom, no filters and no portrait mode. HDR left at the phone's default is fine.
- **Two phones:** P1 is yours. P2 is any other phone in the family, older is better.
- **Lighting:**
  - **L1:** daylight or a bright room.
  - **L2:** dim, warm light, such as one lamp in the evening.
  - **L3:** harsh: phone flash on, or a desk lamp close enough to leave a bright patch on the paper.
- **Angle:** 0° is straight on. **30°** and **45°** are tilted away from the camera (roughly: the far edge of the code looks visibly shorter).
- **Distance:**
  - **near:** the code fills about a third of the frame's width.
  - **far:** the code is about a tenth of the frame's width.
- **Focus:** tap the code to focus. A slightly soft photo is fine and useful; a photo where you can't see the modules at all isn't.

## 3. File names

`<target>_<light>_<angle>_<distance>_<phone>.jpg`, for example `A07_L2_30_near_P1.jpg`.

- For a whole-page shot, the target is the page, with no distance: `SC_L1_0_P2.jpg`. Page C is the only whole-page target.
- The large codes D01 and D02 are single codes, named like any other: `D01_L2_30_near_P2.jpg`.
- For extras, add a word before the phone: `A03_L1_0_near_curl_P1.jpg`, `SC_L2_0_crumpled_P1.jpg`, `SC_L1_0_screen_P2.jpg`.
- Other codes appearing in the frame don't matter: only the target is scored. Any other code we read must still match the manifest exactly, or it counts as a wrong read.

## 4. Shot list: 200 photos

### QR codes A01–A24: 5 photos each, 120 in all

| Shot | Light | Angle | Distance | Phone | Extra |
|---|---|---|---|---|---|
| 1 | L1 | 0 | near | P1 | |
| 2 | L2 | 30 | near | P2 | |
| 3 | L3 | 0 | near | P1 | |
| 4 | L1 | 45 | far | P2 | |
| 5, A01–A08 | L1 | 0 | near | P1 | `curl`: page wrapped round a bottle or tin, code on the curve |
| 5, A09–A16 | L2 | 0 | far | P1 | |
| 5, A17–A24 | L3 | 30 | far | P2 | |

### Micro QR codes B01–B16 and C18: 50 in all

| Shot | Light | Angle | Distance | Phone |
|---|---|---|---|---|
| B01–B16, shot 1 | L1 | 0 | near | P1 |
| B01–B16, shot 2 | L2 | 30 | near | P2 |
| B01–B16, shot 3 | L3 | 45 | near | P1 |
| C18 (inverted), 2 shots | L1, then L2 | 0 | near | P1, then P2 |

### Several codes and large codes: 30 in all

| Target | Shots |
|---|---|
| Page C, whole page (12 small codes, the structured-append set C13–C16, inverted C17/C18) | 18: every light (L1, L2, L3) × every angle (0, 30, 45), once with P1 and once with P2 |
| D01 (v25) | 3: L1 0 near P1; L2 30 near P2; L3 0 near P1 |
| D02 (v40) | 3: L1 0 near P1; L2 0 near P2; L1 30 near P1 |
| Page C, crumpled and flattened again | 3: L1, L2, L3, all 0°, P1 |
| Page C shown on a computer screen (`sheet-C.png` at 100 %) | 3: 0°, 30°, 45°, L1, P2 |

## 5. Where the photos go

- The photos stay **out of the repository** (about 600 MB). Keep them in a folder outside the repository.
- Send them to the author chat as zip files of up to about 300 MB each.
- Only the benchmark results (per photo: which reader read the target, and any wrong read) are committed.
