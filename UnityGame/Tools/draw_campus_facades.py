"""Repaint the campus façades and tram concrete at the game's native pixel scale."""
from math import cos, sin
from pathlib import Path
from random import Random

from PIL import Image, ImageColor, ImageDraw


ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusModel"

def rgb(hex_color, shift=0):
    return tuple(max(0, min(255, v + shift)) for v in ImageColor.getrgb("#" + hex_color))

def facade(index, width, clay, side, reverse, circuits, tile):
    rng = Random(index + 330)
    image = Image.new("RGB", (width, 284), rgb(clay))
    d = ImageDraw.Draw(image)
    margin = 4 if side else 2 if reverse else 7
    end = width - (4 if side else 5 if reverse else 2)
    # The lakeside wing has a broad blind end pier before the ribbon windows.
    if not side and not reverse:
        margin = 32
    d.rectangle((0, 0, width - 1, 2), fill=rgb(clay, -31))
    d.rectangle((0, 3, width - 1, 5), fill=rgb(clay, 10))
    for _ in range(width * 3):
        x, y = rng.randrange(width), rng.randrange(284)
        d.line((x, y, min(width - 1, x + rng.randrange(1, 3)), y),
               fill=rgb(clay, rng.choice((-8, -5, 4, 6, 8))))
    d.rectangle((2, 13, width - 3, 17), fill="#41454a")
    d.line((2, 18, width - 3, 18), fill=rgb(clay, 13))
    for x in range(5, width - 4, 14):
        d.line((x, 14, x, 16), fill="#62676a")

    palette = ("567084", "5f798e", "6e899a", "698394", "7993a1",
               "526c83", "71899b", "53697a", "8ba0aa")
    circuit = ImageDraw.Draw(circuits)
    for band in range(8):
        y = 24 + band * 33
        high = y + (22 if band < 7 else 17)
        if band == 7:
            d.rectangle((0, y - 5, width - 1, 283), fill="#9d9788")
            d.rectangle((margin - 1, y - 4, end + 1, 280), fill="#c6c3b4")
            for x in range(margin, end, 16):
                d.line((x, high + 2, x, 280), fill="#b3b0a4")
            d.line((0, 281, width - 1, 281), fill="#8e8b81")
        d.rectangle((margin - 1, y, end + 1, high), fill="#374b55")
        d.line((margin - 1, y - 1, end + 1, y - 1), fill=rgb(clay, -19))
        panes = []
        cursor = margin + 1
        while cursor < end - 2:
            pane_end = min(end, cursor + rng.choice((7, 9, 10, 12, 14)))
            panes.append((cursor, pane_end))
            paint = rng.choice(palette)
            d.rectangle((cursor, y + 1, pane_end, high - 1), fill=rgb(paint))
            d.rectangle((cursor, y + 3, pane_end, y + 7), fill=rgb(paint, 14))
            d.rectangle((cursor, high - 5, pane_end, high - 1), fill=rgb(paint, -13))
            if rng.randrange(6) < 3 and band < 7:
                curtain = rng.randint(2, 4)
                start = cursor if rng.randrange(2) else pane_end-curtain+1
                end_curtain = min(pane_end, start + curtain - 1)
                d.rectangle((start, y + 2, end_curtain, high - 2), fill=rgb(paint, 27))
                d.line((end_curtain, y + 3, end_curtain, high - 4), fill=rgb(paint, 8))
            if rng.randrange(5) == 1 and band < 7:
                for step in range(3):
                    x = cursor + step
                    d.line((x, y + 4 + step * 2, min(pane_end, x + 3), y + 4 + step * 2),
                           fill=rgb(paint, 33))
            d.line((pane_end + 1, y + 1, pane_end + 1, high - 1), fill="#a0aaac")
            cursor = pane_end + 2
        # A circuit crosses physical panes and their shared mullions at the same time.
        start, group = 0, 0
        while start < len(panes):
            remaining = len(panes) - start
            count = remaining if remaining <= 3 else 2 if remaining == 4 else 2 + (group + band + index) % 2
            seed = 26 + (group * 73 + band * 31 + index * 43) % 210
            x0, x1 = panes[start][0], panes[start + count - 1][1]
            circuit.line((tile * 312 + x0, band, tile * 312 + x1, band), fill=(seed, seed, seed))
            start += count
            group += 1
        d.line((margin - 1, high + 1, end + 1, high + 1), fill="#827b74")
        for x in range(11 + band % 2, width - 2, 38):
            if band < 7:
                d.line((x, high + 3, x, high + 7), fill=rgb(clay, -13))
    image.save(ART / f"surface{index}.png", optimize=True)

