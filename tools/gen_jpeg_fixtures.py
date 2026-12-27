#!/usr/bin/env python3
"""Generates the JPEG test corpus and its black-box expectations.

Encoders: cjpeg (libjpeg-turbo) and ImageMagick `convert`, run as black boxes.
Expectations: `djpeg -dct float -nosmooth` (primary: RGB or grey PNM) and `djpeg -dct float
-grayscale` (the Y plane), plus the same with `-dct int` (secondary, looser tolerance; Rule 5
line T2-3), and Pillow for CMYK/YCCK files (raw CMYK after Pillow's Adobe handling).
Sources are synthetic (gradients, a checkerboard, noise from a fixed seed), so no third-party
image is involved. Some files get structural edits done here with our own byte surgery
(EXIF APP1 per CIPA DC-008, DNL per T.81 B.2.5).

Usage: python3 -I tools/gen_jpeg_fixtures.py <out-dir>
Writes <name>.jpg, <name>.expect.pnm / .int.pnm, <name>.y.pgm / .y-int.pgm, <name>.expect.pam
(CMYK) and MANIFEST.tsv.
"""
import os
import random
import struct
import subprocess
import sys


def source(width, height, seed, grey=False):
    rnd = random.Random(seed)
    data = bytearray()
    for y in range(height):
        for x in range(width):
            checker = 255 if ((x // 6) + (y // 6)) % 2 else 0
            r = (x * 255 // max(1, width - 1) + rnd.randrange(16)) % 256
            g = (y * 255 // max(1, height - 1) + checker // 3) % 256
            b = (checker + rnd.randrange(24)) % 256
            if grey:
                data.append((r + g + b) // 3)
            else:
                data += bytes((r, g, b))
    header = (b"P5" if grey else b"P6") + f"\n{width} {height}\n255\n".encode()
    return header + bytes(data)


def run(args, data=None):
    return subprocess.run(args, input=data, capture_output=True, check=True).stdout


def write(path, data):
    with open(path, "wb") as f:
        f.write(data)


def exif_app1(orientation, big_endian=False):
    """A minimal TIFF/EXIF block per CIPA DC-008: header, IFD0 with one Orientation entry."""
    e = ">" if big_endian else "<"
    tiff = (b"MM" if big_endian else b"II") + struct.pack(e + "HI", 42, 8)
    tiff += struct.pack(e + "H", 1) + struct.pack(e + "HHI", 274, 3, 1) + struct.pack(e + "HH", orientation, 0) + struct.pack(e + "I", 0)
    body = b"Exif\x00\x00" + tiff
    return b"\xFF\xE1" + struct.pack(">H", len(body) + 2) + body


def insert_after_soi(jpeg, segment):
    return jpeg[:2] + segment + jpeg[2:]


def with_dnl(jpeg):
    """Sets the SOF height to 0 and adds a DNL segment after the (single) scan's entropy data."""
    out = bytearray(jpeg)
    i = 2
    height = None
    while i < len(out):
        marker = out[i + 1]
        length = (out[i + 2] << 8) | out[i + 3]
        if marker in (0xC0, 0xC1):
            height = (out[i + 5] << 8) | out[i + 6]
            out[i + 5] = 0
            out[i + 6] = 0
        if marker == 0xDA:
            break
        i += 2 + length
    eoi = len(out) - 2
    assert out[eoi:] == b"\xFF\xD9"
    return bytes(out[:eoi]) + b"\xFF\xDC\x00\x04" + struct.pack(">H", height) + b"\xFF\xD9"


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    work = os.path.join(out, "_src")
    os.makedirs(work, exist_ok=True)
    manifest = []
    rgb = source(61, 45, 1)
    rgb_big = source(160, 120, 2)
    grey = source(53, 37, 3, grey=True)
    scans = os.path.join(work, "noninterleaved.txt")
    write(scans, b"0;\n1;\n2;\n")
    sa = os.path.join(work, "sa.txt")
    write(sa, b"0,1,2: 0-0, 0, 1;\n0: 1-5, 0, 2;\n2: 1-63, 0, 1;\n1: 1-63, 0, 1;\n0: 6-63, 0, 2;\n0: 1-63, 2, 1;\n0,1,2: 0-0, 1, 0;\n2: 1-63, 1, 0;\n1: 1-63, 1, 0;\n0: 1-63, 1, 0;\n")
    cases = [
        ("baseline-420", rgb, ["-quality", "85", "-sample", "2x2"], "rgb"),
        ("baseline-422", rgb, ["-quality", "85", "-sample", "2x1"], "rgb"),
        ("baseline-444", rgb, ["-quality", "90", "-sample", "1x1"], "rgb"),
        ("baseline-411", rgb, ["-quality", "80", "-sample", "4x1"], "rgb"),
        ("baseline-440", rgb, ["-quality", "80", "-sample", "1x2"], "rgb"),
        ("baseline-grey", grey, ["-quality", "75"], "grey"),
        ("baseline-q100", rgb_big, ["-quality", "100"], "rgb"),
        ("baseline-q5", rgb_big, ["-quality", "5"], "rgb"),
        ("optimised", rgb_big, ["-optimize", "-quality", "70"], "rgb"),
        ("restart-1row", rgb_big, ["-restart", "1"], "rgb"),
        ("restart-3mcu", rgb_big, ["-restart", "3B"], "rgb"),
        ("restart-1mcu-grey", grey, ["-restart", "1B"], "grey"),
        ("progressive-420", rgb_big, ["-progressive"], "rgb"),
        ("progressive-444", rgb, ["-progressive", "-sample", "1x1"], "rgb"),
        ("progressive-grey", grey, ["-progressive"], "grey"),
        ("progressive-restart", rgb_big, ["-progressive", "-restart", "2B"], "rgb"),
        ("progressive-script", rgb_big, ["-scans", sa], "rgb"),
        ("noninterleaved", rgb_big, ["-scans", scans], "rgb"),
        ("noninterleaved-restart", rgb, ["-scans", scans, "-restart", "2B"], "rgb"),
        ("rgb-components", rgb, ["-rgb"], "rgb"),
        ("odd-1x1", source(1, 1, 4), [], "rgb"),
        ("odd-17x9", source(17, 9, 5), ["-sample", "2x2"], "rgb"),
        ("arithmetic", rgb, ["-arithmetic"], "unsupported"),
        ("arithmetic-progressive", rgb, ["-arithmetic", "-progressive"], "unsupported"),
    ]
    for name, src, args, kind in cases:
        jpeg = run(["cjpeg"] + args, src)
        write(os.path.join(out, name + ".jpg"), jpeg)
        manifest.append((name, kind))
    # EXIF orientation, both byte orders (decoded pixels same as baseline-420).
    base = open(os.path.join(out, "baseline-420.jpg"), "rb").read()
    write(os.path.join(out, "exif-6-le.jpg"), insert_after_soi(base, exif_app1(6)))
    manifest.append(("exif-6-le", "rgb"))
    write(os.path.join(out, "exif-8-be.jpg"), insert_after_soi(base, exif_app1(8, big_endian=True)))
    manifest.append(("exif-8-be", "rgb"))
    # DNL (height 0 in SOF).
    write(os.path.join(out, "dnl-baseline.jpg"), with_dnl(open(os.path.join(out, "baseline-422.jpg"), "rb").read()))
    manifest.append(("dnl-baseline", "dnl"))
    # YCCK (Adobe APP14 transform 2) written by ImageMagick; CMYK (transform 0) written by Pillow.
    ppm = os.path.join(work, "rgb.ppm")
    write(ppm, rgb)
    for name, extra in (("ycck", []), ("ycck-progressive", ["-interlace", "JPEG"])):
        path = os.path.join(out, name + ".jpg")
        run(["convert", ppm, "-colorspace", "CMYK"] + extra + ["-quality", "90", path])
        manifest.append((name, "cmyk"))
    code = ("import sys\nfrom PIL import Image\nImage.open(sys.argv[1]).convert('CMYK').save(sys.argv[2], quality=90)\n")
    run([sys.executable, "-I", "-c", code, ppm, os.path.join(out, "cmyk.jpg")])
    manifest.append(("cmyk", "cmyk"))

    # 3 MP smooth images for the working-memory measurements (Rule 5 §4b); no pixel expectations.
    big = os.path.join(work, "big.ppm")
    run(["convert", "-size", "2000x1500", "gradient:#204080-#e0c010", "-rotate", "0", big])
    write(os.path.join(out, "memory-3mp.jpg"), run(["cjpeg", "-quality", "60", "-sample", "2x2", big]))
    write(os.path.join(out, "memory-3mp-progressive.jpg"), run(["cjpeg", "-quality", "60", "-sample", "2x2", "-progressive", big]))
    run(["convert", big, "-depth", "8", os.path.join(out, "memory-3mp.png")])

    for name, kind in manifest:
        path = os.path.join(out, name + ".jpg")
        if kind == "dnl":
            # djpeg needs a normal file; the expectation comes from the source baseline-422.
            path = os.path.join(out, "baseline-422.jpg")
        if kind in ("rgb", "grey", "dnl", "cmyk"):
            write(os.path.join(out, name + ".expect.pnm"), run(["djpeg", "-dct", "float", "-nosmooth", "-pnm", path]))
        if kind in ("rgb", "grey", "dnl"):
            write(os.path.join(out, name + ".int.pnm"), run(["djpeg", "-dct", "int", "-nosmooth", "-pnm", path]))
            write(os.path.join(out, name + ".y.pgm"), run(["djpeg", "-dct", "float", "-grayscale", "-pnm", path]))
            write(os.path.join(out, name + ".y-int.pgm"), run(["djpeg", "-dct", "int", "-grayscale", "-pnm", path]))
        if kind == "cmyk":
            code = ("import sys\nfrom PIL import Image\nim=Image.open(sys.argv[1]);im.load()\n"
                    "assert im.mode=='CMYK'\nopen(sys.argv[2],'wb').write(b'P7\\nWIDTH %d\\nHEIGHT %d\\nDEPTH 4\\nMAXVAL 255\\nTUPLTYPE CMYK\\nENDHDR\\n'%im.size+im.tobytes())\n")
            run([sys.executable, "-I", "-c", code, path, os.path.join(out, name + ".expect.pam")])
    with open(os.path.join(out, "MANIFEST.tsv"), "w", encoding="utf-8", newline="\n") as f:
        f.write("# Generated by tools/gen_jpeg_fixtures.py (cjpeg/djpeg libjpeg-turbo 2.1.5, ImageMagick 6.9.12-98, Pillow 12.3.0; black boxes).\n")
        for name, kind in manifest:
            f.write(f"{name}\t{kind}\n")
    for f in os.listdir(work):
        os.remove(os.path.join(work, f))
    os.rmdir(work)


if __name__ == "__main__":
    main()
