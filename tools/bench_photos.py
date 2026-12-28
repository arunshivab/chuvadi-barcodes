#!/usr/bin/env python3
"""The real-photo benchmark (T5; Rule 5 §5 "Reader real photos", Q-19; owner T5a review A1-1).

    python3 tools/bench_photos.py split PHOTO_DIR corpus/photo-split.tsv
    python3 tools/bench_photos.py run PHOTO_DIR WORKDIR REPORT.md

split: assigns each photo to "tuning" or "heldout" once, before anyone looks at the photos or at
any result, and writes the file list. The rule is blind to content:
  - each photo's stratum is (target group, light, phone), read from its file name
    (corpus/photo-sheets/README.md section 3); target groups are A, B, C18, page C, D01/D02;
  - within a stratum, photos are taken in the order of the SHA-256 of their file name, and each
    goes to whichever half has fewer so far, held-out on a tie (so held-out is never the smaller).
The split file is committed and never regenerated: a photo that arrives later is appended with
the same rule, and an existing assignment never changes.

run: scores our reader, ZXing.Net and zxing-cpp on every photo and reports per condition, for the
held-out half (the Q-19 judgement) and the tuning half separately. Targets come from the file name
and corpus/photo-sheets/manifest.tsv; a page-C photo targets its 14 single codes and the assembled
structured-append message. A result whose bytes match no expected text is a wrong read.
"""
import hashlib
import os
import subprocess
import sys
import time
from collections import defaultdict

import zxingcpp
from PIL import Image

SHEETS = os.path.join(os.path.dirname(__file__), "..", "corpus", "photo-sheets", "manifest.tsv")
# Shoot 2 (0.2.0, D-1076): photos named "S2_..." show sheet set 2, and the whole shoot is the
# held-out set (sealed by SEAL-shoot2.sha256 before anyone looked at it).
SHEETS_2 = os.path.join(os.path.dirname(__file__), "..", "corpus", "photo-sheets-2", "manifest.tsv")
PAGE_C_SINGLES = [f"C{i:02d}" for i in range(1, 13)] + ["C17", "C18"]


def manifest(sheet_set: int = 1) -> dict:
    out = {}
    with open(SHEETS_2 if sheet_set == 2 else SHEETS, encoding="utf-8") as f:
        for line in f:
            if not line.startswith("#"):
                fields = line.rstrip("\n").split("\t")
                out[fields[0]] = {"format": fields[1], "text": fields[6]}
    return out


def describe(name: str) -> dict:
    """Target, light, angle, distance, extra and phone from a file name (shot list section 3)."""
    stem = os.path.splitext(name)[0]
    parts = stem.split("_")
    sheet_set = 1
    if parts[0] == "S2":
        sheet_set, parts = 2, parts[1:]
    info = {"target": parts[0], "light": "", "angle": "", "distance": "", "extra": "", "phone": "", "set": sheet_set}
    for p in parts[1:]:
        if p in ("L1", "L2", "L3"):
            info["light"] = p
        elif p in ("P1", "P2"):
            info["phone"] = p
        elif p.isdigit():
            info["angle"] = p
        elif p in ("near", "far"):
            info["distance"] = p
        else:
            info["extra"] = p
    t = info["target"]
    info["group"] = "page C" if t == "SC" else "C18" if t == "C18" else t[0] if t[0] in "AB" else t
    return info


def split(photo_dir: str, out_path: str) -> None:
    existing = {}
    if os.path.exists(out_path):
        with open(out_path, encoding="utf-8") as f:
            for line in f:
                if not line.startswith("#"):
                    name, part = line.rstrip("\n").split("\t")[:2]
                    existing[name] = part
    photos = sorted(n for n in os.listdir(photo_dir) if n.lower().endswith((".jpg", ".jpeg")))
    strata = defaultdict(list)
    for n in photos:
        d = describe(n)
        strata[(d["group"], d["light"], d["phone"])].append(n)
    assigned = dict(existing)
    for members in strata.values():
        new = sorted((n for n in members if n not in existing), key=lambda n: hashlib.sha256(n.encode("utf-8")).hexdigest())
        heldout = sum(1 for n in members if existing.get(n) == "heldout")
        tuning = sum(1 for n in members if existing.get(n) == "tuning")
        for n in new:
            # Whichever side has fewer; ties go to held-out, so it is never the smaller half.
            part = "tuning" if tuning < heldout else "heldout"
            assigned[n] = part
            tuning += part == "tuning"
            heldout += part == "heldout"
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write("# file\tsplit\t(rule: tools/bench_photos.py split; never regenerated)\n")
        for n in sorted(assigned):
            f.write(f"{n}\t{assigned[n]}\n")
    print(f"{len(assigned)} photos: {sum(v == 'tuning' for v in assigned.values())} tuning, {sum(v == 'heldout' for v in assigned.values())} held out")


