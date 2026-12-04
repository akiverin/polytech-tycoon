"""Draw Polytech Tycoon's original pixel wordmark with oblique letter extrusions."""

from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusArt"
SIZE = (286, 142)
GLYPHS = {
    "P": ["11110", "11001", "11001", "11110", "11000", "11000", "11000"],
    "O": ["01110", "11011", "11011", "11011", "11011", "11011", "01110"],
    "L": ["11000", "11000", "11000", "11000", "11000", "11000", "11111"],
    "Y": ["11011", "11011", "11011", "01110", "00100", "01110", "01110"],
    "T": ["11111", "11111", "01110", "01110", "01110", "01110", "01110"],
    "E": ["11111", "11000", "11000", "11110", "11000", "11000", "11111"],
    "C": ["01111", "11000", "11000", "11000", "11000", "11000", "01111"],
    "H": ["11011", "11011", "11011", "11111", "11011", "11011", "11011"],
    "N": ["11001", "11101", "11101", "11011", "11011", "11011", "11001"],
}


def letter_mask(word, y_start, pixel_width, pixel_height):
    mask = Image.new("L", SIZE)
    draw = ImageDraw.Draw(mask)
    width = (len(word) * 6 - 1) * pixel_width
    left = (SIZE[0] - width - 7) // 2
    for index, letter in enumerate(word):
        for row, pattern in enumerate(GLYPHS[letter]):
            shear = (6 - row) // 2 * 2
            for column, pixel in enumerate(pattern):
                if pixel == "1":
                    x = left + (index * 6 + column) * pixel_width + shear
                    y = y_start + row * pixel_height
                    draw.rectangle((x, y, x + pixel_width - 1, y + pixel_height - 1), fill=255)
    return mask


def shift(mask, dx, dy):
    moved = Image.new("L", SIZE)
    moved.paste(mask, (dx, dy))
    return moved


def layer(output, mask, color):
    output.paste(color, (0, 0, *SIZE), mask)


def render_letters(output, face, palette, side, bevel):
    depth = [shift(face, round(step * .72), step) for step in range(1, 12)]
    shape = face.copy()
    for slice_mask in depth:
        shape = ImageChops.lighter(shape, slice_mask)
    layer(output, shift(shape.filter(ImageFilter.MaxFilter(5)), 1, 3), (10, 21, 33, 187))
    layer(output, shape.filter(ImageFilter.MaxFilter(5)), (21, 31, 47, 255))
    for index in reversed(range(len(depth))):
        color = side[0 if index < 3 else 1 if index < 8 else 2]
        layer(output, depth[index], color)

    crest = face.getbbox()
    tone = Image.new("RGBA", SIZE)
    draw = ImageDraw.Draw(tone)
    for y in range(crest[1], crest[3]):
        fraction = (y - crest[1]) / (crest[3] - crest[1])
        color = palette[0 if fraction < .29 else 1 if fraction < .66 else 2]
        draw.line((0, y, SIZE[0], y), fill=color)
    output.paste(tone, (0, 0), face)
    layer(output, ImageChops.subtract(face, shift(face, -2, -2)), bevel)
    layer(output, ImageChops.subtract(face, shift(face, 1, 2)), (255, 252, 218, 255))


def main():
    logo = Image.new("RGBA", SIZE)
    cool = ((77, 156, 139, 255), (40, 105, 113, 255), (37, 69, 92, 255))
    render_letters(logo, letter_mask("TYCOON", 66, 7, 8),
                   ((255, 222, 141, 255), (251, 196, 100, 255), (240, 156, 73, 255)),
                   cool, (187, 105, 60, 255))
    render_letters(logo, letter_mask("POLYTECH", 8, 5, 6),
                   ((255, 242, 197, 255), (246, 221, 175, 255), (232, 198, 139, 255)),
                   cool, (195, 154, 104, 255))
    logo.save(ART / "title-logo.png", optimize=True)


if __name__ == "__main__":
    main()
