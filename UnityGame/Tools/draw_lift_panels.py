"""Original 1-bit-print-inspired cabin inlays. One texel is a single designed pixel."""
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[1] / "Assets/Floors/Resources/Plans/LiftInlays.png"
atlas = Image.new("RGB", (128, 64))


def print_room():
    im = Image.new("RGB", (64, 40), "#efd6a5")
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 63, 2), fill="#be915d")
    d.rectangle((0, 35, 63, 39), fill="#c59c6c")
    # Two-colour registration target and a deckle-edged hillside of paper.
    d.ellipse((35, -8, 63, 20), fill="#cc7651")
    d.rectangle((36, 16, 63, 17), fill="#d4885b")
    d.polygon([(0, 25), (11, 22), (21, 22), (32, 18), (44, 18),
               (52, 14), (63, 14), (63, 34), (0, 34)], fill="#e1bb84")
    for x, y, w in [(2, 6, 8), (2, 8, 5), (53, 26, 7), (56, 28, 4)]:
        d.line((x, y, x + w, y), fill="#b68e64")
    # Offset press, ink well, paired rollers and a sheet threading through the feed.
    ink, teal, light = "#344e54", "#4b7977", "#97b8a4"
    d.polygon([(4, 31), (7, 29), (10, 29), (10, 18), (13, 14), (18, 14),
               (22, 18), (22, 27), (42, 27), (44, 29), (55, 29), (55, 32),
               (48, 32), (47, 35), (9, 35), (9, 33), (4, 33)], fill=ink)
    d.rectangle((10, 29, 42, 31), fill=teal)
    d.polygon([(12, 27), (12, 19), (15, 16), (18, 17), (20, 20), (20, 27)], fill=teal)
    d.rectangle((14, 19, 16, 25), fill=light)
    d.rectangle((23, 16, 38, 21), fill=ink)
    d.rectangle((24, 16, 37, 17), fill="#aa6248")
    d.rectangle((26, 18, 36, 19), fill="#dd9061")
    for x, y, radius in [(23, 23, 6), (38, 22, 5)]:
        d.ellipse((x-radius, y-radius, x+radius, y+radius), fill=ink)
        d.ellipse((x-radius+2, y-radius+1, x+radius-1, y+radius-2), fill=teal)
        d.line((x-2, y-3, x+2, y-3), fill=light)
        d.rectangle((x-1, y-1, x, y), fill="#d6b77f")
    d.polygon([(26, 26), (35, 24), (43, 24), (48, 19), (58, 19),
               (58, 21), (50, 21), (45, 28), (36, 28), (29, 30)], fill=ink)
    d.polygon([(27, 26), (35, 24), (43, 24), (48, 19), (58, 19),
               (57, 20), (49, 20), (44, 26), (35, 26), (29, 28)], fill="#fff0bd")
    d.line((9, 35, 48, 35), fill="#6a7464")
    return im


def drawing_room():
    im = Image.new("RGB", (64, 40), "#365c65")
    d = ImageDraw.Draw(im)
    for x in range(3, 64, 8):
        d.line((x, 0, x, 39), fill="#3c6870")
    for y in range(3, 40, 8):
        d.line((0, y, 63, y), fill="#3c6870")
    # Construction circle, projection axes and dimension bars behind the compass.
    d.ellipse((14, 13, 48, 33), outline="#6b9d96")
    d.line((5, 24, 53, 24), fill="#568b8c")
    d.line((32, 6, 32, 35), fill="#568b8c")
    for x, y in [(5, 5), (57, 5), (5, 33)]:
        d.line((x-2, y, x+2, y), fill="#99b3a0")
        d.line((x, y-2, x, y+2), fill="#99b3a0")
    # Warm brass instrument with split tips and a light left bevel.
    d.polygon([(29, 5), (35, 5), (37, 11), (46, 31), (46, 35), (43, 34),
               (33, 17), (31, 17), (21, 33), (18, 36), (18, 31), (27, 11)], fill="#293d4b")
    d.polygon([(29, 10), (34, 11), (21, 32), (18, 34), (20, 29)], fill="#dab47d")
    d.polygon([(32, 12), (35, 10), (44, 29), (44, 32), (41, 28)], fill="#bd7753")
    d.line((30, 12, 20, 30), fill="#fae2a6")
    d.line((35, 13, 43, 29), fill="#e5b178")
    d.rectangle((25, 21, 39, 22), fill="#b79a72")
    d.rectangle((31, 20, 33, 23), fill="#e9c88d")
    d.rectangle((30, 2, 33, 7), fill="#e9bc83")
    d.ellipse((26, 6, 36, 15), fill="#283f4b")
    d.ellipse((27, 6, 35, 13), fill="#dd9c65")
    d.rectangle((30, 8, 32, 10), fill="#f3d9a0")
    for x in range(48, 61, 3):
        d.line((x, 33, x, 31 if x%2==0 else 32), fill="#c1c6a5")
    d.line((48, 34, 61, 34), fill="#c1c6a5")
    return im


def floor_tile(second):
    dimg = Image.new("RGB", (64, 24), "#718d89")
    d = ImageDraw.Draw(dimg)
    d.rectangle((1, 1, 62, 22), fill="#ccd0ae")
    d.rectangle((3, 3, 60, 20), fill="#496d72")
    d.rectangle((5, 5, 58, 18), fill="#899e91")
    # Offset terrazzo chips. Deliberately keep the centre readable from the floor view.
    for i in range(21):
        x, y = 6+(i*19)%50, 6+(i*7)%12
        d.line((x, y, x+(i%3), y), fill=("#a5b3a0", "#728e88")[i%2])
    for offset in (-4, 0, 4):
        d.line((27, 13+offset//2, 31, 9+offset//2), fill="#e9d39f")
        d.line((31, 9+offset//2, 35, 13+offset//2), fill="#e9d39f")
    d.line((10, 2, 53, 2), fill="#d79c68" if not second else "#73ac9f")
    return dimg


for index, graphic in enumerate((print_room(), drawing_room())):
    atlas.paste(graphic, (64*index, 0))
    atlas.paste(floor_tile(index == 1), (64*index, 40))
atlas.save(OUT, optimize=True)