def zxingcpp_version() -> str:
    try:
        from importlib.metadata import version
        return version("zxing-cpp")
    except Exception:  # noqa: BLE001 - the version is only reported
        return "(version unknown)"


def run(photo_dir: str, work: str, report: str) -> None:
    os.makedirs(work, exist_ok=True)
    splits = {}
    shoot2 = sorted(n for n in os.listdir(photo_dir) if n.startswith("S2_") and n.lower().endswith(".jpg"))
    if shoot2:
        # Shoot 2: every photo is held out, and its targets are sheet set 2's (D-1076).
        if any(n.lower().endswith(".jpg") and not n.startswith("S2_") for n in os.listdir(photo_dir)):
            raise SystemExit("shoot-2 photos (S2_) and shoot-1 photos are in the same folder; keep them apart")
        sheets = manifest(2)
        splits = {n: "heldout" for n in shoot2}
    else:
        sheets = manifest()
        split_path = os.path.join(os.path.dirname(__file__), "..", "corpus", "photo-split.tsv")
        with open(split_path, encoding="utf-8") as f:
            for line in f:
                if not line.startswith("#"):
                    name, part = line.rstrip("\n").split("\t")[:2]
                    splits[name] = part

    rows = []
    for name in sorted(splits):
        d = describe(name)
        if d["target"] == "SC":
            ids, message = PAGE_C_SINGLES, sheets["C00"]["text"]
        elif d["target"] in sheets:
            ids, message = [d["target"]], ""
        else:
            print(f"skipped (unknown target): {name}")
            continue
        targets = [sheets[c]["text"] for c in ids]
        # ZXing.Net reads QR only, so its rate is over QR targets. The structured-append message is
        # reported apart: neither oracle assembles messages, so it isn't in the comparison.
        qr_targets = sum(1 for c in ids if sheets[c]["format"] == "qr")
        rows.append((name, d, targets, message, qr_targets))

    known = [v["text"] for v in sheets.values()]
    with open(os.path.join(work, "photos-known.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(known) + "\n")
    known_bytes = [bytes.fromhex(t) for t in known]

    with open(os.path.join(work, "photos-manifest.tsv"), "w", encoding="utf-8", newline="\n") as f:
        f.write("# file\texpected_hex\tmessage_hex\n")
        for name, _, targets, message, _ in rows:
            f.write(f"{os.path.join(os.path.abspath(photo_dir), name)}\t{','.join(targets)}\t{message}\n")

    subprocess.run(["dotnet", "test", "tests/Chuvadi.Barcodes.Conformance.Tests", "-c", "Release", "--filter", "FullyQualifiedName~PhotoBenchmark"],
                   env=dict(os.environ, CHUVADI_PHOTO_DIR=os.path.abspath(work)), check=True, stdout=subprocess.DEVNULL)
    dotnet = {}
    with open(os.path.join(work, "photos-dotnet.tsv"), encoding="utf-8") as f:
        for line in f:
            if not line.startswith("#"):
                fields = line.rstrip("\n").split("\t")
                dotnet[os.path.basename(fields[0])] = fields[1:]

    cells = defaultdict(lambda: {"targets": 0, "qr_targets": 0, "ours": 0, "net": 0, "cpp": 0, "photos": 0})
    wrong = {"ours": 0, "cpp": 0}
    other = {"ours": 0, "cpp": 0}
    errors = defaultdict(int)
    assembled_count = [0, 0]  # photos with a structured-append set, of which assembled by ours
    for name, d, targets, message, qr_targets in rows:
        error, ours, ours_wrong, assembled, net, _, _, ours_other = dotnet[name]
        img = Image.open(os.path.join(photo_dir, name)).convert("L")
        start = time.perf_counter()
        found = zxingcpp.read_barcodes(img, formats=zxingcpp.BarcodeFormat.QRCode | zxingcpp.BarcodeFormat.MicroQRCode, try_denoise=True)
        expected = [bytes.fromhex(t) for t in targets]
        cpp = len({r.bytes for r in found if r.bytes in expected})
        # Not this photo's target: another code on the sheets (or a piece of one, a structured-append
        # part) is a neighbour in frame; bytes matching no code on any sheet are a wrong read (D-982).
        for r in found:
            if r.bytes not in expected:
                if any(r.bytes in k for k in known_bytes):
                    other["cpp"] += 1
                else:
                    wrong["cpp"] += 1
        wrong["ours"] += int(ours_wrong)
        other["ours"] += int(ours_other)
        if error:
            errors[error] += 1
        total_targets = len(targets)
        ours_total = int(ours)
        if message:
            assembled_count[0] += 1
            assembled_count[1] += int(assembled)
        family = "Micro QR" if sheets.get(d["target"], {}).get("format") == "microqr" else "QR" if d["target"] != "SC" else "mixed (page C)"
        keys = ["all", f"family {family}", f"light {d['light']}", f"angle {d['angle'] or '-'}", f"distance {d['distance'] or '-'}", f"phone {d['phone']}", f"group {d['group']}"]
        if d["extra"]:
            keys.append(f"extra {d['extra']}")
        for k in keys:
            c = cells[(splits[name], k)]
            c["photos"] += 1
            c["targets"] += total_targets
            c["qr_targets"] += qr_targets
            c["ours"] += ours_total
            c["net"] += int(net)
            c["cpp"] += cpp

    def pct(c, k):
        total = c["qr_targets"] if k == "net" else c["targets"]
        return f"{100 * c[k] / total:.1f}" if total else "-"

    lines = ["# Real-photo benchmark", "",
             "Generated by `tools/bench_photos.py`. Targets per photo come from the file name and the sheet manifest (single codes; the structured-append message is reported apart). "
             "Oracles: ZXing.Net 0.16.11 (TryHarder, QR only), zxing-cpp " + zxingcpp_version() + " (defaults plus try_denoise). "
             "**Q-19 is judged on the held-out half only** (owner T5a A1-1); the tuning half is shown for reference.", ""]
    for part in ("heldout", "tuning"):
        lines += [f"## {'Held-out half (the Q-19 judgement)' if part == 'heldout' else 'Tuning half'}", "",
                  "| Condition | Photos | Targets | Ours % | ZXing.Net % (QR targets) | zxing-cpp % |", "|---|---|---|---|---|---|"]
        for key in sorted({k for (p, k) in cells if p == part}, key=lambda k: (k != "all", k)):
            c = cells[(part, key)]
            lines.append(f"| {key} | {c['photos']} | {c['targets']} | {pct(c, 'ours')} | {pct(c, 'net')} | {pct(c, 'cpp')} |")
        lines.append("")
    lines += ["## Wrong reads and file errors", "",
              f"- Wrong reads (bytes matching no code on any sheet): ours {wrong['ours']}, zxing-cpp {wrong['cpp']}.",
              f"- Other sheet codes read (neighbours in frame, not the photo's target; not errors): ours {other['ours']}, zxing-cpp {other['cpp']}.",
              f"- Structured-append message (page C, 4 parts) assembled by ours, complete and exact: {assembled_count[1]} of {assembled_count[0]} photos (not compared: neither oracle assembles messages).",
              "- Files our JPEG reader refused (Rule 5 B-70, B-70a; C-7): " + (", ".join(f"{k}: {v}" for k, v in sorted(errors.items())) or "none") + ".", ""]
    with open(report, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print("\n".join(lines))


if __name__ == "__main__":
    if sys.argv[1] == "split":
        split(sys.argv[2], sys.argv[3])
    else:
        run(sys.argv[2], sys.argv[3], sys.argv[4])
