"""Four seamless pigment masks sharing one texture sample at game scale."""
from math import cos, sin, tau
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw

SIZE = 64
OUT = Path(__file__).resolve().parents[1] / "Assets/Floors/Resources/Plans/surface-finishes.png"
rng = Random(9348)
paint, oak, stone, twill = [Image.new("L", (SIZE, SIZE), 128) for _ in range(4)]


def stroke(tile, x, y, offsets, tone):
    for dx, dy in offsets:
        tile.putpixel(((x+dx) % SIZE, (y+dy) % SIZE), tone)


# Satin enamel. Shallow brush marks travel together; an occasional pair of
# light/dark steps catches the edge of a chip without turning it into rust.
for _ in range(160):
    x, y = rng.randrange(SIZE), rng.randrange(SIZE)
    span = rng.choice((2, 4, 5, 7))
    stroke(paint, x, y, [(i, 0) for i in range(span)], rng.choice((91, 109, 145, 161)))
for _ in range(17):
    x, y = rng.randrange(SIZE), rng.randrange(SIZE)
    stroke(paint, x, y, [(0, 0), (1, 0), (2, 1)], 188)
    stroke(paint, x, y, [(0, 1), (1, 1)], 74)

# Quarter-sawn oak. Unequally spaced growth lines fork around two small knots.
for y in range(SIZE):
    for x in range(SIZE):
        grain = y + 1.65*sin(tau*x/SIZE + sin(tau*y/SIZE)) + .63*cos(2*tau*x/SIZE)
        phase = grain % 8
        tone = 71 if phase < 1 else 162 if phase < 2 else 115 if phase > 6 else 140
        oak.putpixel((x, y), tone)
d = ImageDraw.Draw(oak)
for x, y in ((18, 19), (45, 50)):
    d.polygon([(x-8,y),(x-3,y-2),(x+3,y-2),(x+8,y),(x+2,y+2),(x-4,y+2)], fill=95)
    d.line([(x-5,y),(x-1,y-1),(x+3,y)], fill=172)
    d.line([(x-2,y),(x+1,y)], fill=63)

# Terrazzo and precast concrete. Alternate dark aggregate and chalk flecks.
for _ in range(260):
    shape = rng.choice(([(0,0)], [(0,0),(1,0)], [(0,0),(1,0),(0,1)]))
    stroke(stone, rng.randrange(SIZE), rng.randrange(SIZE), shape, rng.choice((45, 87, 105, 163, 205)))

# A narrow herringbone at the scale of a sewn seat or an awning.
for y in range(SIZE):
    for x in range(SIZE):
        direction = 1 if (x//8)%2 == 0 else -1
        twill.putpixel((x,y), (76, 115, 155, 171)[(x+direction*y)%4])
Image.merge("RGBA", (paint, oak, stone, twill)).save(OUT, optimize=True)
