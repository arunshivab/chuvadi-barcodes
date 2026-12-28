#!/usr/bin/env python3
"""Generate Zint golden fixtures for the Chuvadi.Barcodes encoder tests.

Zint is used strictly as a black box (D-016, D-427, D-431 B-73): this script only runs the
`zint` command line and records what it prints. No table, capacity or formula is built in:
every capacity is found by asking Zint (binary search on the input length, using Zint's exit
status), so the fixtures cannot inherit an error from our own understanding of the format.

Requires Zint 2.13.0 on PATH. Output: text fixtures under
tests/Chuvadi.Barcodes.Encoders.Tests/Fixtures/Zint/<set>/, one file per case. The 131 files
directly under qr/ and microqr/ are the original set and are never rewritten by this script.

Usage:  python3 tools/gen_zint_fixtures.py [--only SET]
Sets:   qr-capacity, microqr-capacity, qr-mixed, qr-eci, qr-gs1, qr-sa, microqr-mixed, dm-digits
"""

import argparse
import os
import random
import subprocess
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..",
                    "tests", "Chuvadi.Barcodes.Encoders.Tests", "Fixtures", "Zint")
ZINT_VERSION = "2.13.0"
QR_LEVELS = "LMQH"
MICRO_LEVELS = {1: "L", 2: "LM", 3: "LM", 4: "LMQ"}
ALNUM = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:"


class Refused(Exception):
    """Zint rejected the input (non-zero exit)."""


def run_zint(symbology, data, options):
    command = ["zint", "-b", symbology, "--dump"] + options + ["-d", data]
    result = subprocess.run(command, capture_output=True)
    if result.returncode != 0:
        raise Refused(result.stderr.decode("utf-8", "replace").strip())
    rows = [line.replace(" ", "") for line in result.stdout.decode("ascii").strip().split("\n")]
    size = len(rows)
    return ["".join(f"{int(h, 16):04b}" for h in row)[:size] for row in rows]


def kanji_pool():
    # Characters whose code page 932 form is a double-byte code in the Kanji-mode ranges.
    pool = []
    for code in list(range(0x889F, 0x88FD)) + list(range(0x8940, 0x897F)):
        try:
            pool.append(bytes([code >> 8, code & 0xFF]).decode("cp932"))
        except UnicodeDecodeError:
            pass
    return pool


KANJI = kanji_pool()


def sample(mode, length, rng):
    if mode == "numeric":
        return "".join(rng.choice("0123456789") for _ in range(length))
    if mode == "alnum":
        return "".join(rng.choice(ALNUM) for _ in range(length))
    if mode == "byte":
        return "".join(rng.choice("abcdefghijklmnopqrstuvwxyz") for _ in range(length))
    return "".join(rng.choice(KANJI) for _ in range(length))


def charset_of(mode):
    return "ShiftJis" if mode == "kanji" else "Latin1"


