"""Repaint the 16-pixel swatches used by the seven imported campus props."""
from math import sin, tau
from pathlib import Path
from random import Random

from PIL import Image, ImageColor

# Swatch addresses are baked into the models. Each row keeps its original hues.
ROWS = (
    "243937 313c3b 405452 375d51 416f68 708977 a8ba9c 87945c",
    "5e6f45 a5a85d 538b99 356877 7e99aa 9bb9ba c3d2c7 944b40",
    "b66c58 d1907c e1a589 805c41 5c4436 ac794f ca985e e1b979",
    "bf893e e4b85c ffdb91 fff4da e8d9ba b7ae93 cec2a2 7f8272",
    "d8cfb3 405765 647983 a65e41 695461 cd7871 e5a292",
)
WOOD = {19, 20, 21, 22, 23, 35}
CANVAS = {5, 6, 7, 8, 9, 17, 18, 27, 28, 36, 37, 38}
MINERAL = {29, 30, 31, 32}
image = Image.new("RGB", (128, 128))
for row, values in enumerate(ROWS):
    for col, value in enumerate(values.split()):
        key = 8*row + col
        rng = Random(1977 + key)
        rgb = ImageColor.getrgb("#" + value)
        for y in range(16):
            for x in range(16):
                noise = rng.choice((-2, 0, 0, 1, 2))
                if key in WOOD:
                    grain = (y + 1.4*sin(tau*x/16 + sin(tau*y/16) + key)) % 6
                    relief = -17 if grain < 1 else 9 if grain < 2 else 1
                elif key in CANVAS:
                    twill = (x + (y if (x//4) % 2 else -y)) % 4
                    relief = (-7, 0, 5, 2)[twill]
                elif key in MINERAL:
                    relief = rng.choice((-13, -4, 0, 0, 0, 3, 10))
                else:
                    # Small paired highlights on enamel and brushed metal.
                    stroke = (x - 3*y - key) % 13
                    relief = 9 if y % 5 == 1 and stroke < 4 else -7 if y % 5 == 2 and stroke < 3 else 0
                image.putpixel((16*col+x, 16*row+y),
                               tuple(max(0, min(255, v + relief + noise)) for v in rgb))
output = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusProps/polytech-palette.png"
image.save(output, optimize=True)
