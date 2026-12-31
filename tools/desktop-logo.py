#!/usr/bin/env python3
"""Draws PKForge Desktop's logo and icons: PKForge's own logo, by spritedmistery, on a computer's screen. Needs Pillow."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PACK = os.path.join(ROOT, "src/PKForge.Desktop/Packaging")
LIGHT, MID, DARK = (66, 191, 232, 255), (39, 137, 205, 255), (20, 18, 29, 255)
SCREEN, LINE, GLARE = (22, 44, 92, 255), (31, 62, 122, 255), (45, 84, 154, 255)


def mark():
    """The logo, one pixel to each of its own."""
    art = Image.open(os.path.join(ROOT, "src/PKForge.App/Resources/UI/logo/default.png")).convert("RGBA")
    art = art.resize((art.width // 4, art.height // 4), Image.NEAREST)
    return art.crop(art.getbbox())


def block(d, x0, y0, x1, y1, fill, cut):
    """A box whose corners are stepped."""
    for i in range(cut + 1):
        d.rectangle((x0 + i, y0 + cut - i, x1 - i, y1 - cut + i), fill=fill)


def icon():
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    # The stand, then the monitor over it: a dark outline, the case in the logo's two blues, the screen.
    block(d, 14, 56, 49, 62, DARK, 1)
    d.rectangle((16, 58, 47, 59), fill=LIGHT)
    d.rectangle((16, 60, 47, 60), fill=MID)
    d.rectangle((24, 50, 39, 58), fill=DARK)
    d.rectangle((26, 50, 37, 59), fill=MID)
    d.rectangle((26, 54, 37, 59), fill=LIGHT)
    block(d, 0, 1, 63, 53, DARK, 3)
    block(d, 1, 2, 62, 52, MID, 2)
    block(d, 1, 2, 62, 50, LIGHT, 2)
    block(d, 3, 4, 60, 48, DARK, 1)
    d.rectangle((4, 5, 59, 47), fill=SCREEN)
    for x in range(7, 60, 8):
        d.line((x, 5, x, 47), fill=LINE)
    for y in range(8, 48, 8):
        d.line((4, y, 59, y), fill=LINE)
    for i in range(5):
        d.line((5 + i, 14 - i, 5 + i, 14 - i), fill=GLARE)
        d.line((5 + i, 11 - i, 5 + i, 11 - i), fill=GLARE)
    art = mark()
    im.alpha_composite(art, (32 - art.width // 2, 26 - art.height // 2))
    return im


def small():
    """For 16 to 32 pixels, where the whole logo would be a blur: the monitor with the logo's ring in it."""
    im = Image.new("RGBA", (32, 32))
    d = ImageDraw.Draw(im)
    block(d, 8, 27, 23, 31, DARK, 1)
    d.rectangle((9, 28, 22, 30), fill=LIGHT)
    d.rectangle((13, 24, 18, 29), fill=LIGHT)
    block(d, 0, 0, 31, 26, DARK, 2)
    block(d, 1, 1, 30, 25, LIGHT, 1)
    d.rectangle((3, 3, 28, 23), fill=SCREEN)
    turned = mark()
    turned = turned.resize((16, 19), Image.NEAREST)
    im.alpha_composite(turned, (8, 4))
    return im


# The name's letters, drawn by hand: every stroke is two pixels, and a K's arms step one pixel at a time.
NAME = {
    "P": "#######. ######## ##....## ##....## ##....## ######## #######. ##...... ##...... ##...... ##......",
    "K": "##....## ##...### ##..###. ##.###.. #####... ####.... #####... ##.###.. ##..###. ##...### ##....##",
    "F": "####### ####### ##..... ##..... ######. ######. ##..... ##..... ##..... ##..... ##.....",
    "o": "....... ....... ....... .#####. ####### ##...## ##...## ##...## ##...## ####### .#####.",
    "r": "...... ...... ...... ##.### ###### ###... ##.... ##.... ##.... ##.... ##....",
    "g": "....... ....... ....... .###### ####### ##...## ##...## ##...## ####### .###### .....## ####### ######.",
    "e": "....... ....... ....... .#####. ####### ##...## ####### ####### ##..... ####### .######",
}
TAG = {
    "D": "####. #...# #...# #...# #...# #...# ####.",
    "E": "##### #.... #.... ####. #.... #.... #####",
    "S": ".#### #.... #.... .###. ....# ....# ####.",
    "K": "#...# #..#. #.#.. ##... #.#.. #..#. #...#",
    "T": "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#..",
    "O": ".###. #...# #...# #...# #...# #...# .###.",
    "P": "####. #...# #...# ####. #.... #.... #....",
}


def write(d, letters, text, x, y, step, fill, grow=(0, 0, 0, 0)):
    """Writes text and says where it ends."""
    for letter in text:
        rows = letters[letter].split()
        for r, row in enumerate(rows):
            for c, dot in enumerate(row):
                if dot == "#":
                    d.rectangle((x + c * step - grow[0], y + r * step - grow[1], x + (c + 1) * step - 1 + grow[2], y + (r + 1) * step - 1 + grow[3]), fill=fill)
        x += (len(rows[0]) + 1) * step
    return x - step


def banner(art):
    im = Image.new("RGBA", (260, 76))
    im.alpha_composite(art, (4, 6))
    d = ImageDraw.Draw(im)
    write(d, NAME, "PKForge", 78, 5, 3, DARK, (1, 1, 2, 2))
    end = write(d, NAME, "PKForge", 78, 5, 3, (255, 255, 255, 255))
    right = write(d, TAG, "DESKTOP", 84, 53, 2, DARK) + 5
    block(d, 77, 48, right + 1, 71, DARK, 1)
    block(d, 78, 49, right, 70, LIGHT, 1)
    write(d, TAG, "DESKTOP", 84, 53, 2, DARK)
    return im.crop((0, 0, end + 6, 76))


def big(im, side):
    """Whole steps where they fit; the rest is taken down from a larger one."""
    if side % im.width == 0:
        return im.resize((side, side), Image.NEAREST)
    up = im.resize((im.width * 16, im.height * 16), Image.NEAREST)
    return up.resize((side, side), Image.LANCZOS)


art, tiny = icon(), small()
faces = {s: big(tiny if s <= 32 else art, s) for s in (16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024)}
faces[256].save(os.path.join(PACK, "pkforge.png"))
faces[256].save(os.path.join(ROOT, "src/PKForge.Desktop/pkforge.ico"), sizes=[(s, s) for s in (16, 20, 24, 32, 40, 48, 64, 128, 256)],
                append_images=[faces[s] for s in (16, 20, 24, 32, 40, 48, 64, 128)])
faces[1024].save(os.path.join(PACK, "pkforge.icns"), append_images=[faces[s] for s in (32, 64, 128, 256, 512)])
docs = os.path.join(ROOT, "docs/images")
faces[512].save(os.path.join(docs, "logo-desktop.png"))
wide = banner(art)
wide.resize((wide.width * 5, wide.height * 5), Image.NEAREST).save(os.path.join(docs, "logo-desktop-banner.png"))
