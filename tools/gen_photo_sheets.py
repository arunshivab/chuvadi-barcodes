#!/usr/bin/env python3
"""Printable test sheets for the real-photo corpus (Rule 5 Q-11, T5).

Every code holds fictional text only; its exact text goes into the manifest, so a photo needs no
hand-written expected file. Codes are made by our own encoder through the CLI; Pillow (test
tooling only) lays them out on A4 pages at 300 dpi.

    dotnet build examples/Chuvadi.Barcodes.Cli -c Release
    python3 tools/gen_photo_sheets.py corpus/photo-sheets

Writes sheets.pdf (5 A4 portrait pages, exactly 595.28 × 841.89 pt; print at "Actual size"), one PNG
per page and manifest.tsv (id, format, version, level, printed module size in mm, text as UTF-8 hex).

Layout (owner request of 30 Nov 2026): every code's full quiet zone (and the dark surround of an
inverted code) and every label ends at least 10 mm from every page edge; codes are never scaled
(whole pixels at 300 dpi, as in the manifest); every page carries a 100 mm scale bar with 10 mm
ticks. The tool refuses to write a page whose items don't fit inside the margins.
"""
import math
import os
import subprocess
import sys
import tempfile
import zlib

from PIL import Image, ImageDraw, ImageFont, ImageOps

DPI = 300
PAGE = (2480, 3508)  # A4 at 300 dpi
MM = DPI / 25.4
CLI = ["dotnet", "examples/Chuvadi.Barcodes.Cli/bin/Release/net10.0/chuvadi-barcodes.dll"]
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
QUIET = {"qr": 4, "microqr": 2}
MARGIN = math.ceil(10 * MM)  # 10 mm in whole pixels, rounded up (119): 118 would be 9.99 mm
GAP = 50  # pixels between items
LABEL_GAP = 6  # pixels between a code and its label
BAR_RESERVE = 110  # pixels kept free above the bottom margin for the scale bar
PAGE_PT = (595.28, 841.89)  # A4 portrait in PDF points


def encode(fmt: str, text: str, out: str, **opts: object) -> bool:
    args = CLI + ["encode", fmt, text, out] + [f"{k}={v}" for k, v in opts.items()]
    return subprocess.run(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL).returncode == 0


