#!/usr/bin/env python3
"""Read our Data Matrix symbols with two outside decoders (black boxes, test oracles only).

The symbols come from the test project (DataMatrixOracleCases.cs), each one clean and with every
block damaged to its full repair limit. zxing-cpp (pip install zxing-cpp pillow) and dmtxread
(Ubuntu package dmtx-utils) must both report the bytes that were encoded. dmtxread reads the clean
symbols with error correction off, so a read means that every codeword is right. It misses some
damaged symbols, one codeword below the limit as often as at it (measured on 400), so for those a
miss is recorded as "no-read" and accepted; other bytes never are.

Writes tests/Chuvadi.Barcodes.Encoders.Tests/Oracles/datamatrix-roundtrip.tsv, which
DataMatrixOracleResultTests checks against the current encoder. Run again after any encoder change.
"""

import os
import subprocess
import sys
import tempfile

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PROJECT = os.path.join(ROOT, "tests", "Chuvadi.Barcodes.Encoders.Tests")
OUT = os.path.join(PROJECT, "Oracles", "datamatrix-roundtrip.tsv")
GS = b"\x1d"
# What a reader puts round the data of a macro symbol, and the marks each decoder adds.
MACRO = {"macro05": (b"[)>\x1e05\x1d", b"\x1e\x04"), "macro06": (b"[)>\x1e06\x1d", b"\x1e\x04")}


def expected_from(tool, kind, data):
    if kind in MACRO:
        return MACRO[kind][0] + data + MACRO[kind][1]
    if tool == "dmtxread":  # started with -G 29: shows every FNC1 as GS, and an ECI as its number
        if kind == "gs1":
            return GS + data
        if kind.startswith("aim:"):
            indicator = kind[4:].encode()
            return indicator + GS + data[len(indicator):]
        if kind == "eci26":
            return b"\x1a" + data
        if kind.startswith("eci:"):
            return bytes([int(kind[4:])]) + data
    return data


def symbology(kind):
    return "]d2" if kind == "gs1" else "]d3" if kind.startswith("aim:") else "]d1"


def main():
    import zxingcpp
    from PIL import Image
    lines = ["# id\tmatrix-sha256\tzxing-cpp\tdmtxread"]
    bad = missed = 0
    with tempfile.TemporaryDirectory() as folder:
        environment = dict(os.environ, CHUVADI_DATAMATRIX_ORACLE_OUT=folder)
        subprocess.run(["dotnet", "test", PROJECT, "--filter", "FullyQualifiedName~WritesTheSymbolsWhenAsked"],
                       env=environment, check=True, capture_output=True)
        with open(os.path.join(folder, "index.tsv"), encoding="ascii") as index:
            cases = [line.rstrip("\n").split("\t") for line in index]
        for name, kind, data_hex, digest in cases:
            data = bytes.fromhex(data_hex)
            with open(os.path.join(folder, name + ".txt"), encoding="ascii") as f:
                rows = f.read().split("\n")
            margin = 3
            image = Image.new("L", (len(rows[0]) + 2 * margin, len(rows) + 2 * margin), 255)
            for y, row in enumerate(rows):
                for x, module in enumerate(row):
                    if module == "1":
                        image.putpixel((x + margin, y + margin), 0)
            small = image
            image = small.resize((small.width * 6, small.height * 6), Image.NEAREST)
            found = zxingcpp.read_barcodes(image, formats=zxingcpp.BarcodeFormat.DataMatrix)
            first = bool(found) and found[0].bytes == expected_from("zxing-cpp", kind, data) \
                and found[0].symbology_identifier == symbology(kind)
            if first and kind.startswith("eci:"):
                # In this form the text is hexadecimal and names the number after a backslash, in six digits.
                named = zxingcpp.read_barcodes(image, formats=zxingcpp.BarcodeFormat.DataMatrix,
                                               text_mode=zxingcpp.TextMode.HexECI)
                first = bytes.fromhex(named[0].text) == b"]d4\\" + kind[4:].zfill(6).encode() + data
            command = ["dmtxread", "-N1", "-m", "15000", "-G", "29", "-s", f"{len(rows)}x{len(rows[0])}"]
            if name.endswith(".clean"):
                command += ["-C", "0"]
            # dmtxread sometimes doesn't find a symbol in the picture. The same modules drawn at
            # another scale are tried then; a read with other bytes always fails.
            read = b""
            for scale in (6, 8, 5, 10):
                path = os.path.join(folder, "symbol.png")
                small.resize((small.width * scale, small.height * scale), Image.NEAREST).save(path)
                read = subprocess.run(command + [path], capture_output=True).stdout
                if read:
                    break
            clean = name.endswith(".clean")
            if kind.startswith("eci:") and int(kind[4:]) > 126:
                second = "not-asked"  # It doesn't join the codewords of a long ECI number.
            elif read == expected_from("dmtxread", kind, data):
                second = "ok"
            else:
                second = "WRONG" if read or clean else "no-read"
            missed += second == "no-read"
            if not first or second == "WRONG":
                bad += 1
                print(f"{name}: zxing-cpp {'ok' if first else 'NO'}; dmtxread {second} {read[:60]}")
            lines.append("\t".join([name, digest, "ok" if first else "NO", second]))
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print(f"{len(lines) - 1} symbols, {bad} failed, {missed} damaged ones not read by dmtxread -> {OUT}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
