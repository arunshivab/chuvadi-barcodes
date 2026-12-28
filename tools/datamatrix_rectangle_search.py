#!/usr/bin/env python3
"""Find the rectangular Data Matrix sizes by exhaustive search with outside decoders.

The candidates come from the test project (DataMatrixRectangleCandidates.cs): every size in the
ranges the GS1 DataMatrix Guideline gives, every division into regions, every division of the
codewords into data and check, three messages each. The decoders are black boxes, results only:
zxing-cpp (pip install zxing-cpp pillow), dmtxread with error correction off (Ubuntu package
dmtx-utils) and ZXing.Net (run by the test project). A candidate stands only when zxing-cpp and
dmtxread both read all three messages.

Writes tests/Chuvadi.Barcodes.Encoders.Tests/Oracles/datamatrix-rectangles.tsv, with every
candidate that any decoder read at least once. DataMatrixRectangleSearchTests checks it against the
current encoder and size table.
"""

import collections
import os
import subprocess
import sys
import tempfile

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PROJECT = os.path.join(ROOT, "tests", "Chuvadi.Barcodes.Encoders.Tests")
OUT = os.path.join(PROJECT, "Oracles", "datamatrix-rectangles.tsv")


def main():
    import zxingcpp
    from PIL import Image
    reads = collections.OrderedDict()
    with tempfile.TemporaryDirectory() as folder:
        subprocess.run(["dotnet", "test", PROJECT, "--filter", "FullyQualifiedName~WritesTheCandidatesWhenAsked"],
                       env=dict(os.environ, CHUVADI_DATAMATRIX_RECTANGLES_OUT=folder), check=True, capture_output=True)
        with open(os.path.join(folder, "candidates.tsv"), encoding="ascii") as f:
            digest = f.readline().strip()
            candidates = [line.rstrip("\n").split("\t") for line in f]
        path = os.path.join(folder, "symbol.png")
        for size, regions, data, check, text, zxing_net, modules in candidates:
            rows = modules.split("/")
            margin = 3
            small = Image.new("L", (len(rows[0]) + 2 * margin, len(rows) + 2 * margin), 255)
            for y, row in enumerate(rows):
                for x, module in enumerate(row):
                    if module == "1":
                        small.putpixel((x + margin, y + margin), 0)

            def drawn(scale):
                return small.resize((small.width * scale, small.height * scale), Image.NEAREST)

            found = zxingcpp.read_barcodes(drawn(6), formats=zxingcpp.BarcodeFormat.DataMatrix)
            first = bool(found) and found[0].bytes == text.encode()
            # dmtxread sometimes doesn't find a symbol in the picture: where another decoder read
            # the candidate, it gets more time and other scales before it counts as a miss.
            tries = [(6, 5000), (8, 5000), (5, 5000), (10, 5000), (4, 5000)] if first or zxing_net == "1" else [(6, 700)]
            read = b""
            for scale, wait in tries:
                drawn(scale).save(path)
                read = subprocess.run(["dmtxread", "-N1", "-m", str(wait), "-C", "0", "-s", size, path], capture_output=True).stdout
                if read:
                    break
            count = reads.setdefault((size, regions, data, check), [0, 0, 0])
            count[0] += first
            count[1] += read == text.encode()
            count[2] += zxing_net == "1"
    sizes = {k[0] for k in reads}
    layouts = {k[:2] for k in reads}
    lines = ["# Rectangle search (CLEANROOM.md, G-14): messages read, of three, by each decoder.",
             "# candidates-sha256\t" + digest,
             f"# {len(sizes)} sizes, {len(layouts)} region layouts, {len(reads)} candidates; those no decoder read are left out",
             "# size\tregions\tdata\tcheck\tzxing-cpp\tdmtxread\tzxing.net"]
    lines += ["\t".join(k) + "\t" + "\t".join(map(str, v)) for k, v in reads.items() if any(v)]
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))
    return 0


if __name__ == "__main__":
    sys.exit(main())
