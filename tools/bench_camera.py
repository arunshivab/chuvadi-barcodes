#!/usr/bin/env python3
"""The synthetic camera benchmark (T5; Rule 5 §5 and Q-19).

Runs our reader, ZXing.Net (QR only) and zxing-cpp (QR and Micro QR) as black boxes on the same
5,760 images and reports read rates per family, condition and severity level. A read counts only
if a result holds exactly the expected text; any other result is a wrong read.

    python3 tools/bench_camera.py WORKDIR REPORT.md

WORKDIR gets the images (about 1.5 GB) and the raw result files; REPORT.md gets the tables. The
oracles run at their strongest documented settings: ZXing.Net with TryHarder, zxing-cpp with its
default rotate, downscale and invert passes plus try_denoise.
"""
import os
import statistics
import subprocess
import sys
import time
from collections import defaultdict

import zxingcpp
from PIL import Image

JPEG_QUALITY = [95, 85, 75, 60, 50, 40, 30, 20]
CONDITIONS = ["rotation", "perspective", "blur", "noise", "scale", "light", "jpeg", "curl"]
LEVELS = {
    "rotation": "0–45°, 45–90°, … 315–360°",
    "perspective": "tilt 0, 6.4, 12.9, 19.3, 25.7, 32.1, 38.6, 45°",
    "blur": "σ 0.35, 0.35, 0.5, 0.75, 1.0, 1.25, 1.5, 1.75 modules",
    "noise": "σ 4, 9, 18, 27, 36, 45, 54, 63",
    "scale": "1.5, 2, 2.5, 3, 4, 6, 9, 12 px/module",
    "light": "gradient + vignette 0 … full; hard shadow from level 4",
    "jpeg": "quality 95, 85, 75, 60, 50, 40, 30, 20",
    "curl": "flat, cylinder radius 10, 8, 6, 5, 4, 3, 2 code widths",
}


def run_dotnet(test: str, env: dict) -> None:
    subprocess.run(
        ["dotnet", "test", "tests/Chuvadi.Barcodes.Conformance.Tests", "-c", "Release", "--filter", f"FullyQualifiedName~CameraBenchmark.{test}"],
        env=dict(os.environ, **env), check=True, stdout=subprocess.DEVNULL)


def main() -> None:
    work, report = os.path.abspath(sys.argv[1]), sys.argv[2]
    os.makedirs(work, exist_ok=True)
    if not os.path.exists(os.path.join(work, "manifest.tsv")):
        run_dotnet("WriteCorpus", {"CHUVADI_CORPUS_OUT": work})
        # JPEG condition: compress with Pillow and keep the decoded pixels, so every reader gets the same image.
        for row in rows(work):
            if row["condition"] == "jpeg":
                path = os.path.join(work, row["file"])
                jpg = path[:-4] + ".jpg"
                Image.open(path).save(jpg, quality=JPEG_QUALITY[int(row["level"])])
                Image.open(jpg).convert("L").save(path)

    zx_path = os.path.join(work, "zxing_cpp.tsv")
    if not os.path.exists(zx_path):
        with open(zx_path, "w", encoding="utf-8") as out:
            out.write("# file\tzxing_cpp\tzxing_cpp_ms\twrong\n")
            for row in rows(work):
                img = Image.open(os.path.join(work, row["file"]))
                fmt = zxingcpp.BarcodeFormat.QRCode if row["family"] == "qr" else zxingcpp.BarcodeFormat.MicroQRCode
                expected = bytes.fromhex(row["text_hex"])
                start = time.perf_counter()
                found = zxingcpp.read_barcodes(img, formats=fmt, try_denoise=True)
                ms = (time.perf_counter() - start) * 1000
                ok = any(r.bytes == expected for r in found)
                wrong = any(r.bytes != expected for r in found)
                out.write(f"{row['file']}\t{int(ok)}\t{ms:.1f}\t{int(wrong)}\n")

    if not os.path.exists(os.path.join(work, "dotnet.tsv")):
        run_dotnet("RunReaders", {"CHUVADI_BENCH_DIR": work})

    write_report(work, report)


