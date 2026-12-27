#!/usr/bin/env python3
"""Sweep BlockThreshold's block size and minimum contrast over the tuning corpus (R-8, TRACE §14).

Run from the repository root on a copy of the tree (it edits the two constants in place and
restores them at the end):

    python3 tools/tune_threshold.py OUT.tsv 4,6,8,10,12,16 8,16,24,32,48

Each pair is built and `ThresholdTuningCorpus` is run with CHUVADI_TUNING_OUT=OUT.tsv, which
appends one line: reads, codewords corrected or erased on those reads, results on the 24
images with no symbol, and the time.
"""
import os
import re
import subprocess
import sys

SOURCE = "src/Chuvadi.Barcodes.Decoders/Detection/BlockThreshold.cs"


def set_constants(text: str, block: int, contrast: int) -> str:
    text = re.sub(r"public const int BlockSize = \d+;", f"public const int BlockSize = {block};", text)
    return re.sub(r"private const int MinContrast = \d+;", f"private const int MinContrast = {contrast};", text)


def main() -> None:
    out, blocks, contrasts = sys.argv[1], sys.argv[2], sys.argv[3]
    with open(SOURCE, encoding="utf-8") as f:
        original = f.read()
    try:
        for block in (int(b) for b in blocks.split(",")):
            for contrast in (int(c) for c in contrasts.split(",")):
                with open(SOURCE, "w", encoding="utf-8", newline="\n") as f:
                    f.write(set_constants(original, block, contrast))
                env = dict(os.environ, CHUVADI_TUNING_OUT=os.path.abspath(out), CHUVADI_TUNING_LABEL=f"B{block} C{contrast}")
                subprocess.run(
                    ["dotnet", "test", "tests/Chuvadi.Barcodes.Decoders.Tests", "-c", "Release", "--filter", "ThresholdTuningCorpus"],
                    env=env, check=True, stdout=subprocess.DEVNULL)
    finally:
        with open(SOURCE, "w", encoding="utf-8", newline="\n") as f:
            f.write(original)


if __name__ == "__main__":
    main()