def filled(fmt: str, ident: str, version: int, level: str, alphabet: str, work: str, separator: str = " ") -> tuple[str, str]:
    """The longest text of the form '<id><separator><filler>' that fits the version and level exactly."""
    unit = ident + separator + alphabet
    lo, hi = len(ident) + 1, 4000
    out = os.path.join(work, ident + ".png")
    while lo < hi:
        mid = (lo + hi + 1) // 2
        text = (unit * (mid // len(unit) + 1))[:mid]
        if encode(fmt, text, out, version=version, level=level):
            lo = mid
        else:
            hi = mid - 1
    text = (unit * (lo // len(unit) + 1))[:lo]
    if not encode(fmt, text, out, version=version, level=level):
        raise SystemExit(f"cannot encode {ident}")
    return text, out


def printed_mm(module_mm: float) -> float:
    """The module size actually printed: whole pixels at 300 dpi."""
    return max(1, round(module_mm * MM)) / MM


def item(png: str, fmt: str, version: int, module_mm: float, label: str, invert: bool = False) -> tuple:
    """A code rendered at `module_mm` per module (nearest whole pixel), quiet zone included, with its label."""
    img = Image.open(png).convert("L")
    modules = (4 * version + 17 if fmt == "qr" else 2 * version + 9) + 2 * QUIET[fmt]
    px = max(1, round(module_mm * MM))
    img = img.resize((modules * px, modules * px), Image.NEAREST)
    if invert:
        img = ImageOps.invert(img)
    return (img, label)


def layout(items: list) -> Image.Image:
    """Shelf layout in the given order, inside the 10 mm margins, leaving room for the scale bar."""
    font = ImageFont.truetype(FONT, 30)
    page = Image.new("L", PAGE, 255)
    draw = ImageDraw.Draw(page)
    right, bottom = PAGE[0] - MARGIN, PAGE[1] - MARGIN - BAR_RESERVE
    x, y, shelf = MARGIN, MARGIN, 0
    for img, label in items:
        left, top, lr, lb = draw.textbbox((0, 0), label, font=font)
        width = max(img.width, lr)
        height = img.height + LABEL_GAP + lb
        if x + width > right:
            x, y, shelf = MARGIN, y + shelf + GAP, 0
        if x + width > right or y + height > bottom:
            raise SystemExit(f"layout: {label!r} doesn't fit inside the 10 mm margins")
        page.paste(img, (x, y))
        draw.text((x, y + img.height + LABEL_GAP), label, fill=0, font=font)
        x += width + GAP
        shelf = max(shelf, height)
    scale_bar(draw, font)
    return page


def scale_bar(draw: ImageDraw.ImageDraw, font) -> None:
    """A 100 mm line with 10 mm ticks, labelled "100 mm", inside the bottom margin.

    The ticks are 3 px wide and placed by their centres, 10 mm apart; the line runs from the first
    tick's centre to the last's, so tick 0 to tick 10 measures 100 mm. Tick 0's left edge is on the
    margin, so no ink lies inside the 10 mm.
    """
    y = PAGE[1] - MARGIN - 40
    first = MARGIN + 1
    centres = [first + round(k * 10 * MM) for k in range(11)]
    draw.rectangle((centres[0], y, centres[-1], y + 2), fill=0)
    for k, cx in enumerate(centres):
        tall = 30 if k in (0, 5, 10) else 18
        draw.rectangle((cx - 1, y - tall, cx + 1, y + 2), fill=0)
    draw.text((centres[-1] + 30, y - 30), "100 mm", fill=0, font=font)


def write_pdf(path: str, pages: list) -> None:
    """A minimal PDF: one 8-bit grey image per page filling an exact A4 MediaBox; no metadata."""
    objects = []

    def add(body: bytes) -> int:
        objects.append(body)
        return len(objects)

    # Object numbers: 3 per page (image, content, page), then the page tree, then the catalog.
    pages_number = 3 * len(pages) + 1
    page_ids = []
    for page in pages:
        raw = zlib.compress(page.tobytes(), 9)
        image = add(b"<< /Type /XObject /Subtype /Image /Width %d /Height %d /ColorSpace /DeviceGray /BitsPerComponent 8 /Filter /FlateDecode /Length %d >>\nstream\n" % (page.width, page.height, len(raw)) + raw + b"\nendstream")
        content = b"q %.2f 0 0 %.2f 0 0 cm /Im0 Do Q" % PAGE_PT
        stream = add(b"<< /Length %d >>\nstream\n" % len(content) + content + b"\nendstream")
        page_ids.append(add(b"<< /Type /Page /Parent %d 0 R /MediaBox [0 0 %.2f %.2f] /Rotate 0 /Resources << /XObject << /Im0 %d 0 R >> >> /Contents %d 0 R >>" % (pages_number, PAGE_PT[0], PAGE_PT[1], image, stream)))
    pages_obj = add(b"<< /Type /Pages /Kids [" + b" ".join(b"%d 0 R" % i for i in page_ids) + b"] /Count %d >>" % len(page_ids))
    assert pages_obj == pages_number
    catalog = add(b"<< /Type /Catalog /Pages %d 0 R >>" % pages_obj)
    out = bytearray(b"%PDF-1.4\n%\xe2\xe3\xcf\xd3\n")
    offsets = []
    for number, body in enumerate(objects, start=1):
        offsets.append(len(out))
        out += b"%d 0 obj\n" % number + body + b"\nendobj\n"
    xref = len(out)
    out += b"xref\n0 %d\n0000000000 65535 f \n" % (len(objects) + 1)
    for off in offsets:
        out += b"%010d 00000 n \n" % off
    out += b"trailer\n<< /Size %d /Root %d 0 R >>\nstartxref\n%d\n%%%%EOF\n" % (len(objects) + 1, catalog, xref)
    with open(path, "wb") as f:
        f.write(out)


def main() -> None:
    out_dir = sys.argv[1]
    os.makedirs(out_dir, exist_ok=True)
    work = tempfile.mkdtemp()
    manifest = []
    pages = []

    def record(ident, fmt, version, level, module_mm, text, note=""):
        manifest.append((ident, fmt, str(version), level, f"{printed_mm(module_mm):.3f}", note, text.encode("utf-8").hex()))

    # Sheet A (2 pages): 24 single QR codes, versions 1-30, every level, three module sizes.
    versions = [1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 14, 16, 18, 20, 22, 25, 27, 30, 2, 4, 7, 10, 15, 20]
    sizes = [0.5, 0.75, 1.0]
    for page_index in range(2):
        items = []
        for slot in range(12):
            n = page_index * 12 + slot
            ident = f"A{n + 1:02d}"
            version = versions[n]
            level = "LMQH"[n % 4]
            module_mm = sizes[(n // 4) % 3] if version <= 10 else 0.5 if version <= 22 else 0.42
            alphabet = "fictional sample text for the photo corpus, 0123456789. " if n % 2 == 0 else "FICTIONAL SAMPLE 0123456789 "
            text, png = filled("qr", ident, version, level, alphabet, work)
            items.append(item(png, "qr", version, module_mm, f"{ident}  v{version}-{level}  {printed_mm(module_mm):.2f} mm"))
            record(ident, "qr", version, level, module_mm, text)
        pages.append(layout(items))

    # Sheet B: 16 Micro QR codes, every symbol and level at two module sizes.
    combos = [(1, "DetectionOnly"), (2, "L"), (2, "M"), (3, "L"), (3, "M"), (4, "L"), (4, "M"), (4, "Q")]
    items = []
    for n in range(16):
        version, level = combos[n % 8]
        module_mm = 0.5 if n < 8 else 0.8
        ident = f"B{n + 1:02d}"
        if version == 1:
            # M1 holds digits only: the id's digits, then digits.
            text, png = filled("microqr", ident[1:], version, level, "0123456789", work, separator="")
        else:
            alphabet = "0123456789" if version == 2 else "MICRO 0123456789 "
            text, png = filled("microqr", ident, version, level, alphabet, work)
        items.append(item(png, "microqr", version, module_mm, f"{ident}  M{version}-{level[0]}  {printed_mm(module_mm):.2f} mm"))
        record(ident, "microqr", version, level, module_mm, text)
    pages.append(layout(items))

    # Sheet C: several codes in one photo, a structured-append set, inverted codes.
    items = []
    for n in range(12):
        ident = f"C{n + 1:02d}"
        text, png = filled("qr", ident, 2, "M", "MULTI 0123456789 ", work)
        items.append(item(png, "qr", 2, 0.6, ident))
        record(ident, "qr", 2, "M", 0.6, text)
    sa_text = "C13-C16 structured append set: fictional text in four parts. " * 6
    prefix = os.path.join(work, "sa")
    lines = subprocess.run(CLI + ["encode-structured", sa_text, "6", prefix], capture_output=True, text=True, check=True).stdout.split("\n")
    parts = [l.split("\t") for l in lines if l]
    for i, (png, version, _) in enumerate(parts):
        ident = f"C{13 + i:02d}"
        v = int(version[1:])
        items.append(item(png, "qr", v, 0.45, f"{ident}  part {i + 1}/{len(parts)}"))
        record(ident, "qr-structured-part", v, "M", 0.45, "", f"part {i + 1} of {len(parts)}; whole message in C00")
    record("C00", "qr-structured-message", 0, "M", 0.45, sa_text, f"assembled from C13-C{12 + len(parts)}")
    text, png = filled("qr", "C17", 5, "Q", "INVERTED 0123456789 ", work)
    items.append(item(png, "qr", 5, 0.8, "C17  inverted", invert=True))
    record("C17", "qr", 5, "Q", 0.8, text, "inverted (light on dark)")
    text, png = filled("microqr", "C18", 3, "M", "INV 0123456789 ", work)
    items.append(item(png, "microqr", 3, 0.9, "C18  inverted Micro QR", invert=True))
    record("C18", "microqr", 3, "M", 0.9, text, "inverted (light on dark)")
    pages.append(layout(items))

    # Sheet D: large dense codes.
    items = []
    text, png = filled("qr", "D01", 25, "M", "dense fictional sample text, 0123456789. ", work)
    items.append(item(png, "qr", 25, 0.6, "D01  v25-M  0.6 mm"))
    record("D01", "qr", 25, "M", 0.6, text)
    text, png = filled("qr", "D02", 40, "L", "largest fictional sample, 0123456789. ", work)
    items.append(item(png, "qr", 40, 0.5, "D02  v40-L  0.5 mm"))
    record("D02", "qr", 40, "L", 0.5, text)
    pages.append(layout(items))

    for i, page in enumerate(pages):
        page.save(os.path.join(out_dir, f"sheet-{['A1', 'A2', 'B', 'C', 'D'][i]}.png"), dpi=(DPI, DPI))
    write_pdf(os.path.join(out_dir, "sheets.pdf"), pages)
    with open(os.path.join(out_dir, "manifest.tsv"), "w", encoding="utf-8", newline="\n") as f:
        f.write("# id\tformat\tversion\tlevel\tmodule_mm\tnote\ttext_utf8_hex\n")
        for row in manifest:
            f.write("\t".join(row) + "\n")
    print(f"{len(pages)} pages, {len(manifest)} entries -> {out_dir}")


if __name__ == "__main__":
    main()