def rows(work: str):
    with open(os.path.join(work, "manifest.tsv"), encoding="utf-8") as f:
        header = None
        for line in f:
            fields = line.rstrip("\n").split("\t")
            if line.startswith("#"):
                header = [h.strip("# ") for h in fields]
                header[-1] = "text_hex"
                continue
            yield dict(zip(header, fields))


def table(path: str) -> dict:
    out = {}
    with open(path, encoding="utf-8") as f:
        for line in f:
            if not line.startswith("#"):
                fields = line.rstrip("\n").split("\t")
                out[fields[0]] = fields[1:]
    return out


def write_report(work: str, report: str) -> None:
    dn = table(os.path.join(work, "dotnet.tsv"))
    zx = table(os.path.join(work, "zxing_cpp.tsv"))
    cells = defaultdict(lambda: {"n": 0, "ours": 0, "net": 0, "cpp": 0})
    wrong = {"ours": 0, "cpp": 0}
    times = {"ours": [], "net": [], "cpp": []}
    for row in rows(work):
        f = row["file"]
        ours, ours_ms, net, net_ms, wrong_ours = dn[f]
        cpp, cpp_ms, wrong_cpp = zx[f]
        for key in [(row["family"], row["condition"], int(row["level"])), (row["family"], row["condition"], None), (row["family"], None, None)]:
            c = cells[key]
            c["n"] += 1
            c["ours"] += int(ours)
            c["net"] += int(net) if net != "-" else 0
            c["cpp"] += int(cpp)
        wrong["ours"] += int(wrong_ours)
        wrong["cpp"] += int(wrong_cpp)
        times["ours"].append(float(ours_ms))
        times["cpp"].append(float(cpp_ms))
        if net != "-":
            times["net"].append(float(net_ms))

    def pct(c, k):
        return f"{100 * c[k] / c['n']:.1f}"

    lines = ["# Synthetic camera benchmark", "",
             "Generated by `tools/bench_camera.py`. A read counts only when a result holds exactly the expected text.", ""]
    for family, title in (("qr", "QR Code (oracles: ZXing.Net, zxing-cpp)"), ("microqr", "Micro QR (oracle: zxing-cpp; ZXing.Net has no Micro QR)")):
        total = cells[(family, None, None)]
        lines += [f"## {title}", "", f"Images: {total['n']}. Overall: ours **{pct(total, 'ours')} %**"
                  + (f", ZXing.Net {pct(total, 'net')} %" if family == "qr" else "") + f", zxing-cpp {pct(total, 'cpp')} %.", ""]
        head = "| Condition | Levels | Ours | " + ("ZXing.Net | " if family == "qr" else "") + "zxing-cpp | Ours per level (0 → 7) | " + ("ZXing.Net per level | " if family == "qr" else "") + "zxing-cpp per level |"
        lines += [head, "|" + "---|" * (head.count("|") - 1)]
        for cond in CONDITIONS:
            c = cells[(family, cond, None)]
            per = lambda k: " ".join(str(round(100 * cells[(family, cond, lv)][k] / cells[(family, cond, lv)]["n"])) for lv in range(8))
            row = f"| {cond} | {LEVELS[cond]} | {pct(c, 'ours')} | " + (f"{pct(c, 'net')} | " if family == "qr" else "") + f"{pct(c, 'cpp')} | {per('ours')} | " + (f"{per('net')} | " if family == "qr" else "") + f"{per('cpp')} |"
            lines.append(row)
        lines.append("")
    lines += ["## Wrong reads and time", "",
              f"- Wrong reads (a result whose bytes differ from the expected text): ours {wrong['ours']}, zxing-cpp {wrong['cpp']}.",
              f"- Median time per image (this machine; ours and ZXing.Net in .NET, zxing-cpp through Python): ours {statistics.median(times['ours']):.1f} ms, ZXing.Net {statistics.median(times['net']):.1f} ms, zxing-cpp {statistics.median(times['cpp']):.1f} ms.", ""]
    with open(report, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print("\n".join(lines))


if __name__ == "__main__":
    main()