def photo_facades():
    """Daylight colour in RGB, emissive glass coverage in alpha on the photo model."""
    for texture, width, clay, bay_count in (
        (20, 312, "bf9485", 26), (21, 136, "b78d80", 11),
        (23, 312, "c49888", 26), (24, 136, "b38a7d", 11),
    ):
        wall = rgb(clay)
        image = Image.new("RGB", (width, 284), wall)
        glass = Image.new("L", image.size, 0)
        draw, mask = ImageDraw.Draw(image), ImageDraw.Draw(glass)
        ground_top = 240
        draw.rectangle((0, ground_top, width - 1, 283), fill="#d0ccbf")
        draw.line((0, ground_top, width - 1, ground_top), fill="#a3978a")
        draw.rectangle((0, 278, width - 1, 283), fill="#aba89c")
        for x in range(7, width, 15):
            draw.line((x, 261, x, 277), fill="#c1bdb1")

        margin = 4 if width < 200 else 6
        # The reflection spans a whole elevation, interrupted by separate sheets of glass.
        # Across the corner the end wall sees the shaded courtyard instead of the open sky.
        facing = -1 if texture in (21, 23) else 1
        pixels = image.load()
        for floor in range(8):
            lower = floor == 7
            y = 247 if lower else 8 + 34 * floor
            height = 11 if lower else 22
            draw.rectangle((margin - 1, y - 1, width - margin, y + height),
                           fill="#3c5059")
            draw.line((margin - 1, y + height + 1, width - margin, y + height + 1),
                      fill="#bcb8a9")
            draw.line((margin - 1, y + height + 2, width - margin, y + height + 2),
                      fill=rgb(clay, -19))
            for bay in range(bay_count):
                x0 = margin + round((width - 2*margin) * bay / bay_count)
                x1 = margin + round((width - 2*margin) * (bay+1) / bay_count) - 2
                tint = (bay * 13 + floor * 3 + texture) % 7 - 3
                for x in range(x0, x1+1):
                    along = facing*x + texture*61
                    crown = .97-.045*floor + .09*cos(along*.12) + .065*sin(along*.051)
                    for row in range(height):
                        down = (row+.5)/height
                        # Long oblique wedges of sky, softened into three pixel-art tones.
                        sky = (along + row*.68 + floor*7.5) % 119
                        gleam = 13 if sky < 19 else 6 if sky < 32 else 0
                        light = round(24*(1-down) + 10*cos(along*.023+floor*.16)) + gleam + tint
                        if width < 200: light -= 9
                        if lower: light -= 10
                        pane = (85+light, 119+light, 137+light)
                        if down >= crown:
                            depth = min(1., (down-crown)*9)
                            pane = tuple(round(v+(target-v)*(.28+.40*depth))
                                         for v,target in zip(pane,(56,81,83)))
                        if row == 0 or x == x0:
                            pane = tuple(v-11 for v in pane)
                        pixels[x,y+row] = pane
                mask.rectangle((x0, y, x1, y+height-1), fill=255)
                draw.line((x1+1, y, x1+1, y+height-1), fill="#a6b0ad")
                # Opening lights sit in pairs within larger runs of fixed glazing.
                if not lower and (bay + texture + floor//3) % 8 in (2, 3):
                    transom = y + 6
                    draw.line((x0, transom, x1, transom), fill="#819095")
                    mask.line((x0, transom, x1, transom), fill=0)
                    draw.line((x0+1, transom+1, x1, transom+1), fill="#506d7a")
                draw.point((x1+1,y+height), fill="#bcc3bb")
            if not lower:
                for x in range(margin+15, width-margin, 39):
                    draw.line((x, y+height+3, x, y+height+8), fill=rgb(clay, -5))
            # Folded aluminium drip sills catch the sun below each window ribbon.
            # Joints and the softer lower edge make each strip read as a projecting sill.
            for x in range(margin - 1, width - margin, 36):
                end = min(x + 33, width - margin)
                draw.line((x, y+height+1, end, y+height+1), fill="#d3c7ae")
                draw.line((x+1, y+height+2, end, y+height+2), fill=rgb(clay, -29))
            if not lower:
                for x in range(margin+15, width-margin-3, 39):
                    draw.line((x, y+height+4, x, y+height+8), fill=rgb(clay, -16))
                    draw.line((x+1, y+height+4, x+1, y+height+8), fill=rgb(clay, 8))
        # Rendered ground-storey panels and a few grilles are below all glazed openings.
        draw.line((0, 262, width-1, 262), fill="#ded7c3")
        for x in range(7, width, 15):
            draw.line((x, 263, x, 277), fill="#b7b2a7")
            draw.line((x+1, 264, x+1, 276), fill="#d9d4c7")
        for x in range(16 + texture % 3 * 15, width - 18, 90):
            draw.rectangle((x, 269, x+12, 275), fill="#b6b2a6")
            for y in (270, 272, 274):
                draw.line((x+1, y, x+11, y), fill="#7f8581")
            draw.line((x, 276, x+13, 276), fill="#ded7c3")
        image.putalpha(glass)
        image.save(ART / f"photo-{texture}.png", optimize=True)


def photo_masonry_and_roof():
    """Tileable red brickwork and folded standing-seam sheets on the second building."""
    size = 128
    masonry = Image.new("RGB", (size, size), "#986e5e")
    ink = ImageDraw.Draw(masonry)
    rng = Random(829)
    for row in range(8):
        offset = 16 * (row % 2)
        for column in range(4):
            shade = rng.choice((-12, -6, -3, 0, 4, 9, 12))
            y = row*16
            flecks = [(rng.randrange(2, 27), rng.randrange(3, 12), rng.randrange(2, 5)) for _ in range(6)]
            # Duplicate the last stretcher across the seam with identical imperfections.
            for wrap in (0, -size):
                x = 32*column+offset+wrap
                ink.rectangle((x, y, x+29, y+13), fill=rgb("ab5c48", shade))
                ink.line((x+2, y+1, x+26, y+1), fill=rgb("b16a52", shade))
                ink.line((x+1, y+13, x+27, y+13), fill=rgb("965141", shade))
                ink.line((x+30, y+1, x+30, y+13), fill="#795b4e")
                for a, b, w in flecks:
                    ink.line((x+a, y+b, x+a+w, y+b), fill=rgb("ab5c48", shade+(7 if b%2 else -8)))
                ink.line((x+13, y+15, x+22, y+15), fill="#b0846d")
    masonry.save(ART / "photo-27.png", optimize=True)

    roof = Image.new("RGB", (size, size), "#8e685f")
    ink = ImageDraw.Draw(roof)
    for col in range(4):
        x = col * 32
        base = ("90695f", "8b665e", "936d60", "8e685f")[col]
        ink.rectangle((x, 0, x+31, 127), fill=rgb(base))
        ink.rectangle((x, 0, x+1, 127), fill="#654b47")
        ink.line((x+2, 0, x+2, 127), fill="#ab8271")
        ink.line((x+3, 0, x+3, 127), fill="#997265")
        y = (33+41*col) % size
        ink.line((x+4, y, x+31, y), fill=rgb(base, -19))
        ink.line((x+5, y+1, x+31, y+1), fill=rgb(base, 8))
        for dy in (14, 77):
            ink.rectangle((x+3, dy, x+5, dy+1), fill="#aa8171")
            ink.point((x+5, dy), fill="#71574f")
        for _ in range(26):
            sx, sy = x + rng.randrange(5, 29), rng.randrange(118)
            ink.line((sx, sy, sx, sy+rng.randrange(2, 9)), fill=rgb(base, rng.choice((-4, -2, 2, 4))))
    roof.save(ART / "photo-28.png", optimize=True)

def brick():
    image = Image.new("RGB", (128, 128), "#8f6059")
    d = ImageDraw.Draw(image)
    rng = Random(213)
    for row in range(16):
        for x in range(-8 * (row % 2), 128, 16):
            shade = rng.choice((-11, -7, -3, 0, 3, 5, 8))
            y = row * 8
            d.rectangle((x, y, x + 14, y + 6), fill=rgb("a6675a", shade))
            d.line((x + 1, y + 1, x + 12, y + 1), fill=rgb("a6675a", shade+5))
            d.line((x + 4, y + 4, x + 6, y + 4), fill=rgb("a6675a", shade-4))
    image.save(ART / "campus-brick.png", optimize=True)

def street():
    image = Image.new("RGB", (128, 128), "#959795")
    d = ImageDraw.Draw(image)
    rng = Random(277)
    for _ in range(950):
        x,y = rng.randrange(128),rng.randrange(128)
        d.line((x, y, x + rng.randrange(1, 3), y), fill=rgb("959795", rng.randrange(-8, 8)))
    image.save(ART / "tram-concrete.png", optimize=True)

if __name__ == "__main__":
    circuits = Image.new("RGB", (4 * 312, 8))
    for tile, (i, width, color, side, reverse) in enumerate((
        (0, 312, "c2907f", False, False), (1, 136, "b18374", True, False),
        (3, 312, "b98374", False, True), (4, 136, "aa7f71", True, True),
    )):
        facade(i, width, color, side, reverse, circuits, tile)
    circuits.save(ART / "window-circuits.png", optimize=True)
    photo_facades()
    photo_masonry_and_roof()
    brick()
    street()
