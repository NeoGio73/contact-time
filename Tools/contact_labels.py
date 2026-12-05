"""Draws Contact Time's label sheet: Assets/ContactTime/Textures/contact_labels.png.

Eight square cells, four across and two down, numbered left to right and top to bottom from 0.
ContactSceneBuilder.Bsl1.cs puts cell N on a bottle or a bin by that number: keep the two in step.
Run:  python Tools/contact_labels.py [output.png]     (needs Pillow and a DejaVu Sans Bold font)
"""
import sys
from PIL import Image, ImageDraw, ImageFont

CELL = 512
COLS, ROWS = 4, 2
# (lines of the name, the small line under it, the colour of the band across the top)
LABELS = [
    (["ETHANOL", "70%"], "ethanol in water", (38, 110, 190)),
    (["ETHANOL", "95%"], "ethanol", (70, 76, 84)),
    (["BLEACH"], "sodium hypochlorite", (222, 170, 20)),
    (["QUAT"], "quaternary ammonium", (40, 140, 90)),
    (["HYDROGEN", "PEROXIDE"], "in water", (150, 82, 40)),
    (["DETERGENT"], "for cleaning", (200, 90, 130)),
    (["LAB WASTE"], "for the autoclave", (196, 40, 40)),
    (["WATER"], "deionized", (90, 170, 220)),
]
FONT_BOLD = ["DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "arialbd.ttf"]
FONT_PLAIN = ["DejaVuSans.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "arial.ttf"]


def font(names, size):
    for n in names:
        try:
            return ImageFont.truetype(n, size)
        except OSError:
            pass
    raise SystemExit("No font found: install DejaVu Sans")


def fit(draw, text, names, width, start):
    size = start
    while size > 10:
        f = font(names, size)
        if draw.textlength(text, font=f) <= width:
            return f
        size -= 2
    return font(names, 10)


def main(out):
    sheet = Image.new("RGB", (COLS * CELL, ROWS * CELL), (255, 255, 255))
    d = ImageDraw.Draw(sheet)
    for i, (lines, small, band) in enumerate(LABELS):
        x0, y0 = (i % COLS) * CELL, (i // COLS) * CELL
        d.rectangle([x0, y0, x0 + CELL - 1, y0 + CELL - 1], fill=(250, 250, 247))
        d.rectangle([x0, y0, x0 + CELL - 1, y0 + 96], fill=band)
        d.rectangle([x0 + 3, y0 + 3, x0 + CELL - 4, y0 + CELL - 4], outline=(60, 62, 66), width=6)
        inner = CELL - 56
        fonts = [fit(d, t, FONT_BOLD, inner, 150) for t in lines]
        size = min(f.size for f in fonts)
        f = font(FONT_BOLD, size)
        line_h = int(size * 1.12)
        top = y0 + 96 + (CELL - 96 - 84 - line_h * len(lines)) // 2
        for k, t in enumerate(lines):
            w = d.textlength(t, font=f)
            d.text((x0 + (CELL - w) / 2, top + k * line_h), t, font=f, fill=(20, 22, 26))
        fs = fit(d, small, FONT_PLAIN, inner, 44)
        w = d.textlength(small, font=fs)
        d.text((x0 + (CELL - w) / 2, y0 + CELL - 78), small, font=fs, fill=(60, 62, 66))
    sheet.save(out)
    print("wrote", out, sheet.size)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/ContactTime/Textures/contact_labels.png")
