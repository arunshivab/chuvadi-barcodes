# Photo corpus, shoot 2: sheets, shot list and seal (Chuvadi.Barcodes 0.2.0)

Shoot 2 is the **held-out photo set for 0.2.0** (D-046, D-1076). All 200 photos of shoot 1 are
tuning data once this set is sealed, so these photos are the only independent test of the 0.2.0
reader. They're judged **once**, at the end of 0.2.0, and nothing is tuned on them.

**In short:** 160 photos, two phones, about an hour. Same pages, layouts, versions,
error-correction levels and module sizes as shoot 1 (`corpus/photo-sheets`), but every code holds
new fictional text and every label starts with "S2". No code in this set has been tuned on.

This folder holds:
- `sheets.pdf`: the 5 A4 pages to print, and `sheet-*.png`, the same pages as images.
- `manifest.tsv`: each code's id, format, version, level, printed module size and text (UTF-8 hex).
- `shot-list.tsv`: all 160 shots in capture order, with the name each photo gets.
- `rename-shoot2.ps1`: names the photos from the shot list, in capture order.

Made by `python3 tools/gen_photo_sheets.py corpus/photo-sheets-2 --set=2`. Running it again gives
the same files byte for byte.

**Only QR Code and Micro QR Code are photographed now (part 1).** Data Matrix and 1D photos
(part 2) are shot later, with their own sheets and seal, once those readers are approved.

## 1. Before the shoot (10 minutes)

1. **Print `sheets.pdf`** on plain white A4 at **100 % / "Actual size"**, not "Fit to page".
   - Measure the scale bar on any page, first tick to last: it must be 100 mm ± 1 mm.
   - Laser is best. An inkjet is fine if the black is solid.
2. **Print page C (the fourth page) a second time.** Crumple it hard, then flatten it. That's the
   crumpled page.
3. **Phones.**
   - **P1** is yours. **P2** is the same second phone as in shoot 1, if it's available.
   - On both: normal photo mode, full resolution, no zoom, no filters, no portrait mode.
   - Photos must be **JPEG**. On a phone that saves HEIC, choose the "Most Compatible" camera
     format first. The rename script stops on anything that isn't a JPEG.
   - Clear the camera roll first, or note the first new photo, so you copy only this shoot.
4. **Lighting,** as in shoot 1:
   - **L1:** daylight or a bright room.
   - **L2:** dim, warm light, such as one lamp in the evening.
   - **L3:** harsh: flash on, or a desk lamp close enough to leave a bright patch.

## 2. Conventions

- **Angle:** **0** is straight on. **30** and **45** are tilted away from the camera; at 45 the far
  edge looks clearly shorter.
- **Distance:** **near** means the code fills about a third of the frame's width; **far**, about a
  tenth. A whole-page shot (target `SC`) has no distance: fit the page in the frame.
- **Focus:** tap the code to focus. The exception is **soft**: tap beside the code, so the code is
  slightly out of focus but its modules are still visible.
- **curl:** wrap the page round a bottle or tin, with the code on the curve.
- **crumpled:** the crumpled copy of page C.
- Other codes in the frame don't matter; only the target is scored.

## 3. The shoot (about 50 minutes)

Follow `shot-list.tsv` **from top to bottom**: all 84 P1 shots, then all 76 P2 shots. Each phone's
shots are grouped by light (L1, then L2, then L3), so you change the lighting only twice per
phone. Every row gives the sheet page, the target, light, angle, distance and any extra. Tick
them off as you go.

**Order matters:** the rename script names photos by their capture order. If a shot goes wrong,
delete it on the phone and retake it straight away, before the next row.

| | P1 | P2 | Total |
|---|---|---|---|
| QR A01–A24 (3 each) | 48 | 24 | 72 |
| Micro QR B01–B16 (3 each) | 16 | 32 | 48 |
| Page C, whole page (9 + 3 crumpled per phone) | 12 | 12 | 24 |
| D01, D02, curl, soft | 8 | 8 | 16 |
| **Total** | **84** | **76** | **160** |

## 4. After the shoot: copy, check, rename (10 minutes)

The photos live **outside the clone**, in `C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2`,
because the APPLYs run `git add -A`.

1. **Copy** each phone's new photos, unchanged, into
   `C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2\incoming-P1` and
   `C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2\incoming-P2`.
2. **Look only for unusable shots:** wrong target, a finger over the lens, no modules visible at
   all. This is the only time anyone looks at the photos before the judgement. Don't judge whether a
   code "looks readable".
3. **Run the rename script:**

   ```powershell
   powershell -ExecutionPolicy Bypass -File "C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes\corpus\photo-sheets-2\rename-shoot2.ps1"
   ```

   It sorts each phone's photos by the camera's capture time (EXIF) and copies them, under their
   shot-list names, into `...\chuvadi-barcodes-shoot2\photos`. The originals stay in `incoming`.
   It also writes `rename-map.tsv` (camera file → shot name) next to the folders.

   It copies nothing, and says why, if: P1 doesn't have exactly 84 photos or P2 exactly 76, a file
   isn't a JPEG, a photo has no capture time, or `photos` already holds files.

## 5. Seal: before anyone reads a single code (5 minutes)

The seal fixes the exact set: a photo added, removed or changed afterwards shows as a hash mismatch.

```powershell
cd "C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2\photos"
(Get-ChildItem -Filter *.jpg).Count
```

Check: **160**.

```powershell
cd "C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2\photos"
$lines = Get-ChildItem -Filter *.jpg | Sort-Object Name | ForEach-Object { "{0}  {1}" -f (Get-FileHash -Algorithm SHA256 $_.FullName).Hash.ToLowerInvariant(), $_.Name }
[System.IO.File]::WriteAllText("C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2\SEAL-shoot2.sha256", ($lines -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
Get-FileHash -Algorithm SHA256 "C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2\SEAL-shoot2.sha256"
```

Then:
1. Send `SEAL-shoot2.sha256` and its own hash (the last line's output) to the coordinator. The list
   only, no photos. The coordinator records both in `claude/SEAL-barcodes-0.2.0-shoot2.md`.
2. Zip the `photos` folder for safe keeping. The photos stay with Arun until the judgement.

## 6. The judgement (end of 0.2.0)

The shoot-2 zip comes by the usual zip route (D-913). Every file is checked against
`SEAL-shoot2.sha256` first; any mismatch stops the run. Then, once:

```
python3 tools/bench_photos.py run <folder of the 160 S2_ photos> <work folder> <report.md>
```

Photos named `S2_...` are scored against this folder's `manifest.tsv`, and all of them are held out.
The benchmark refuses a folder that mixes shoot-1 and shoot-2 photos.