def write(folder, name, header, rows):
    path = os.path.join(ROOT, folder)
    os.makedirs(path, exist_ok=True)
    lines = [f"# {header['command']}"]
    for key in ("data-hex", "input-hex", "rows", "columns", "ecc", "version", "mask", "charset", "eci", "gs1",
                "sa-index", "sa-count", "sa-parity", "sa-full-hex", "expect"):
        if key in header:
            lines.append(f"{key}: {header[key]}")
    if rows is not None:
        lines.append("matrix:")
        lines.extend(rows)
    with open(os.path.join(path, name + ".txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


def describe(symbology, options):
    return " ".join(["zint", "-b", symbology] + options + ["--dump", "-d", "<data>"])


def largest_accepted(symbology, mode, options, rng, upper):
    """Largest input length Zint accepts with the given options (binary search)."""
    text = sample(mode, upper, rng)
    low, high = 0, upper
    while low < high:
        middle = (low + high + 1) // 2
        try:
            run_zint(symbology, text[:middle], options)
            low = middle
        except Refused:
            high = middle - 1
    return text, low


def qr_capacity():
    count = 0
    for level_index, level in enumerate(QR_LEVELS):
        for mode in ("numeric", "alnum", "byte", "kanji"):
            for version in range(1, 41):
                rng = random.Random(f"qr-{version}-{level}-{mode}")
                fixed = [f"--secure={level_index + 1}", f"--vers={version}"]
                text, best = largest_accepted("QRCODE", mode, fixed, rng, 7200 if mode == "numeric" else 3000)
                data = text[:best]
                rows = run_zint("QRCODE", data, fixed)
                header = {"command": describe("QRCODE", fixed), "data-hex": data.encode("utf-8").hex(),
                          "ecc": level, "version": version, "charset": charset_of(mode)}
                write("qr-capacity", f"v{version:02d}-{level}-{mode}-max", header, rows)
                more = text[:best + 1]
                auto = [f"--secure={level_index + 1}"]
                header = {"command": describe("QRCODE", auto), "data-hex": more.encode("utf-8").hex(),
                          "ecc": level, "charset": charset_of(mode)}
                try:
                    write("qr-capacity", f"v{version:02d}-{level}-{mode}-max-plus-1", header, run_zint("QRCODE", more, auto))
                except Refused:
                    header["expect"] = "refused"
                    write("qr-capacity", f"v{version:02d}-{level}-{mode}-max-plus-1", header, None)
                count += 2
    return count


def microqr_capacity():
    count = 0
    for version in range(1, 5):
        for level in MICRO_LEVELS[version]:
            modes = ["numeric"] + (["alnum"] if version >= 2 else []) + (["byte", "kanji"] if version >= 3 else [])
            for mode in modes:
                rng = random.Random(f"mq-{version}-{level}-{mode}")
                fixed = [f"--secure={'LMQ'.index(level) + 1}", f"--vers={version}"]
                text, best = largest_accepted("MICROQR", mode, fixed, rng, 40)
                data = text[:best]
                header = {"command": describe("MICROQR", fixed), "data-hex": data.encode("utf-8").hex(),
                          "ecc": level, "version": version, "charset": charset_of(mode)}
                write("microqr-capacity", f"m{version}-{level}-{mode}-max", header, run_zint("MICROQR", data, fixed))
                more = text[:best + 1]
                header = {"command": describe("MICROQR", fixed), "data-hex": more.encode("utf-8").hex(),
                          "ecc": level, "version": version, "charset": charset_of(mode), "expect": "refused"}
                try:
                    run_zint("MICROQR", more, fixed)
                    raise SystemExit(f"Zint accepted max+1 for M{version}-{level} {mode}")
                except Refused:
                    write("microqr-capacity", f"m{version}-{level}-{mode}-max-plus-1", header, None)
                count += 2
    return count


def qr_mixed():
    # Mixed-mode data probes segmentation and its tie-breaks (Rule 5 U-1); automatic version and mask.
    count = 0
    rng = random.Random("qr-mixed")
    pieces = ["numeric", "alnum", "byte"]
    for case in range(200):
        parts = [sample(rng.choice(pieces), rng.randint(1, 24), rng) for _ in range(rng.randint(2, 6))]
        data = "".join(parts)
        level = rng.choice(QR_LEVELS)
        options = [f"--secure={QR_LEVELS.index(level) + 1}"]
        header = {"command": describe("QRCODE", options), "data-hex": data.encode("utf-8").hex(),
                  "ecc": level, "charset": "Latin1"}
        write("qr-mixed", f"mixed-{case:03d}", header, run_zint("QRCODE", data, options))
        count += 1
    return count


def microqr_mixed():
    count = 0
    rng = random.Random("microqr-mixed")
    for case in range(60):
        data = "".join(sample(rng.choice(["numeric", "alnum", "byte"]), rng.randint(1, 6), rng) for _ in range(rng.randint(1, 3)))
        level = rng.choice("LM")
        options = [f"--secure={'LMQ'.index(level) + 1}"]
        try:
            rows = run_zint("MICROQR", data, options)
        except Refused:
            continue
        header = {"command": describe("MICROQR", options), "data-hex": data.encode("utf-8").hex(),
                  "ecc": level, "charset": "Latin1"}
        write("microqr-mixed", f"mixed-{case:03d}", header, rows)
        count += 1
    return count


def qr_eci():
    count = 0
    cases = [(3, "Café ÄÖÜ"), (20, "ｱｲｳ漢字ABC"), (26, "தமிழ் Ελληνικά"), (899, "binary\x01\x02"),
             (1000, "user-defined"), (100000, "six-digit ECI")]
    for eci, text in cases:
        for level_index, level in enumerate("LM"):
            options = [f"--secure={level_index + 1}", f"--eci={eci}"]
            header = {"command": describe("QRCODE", options), "data-hex": text.encode("utf-8").hex(),
                      "ecc": level, "eci": eci, "charset": "Eci"}
            write("qr-eci", f"eci{eci}-{level}", header, run_zint("QRCODE", text, options))
            count += 1
    return count


def qr_gs1():
    count = 0
    elements = ["[01]09501101530003[17]251231[10]ABC123", "[01]09501101530003[21]XYZ%42[30]12",
                "[8004]1234567890ABC[3103]000150", "[00]106141412345678908"]
    for case, element in enumerate(elements):
        for level_index, level in enumerate("LMQ"):
            options = [f"--secure={level_index + 1}", "--gs1"]
            rows = run_zint("QRCODE", element, options)
            header = {"command": describe("QRCODE", options), "data-hex": element.encode("utf-8").hex(),
                      "input-hex": gs1_input(element).encode("utf-8").hex(), "ecc": level, "charset": "Latin1", "gs1": 1}
            write("qr-gs1", f"gs1-{case}-{level}", header, rows)
            count += 1
    # GS1 with ECI 26 (Zint warns that GS1 doesn't support ECI, but encodes it): settles the
    # order of the ECI and FNC1 headers (Rule 5 U-8).
    for case, element in enumerate(elements[:2]):
        options = ["--secure=2", "--gs1", "--eci=26"]
        rows = run_zint("QRCODE", element, options)
        header = {"command": describe("QRCODE", options), "data-hex": element.encode("utf-8").hex(),
                  "input-hex": gs1_input(element).encode("utf-8").hex(), "ecc": "M", "charset": "Utf8", "gs1": 1}
        write("qr-gs1", f"gs1-eci26-{case}", header, rows)
        count += 1
    return count


VARIABLE_AIS = {"10", "17x", "21", "30", "8004", "3103x"}


def gs1_input(element):
    # "[AI]data..." -> AI digits + data, with U+001D after variable-length elements that are not last.
    # Fixed-length AIs used above: 00, 01, 17, 3103. Variable-length: 10, 21, 30, 8004.
    fixed = {"00", "01", "17", "3103"}
    out = []
    parts = element[1:].split("[")
    for index, part in enumerate(parts):
        ai, data = part.split("]")
        out.append(ai + data)
        if ai not in fixed and index < len(parts) - 1:
            out.append("\x1d")
    return "".join(out)


def qr_sa():
    count = 0
    sets = [("Latin1", ["Chuvadi structured ", "append set: part two ", "and the final part 0123456789"], []),
            ("Utf8", ["தமிழ் உரை ", "ஒன்று இரண்டு"], ["--eci=26"]),
            ("ShiftJis", ["漢字テキスト", "その二ABC123"], [])]
    for name, parts, extra in sets:
        full = "".join(parts)
        if name == "ShiftJis":
            message = full.encode("cp932")
        else:
            message = full.encode("latin-1" if name == "Latin1" else "utf-8")
        parity = 0
        for b in message:
            parity ^= b
        for index, part in enumerate(parts):
            for level_index, level in enumerate("LM"):
                options = [f"--secure={level_index + 1}", f"--structapp={index + 1},{len(parts)},{parity}"] + extra
                header = {"command": describe("QRCODE", options), "data-hex": part.encode("utf-8").hex(),
                          "ecc": level, "charset": name, "sa-index": index, "sa-count": len(parts),
                          "sa-parity": parity, "sa-full-hex": full.encode("utf-8").hex()}
                if extra:
                    header["eci"] = 26
                write("qr-sa", f"{name.lower()}-{index + 1}of{len(parts)}-{level}", header, run_zint("QRCODE", part, options))
                count += 1
    return count


def run_zint_rectangular(symbology, data, options):
    """As run_zint, for symbols that need not be square: Zint pads each dumped row to whole hex
    digits, so the width is read from the solid bottom row."""
    command = ["zint", "-b", symbology, "--dump"] + options + ["-d", data]
    result = subprocess.run(command, capture_output=True)
    if result.returncode != 0:
        raise Refused(result.stderr.decode("utf-8", "replace").strip())
    rows = ["".join(f"{int(h, 16):04b}" for h in line.replace(" ", ""))
            for line in result.stdout.decode("ascii").strip().split("\n")]
    width = len(rows[-1].rstrip("0"))
    return [row[:width] for row in rows]


def dm_digits():
    """Even-length digits at every fixed size Zint offers without its extension option: full, one
    pair short, half full, and one pair over (refused). 144 x 144 is left out until its codeword
    order has a source (CLEANROOM.md, S-1)."""
    rng = random.Random(20261228)
    count = 0
    for number in range(1, 31):
        size_option = [f"--vers={number}"]
        rows = run_zint_rectangular("DATAMATRIX", "12", size_option)
        name = f"{len(rows)}x{len(rows[0])}"
        if name == "144x144":
            continue
        low, high = 1, 2000
        while low < high:
            pairs = (low + high + 1) // 2
            try:
                run_zint_rectangular("DATAMATRIX", "12" * pairs, size_option)
                low = pairs
            except Refused:
                high = pairs - 1
        for label, pairs in (("full", low), ("short", low - 1), ("half", (low + 1) // 2), ("over", low + 1)):
            data = "".join(rng.choice("0123456789") for _ in range(2 * pairs))
            header = {"command": describe("DATAMATRIX", size_option), "data-hex": data.encode("ascii").hex(),
                      "rows": len(rows), "columns": len(rows[0])}
            if label == "over":
                try:
                    run_zint_rectangular("DATAMATRIX", data, size_option)
                    sys.exit(f"{name}: expected a refusal")
                except Refused:
                    header["expect"] = "refused"
                    write("dm-digits", f"{name}-{label}", header, None)
            else:
                write("dm-digits", f"{name}-{label}", header, run_zint_rectangular("DATAMATRIX", data, size_option))
            count += 1
    return count


SETS = {"qr-capacity": qr_capacity, "microqr-capacity": microqr_capacity, "qr-mixed": qr_mixed,
        "microqr-mixed": microqr_mixed, "qr-eci": qr_eci, "qr-gs1": qr_gs1, "qr-sa": qr_sa,
        "dm-digits": dm_digits}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", choices=sorted(SETS))
    args = parser.parse_args()
    version = subprocess.run(["zint", "--version"], capture_output=True, text=True).stdout
    if ZINT_VERSION not in version:
        sys.exit(f"Zint {ZINT_VERSION} is required; found: {version.strip()}")
    for name, build in SETS.items():
        if args.only and name != args.only:
            continue
        print(f"{name}: {build()} fixtures")


if __name__ == "__main__":
    main()
