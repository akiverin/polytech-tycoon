"""Paint the tiled roof membrane and equipment faces at native pixel resolution."""
from math import cos, sin, tau
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusModel"


def membrane():
    # Welded roofing felt has broad overlapping laps and sparse mineral flecks.
    image = Image.new("RGB", (128, 128))
    d = ImageDraw.Draw(image)
    rng = Random(1340)
    for row, base in enumerate(("#898A7E", "#909084", "#8B8D82", "#898B80")):
        y = 32 * row
        d.rectangle((0, y, 127, y + 31), fill=base)
        seam = (13 + row * 53) % 128
        d.line((seam, y + 1, seam, y + 30), fill="#797F76")
        d.line((seam + 1, y + 2, seam + 1, y + 30), fill="#9A9B8C")
        for _ in range(77):
            x = rng.randrange(128)
            z = y + rng.randrange(2, 31)
            d.line((x, z, x + rng.choice((0, 1, 2, 4)), z),
                   fill=rng.choice(("#898B7F", "#929487", "#84877C", "#969789")))
        d.line((0, y, 127, y), fill="#747D75")
        d.line((0, y + 1, 127, y + 1), fill="#97998A")
    # Two heat-welded repair patches, subdued enough to remain quiet at overview scale.
    for x, y, w in [(27, 21, 12), (91, 83, 7)]:
        d.rectangle((x, y, x + w, y + 4), fill="#7E8379")
        d.line((x + 1, y + 1, x + w - 1, y + 1), fill="#96988B")
        d.line((x + 3, y + 2, x + w, y + 2), fill="#8C8D81")
    image.save(ART / "surface15.png", optimize=True)


def equipment():
    im = Image.new("RGB", (128, 96), "#FBFBF5")
    d = ImageDraw.Draw(im)

    # Axial impeller in its own collar. The fan and wire guard are both pixel ink.
    d.rectangle((0, 0, 63, 63), fill="#899B92")
    for inset, fill in ((2, "#485A5B"), (4, "#BAC1A7"), (6, "#788C86"),
                        (8, "#344E56"), (9, "#243E49")):
        d.ellipse((inset, inset, 63 - inset, 63 - inset), fill=fill)
    def rotor(r, angle):
        return round(31.5 + r*cos(angle)), round(31.5 + r*sin(angle))
    for k in range(5):
        phase = k * tau / 5 + .18
        blade = [rotor(r, phase + a) for r, a in
                 ((4, -.30), (11, -.26), (18, -.56), (21, -.72),
                  (21, -.13), (18, .16), (12, .39), (5, .47))]
        d.polygon(blade, fill="#7E9A98")
        d.line(blade[1:4], fill="#A9B7A7", width=2)
    for radius in (13, 19, 23):
        d.ellipse((32-radius, 32-radius, 31+radius, 31+radius), outline="#536D70")
    for k in range(4):
        a = tau*k/4 + .68
        d.line((rotor(5, a), rotor(22, a)), fill="#85988C", width=1)
    d.ellipse((26, 26, 37, 37), fill="#324C52")
    d.ellipse((28, 27, 36, 35), fill="#B7BFAA")
    d.rectangle((31, 29, 33, 32), fill="#D6CEAA")
    for x in (4, 57):
        for y in (4, 57):
            d.rectangle((x, y, x+2, y+2), fill="#566967")

    # The service side is deliberately asymmetric: coils, latch, then isolator.
    d.rectangle((64, 0, 127, 31), fill="#9DAA9F")
    d.rectangle((66, 3, 104, 27), fill="#455A5D")
    for y in range(6, 25, 4):
        d.line((68, y, 102, y), fill="#9CAB9E")
        d.line((68, y+1, 101, y+1), fill="#687F7E")
    d.line((107, 2, 107, 28), fill="#758981")
    d.rectangle((109, 9, 111, 14), fill="#41585A")
    d.rectangle((116, 6, 123, 13), fill="#E4CB8D")
    d.polygon(((120,7),(117,11),(120,11),(119,13),(122,9),(120,9)), fill="#60594D")
    d.rectangle((117, 18, 123, 24), fill="#AE694B")
    d.rectangle((118, 18, 122, 19), fill="#CC9267")
    d.line((65, 1, 126, 1), fill="#C5C8B2")
    d.line((64, 29, 127, 29), fill="#6F8482")

    # Intake and heritage skylight share the cooler metals of the campus facade.
    d.rectangle((64, 32, 127, 63), fill="#84958E")
    d.rectangle((66, 35, 125, 60), fill="#42585F")
    for x in range(69, 125, 5):
        d.line((x, 37, x, 58), fill="#8A9B93", width=2)
        d.line((x+1, 38, x+1, 58), fill="#687A79")
    d.rectangle((0, 64, 63, 95), fill="#5D8287")
    d.polygon(((0,67),(28,67),(9,81),(0,81)), fill="#88A4A0")
    d.polygon(((37,66),(54,66),(20,92),(4,92)), fill="#709798")
    d.polygon(((47,65),(53,65),(36,78),(31,78)), fill="#9BB4A7")
    d.rectangle((2, 89, 61, 93), fill="#55777C")
    d.line((1, 65, 62, 65), fill="#BCD0B6")
    d.line((1, 94, 62, 94), fill="#445E67")
    im.putpixel((126, 94), (255, 255, 255))
    im.save(ART / "roof-equipment.png", optimize=True)


if __name__ == "__main__":
    membrane()
    equipment()
