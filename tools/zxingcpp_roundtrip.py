#!/usr/bin/env python3
"""Round-trip our encoder's output through zxing-cpp (black-box decoder, test oracle only).

ZXing.Net cannot read Micro QR or QR with FNC1 in second position (checked by running it), so
those round trips use zxing-cpp's Python wheel (`pip install zxing-cpp pillow`). The script:
  1. builds a case list (Micro QR fixture inputs, AIM and GS1 cases, a QR sample);
  2. encodes every case with examples/Chuvadi.Barcodes.Cli (encode-batch), getting PNGs and
     a SHA-256 of each matrix;
  3. decodes each PNG with zxing-cpp and compares the text with the input;
  4. writes tests/Chuvadi.Barcodes.Encoders.Tests/Oracles/zxingcpp-roundtrip.tsv.
The encoder tests re-encode every case and require the same matrix hash and ok = 1, so the
committed results always describe the current encoder. Re-run after any encoder change.
"""

import glob
import os
import subprocess
import sys
import tempfile

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
FIXTURES = os.path.join(ROOT, "tests", "Chuvadi.Barcodes.Encoders.Tests", "Fixtures", "Zint")
OUT = os.path.join(ROOT, "tests", "Chuvadi.Barcodes.Encoders.Tests", "Oracles", "zxingcpp-roundtrip.tsv")


def fixture_fields(path):
    fields = {}
    with open(path, encoding="utf-8") as f:
        for line in f:
            if line.startswith("matrix:"):
                break
            if ":" in line and not line.startswith("#"):
                key, value = line.split(":", 1)
                fields[key.strip()] = value.strip()
    return fields


def cases():
    rows = []
    for folder in ("microqr", "microqr-capacity", "microqr-mixed"):
        for path in sorted(glob.glob(os.path.join(FIXTURES, folder, "*.txt"))):
            f = fixture_fields(path)
            if f.get("expect") == "refused":
                continue
            level = "DetectionOnly" if f.get("version") == "1" else f["ecc"]
            charset = "ShiftJis" if f.get("charset") == "ShiftJis" else "Latin1"
            name = folder + "/" + os.path.basename(path)[:-4]
            rows.append((name.replace("/", "__"), "microqr", level, charset, "", f["data-hex"]))
    for indicator in ("00", "37", "99", "a", "Z"):
        rows.append((f"aim-{indicator}", "qr", "M", "Auto", f"aim:{indicator}", "PAYLOAD 123 abc".encode().hex()))
    for i, element in enumerate(["0109501101530003", "010950110153000317251231" + "10ABC123\x1d21XYZ%42"]):
        rows.append((f"gs1-{i}", "qr", "M", "Auto", "gs1", element.encode().hex()))
    for i, text in enumerate(["Hello, World", "தமிழ் உரை", "漢字テキスト ABC", "0123456789" * 40]):
        rows.append((f"qr-{i}", "qr", "M", "ShiftJis" if i == 2 else "Auto", "", text.encode().hex()))
    return rows


def main():
    import zxingcpp
    from PIL import Image
    rows = cases()
    with tempfile.TemporaryDirectory() as tmp:
        tsv = os.path.join(tmp, "cases.tsv")
        with open(tsv, "w", encoding="utf-8", newline="\n") as f:
            for row in rows:
                f.write("\t".join(row) + "\n")
        cli = os.path.join(ROOT, "examples", "Chuvadi.Barcodes.Cli")
        result = subprocess.run(["dotnet", "run", "--project", cli, "--", "encode-batch", tsv, tmp],
                                capture_output=True, text=True, check=True)
        hashes = dict(line.split("\t") for line in result.stdout.strip().split("\n"))
        out = ["# id\tformat\tlevel\tcharset\tfnc1\tdata-hex\tmatrix-sha256\tdecoded-text-hex\tsymbology\tok"]
        bad = 0
        for row in rows:
            image = Image.open(os.path.join(tmp, row[0] + ".png"))
            found = zxingcpp.read_barcodes(image)
            text = found[0].text if found else ""
            symbology = found[0].symbology_identifier if found else ""
            expected = bytes.fromhex(row[5]).decode("utf-8")
            if row[4] == "gs1":
                expected = None  # zxing-cpp shows GS1 as "(AI)data"; the check is symbology ]Q3 only
                ok = symbology == "]Q3"
            elif row[4].startswith("aim:"):
                ok = symbology == "]Q5" and text == row[4][4:] + bytes.fromhex(row[5]).decode()
            else:
                ok = text == expected
            bad += 0 if ok else 1
            out.append("\t".join(list(row) + [hashes[row[0]], text.encode("utf-8").hex(), symbology, "1" if ok else "0"]))
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(out) + "\n")
    print(f"{len(rows)} cases, {bad} failed -> {OUT}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
