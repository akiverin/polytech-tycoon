from pathlib import Path

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusArt"
WIDTH, HEIGHT = 24, 17
INK = "#332635"
BREEDS = [
    ("#AB5B35", "#DF9450", "#FFD282", "#FFF0CA", "#BD5957"),
    ("#484053", "#69667A", "#9793A1", "#D1B89A", "#65A2AD"),
    ("#895646", "#BA8065", "#DFB18C", "#FFF1DB", "#5E9D84"),
]


def dog(breed, view, step):
    shadow, coat, highlight, white, collar = BREEDS[breed]
    pixel = Image.new("RGBA", (WIDTH, HEIGHT))
    draw = ImageDraw.Draw(pixel)
    walk = [-1, 0, 1, 0][step]
    rise = 0 if breed == 0 else 1
    head = 1 if breed in (0, 1) else 0
    if view == 0:
        body = 10 - rise
        draw.line([(7, body), (5, body - 1), (3, body - 4 + walk), (3, body - 5 + walk)], fill=INK, width=3)
        draw.line([(6, body - 1), (4, body - 3 + walk)], fill=white if breed == 2 else highlight, width=1)
        for x, swing in ((8, walk), (11, -walk), (14, -walk), (17, walk)):
            foot = x + swing
            draw.polygon([(x - 1, body + 1), (x + 1, body + 1), (foot + 1, 15), (foot - 2, 15),
                          (foot - 2, 14), (x - 2, body + 2)], fill=INK)
            draw.line([(x, body + 2), (foot, 14)], fill=shadow if x in (11, 14) else white, width=1)
        draw.polygon([(5, body), (7, body - 3), (12, body - 3), (15, body - 4), (19, body - 3),
                      (19, body + 1), (16, body + 4), (8, body + 4), (5, body + 2)], fill=INK)
        draw.polygon([(6, body), (8, body - 2), (15, body - 2), (18, body - 3),
                      (18, body + 1), (15, body + 3), (8, body + 3), (6, body + 2)], fill=coat)
        draw.line([(7, body + 1), (11, body + 2), (16, body + 2)], fill=shadow, width=1)
        draw.line([(8, body - 1), (13, body - 1)], fill=highlight, width=1)
        if breed in (0, 2):
            draw.polygon([(11, body + 1), (15, body), (17, body - 1), (17, body + 1),
                          (16, body + 3), (12, body + 3)], fill=white)
        if breed == 2:
            draw.rectangle((8, body - 3, 10, body - 1), fill=shadow)
            draw.point((13, body + 1), fill=coat)
        top = body - 8 - head
        if head:
            draw.polygon([(14, top + 5), (14, top + 1), (15, top), (18, top + 4), (19, top + 1),
                          (21, top + 2), (21, top + 6)], fill=INK)
            draw.polygon([(15, top + 4), (15, top + 1), (17, top + 4)], fill=highlight)
            draw.polygon([(19, top + 4), (20, top + 2), (20, top + 5)], fill=shadow)
        draw.polygon([(14, body - 5), (17, body - 6), (19, body - 6), (21, body - 4), (23, body - 4),
                      (23, body - 2), (21, body), (16, body), (14, body - 2)], fill=INK)
        draw.polygon([(15, body - 5), (19, body - 5), (20, body - 4), (21, body - 3),
                      (22, body - 2), (20, body - 1), (16, body - 1), (15, body - 2)], fill=coat)
        draw.rectangle((19, body - 3, 21, body - 2), fill=white)
        draw.point((18, body - 4), fill=INK)
        draw.point((17, body - 5), fill=highlight)
        if not head:
            draw.polygon([(15, body - 5), (17, body - 5), (17, body - 2), (16, body), (14, body - 1)], fill=shadow)
            draw.line([(15, body - 5), (15, body - 2)], fill=coat, width=1)
        draw.line([(15, body - 1), (16, body), (17, body + 1)], fill=collar, width=1)
    else:
        body = 11 - rise
        x = 12 + walk
        draw.line([(x + 3, body), (x + 5, body - 2), (x + 5 + walk, body - 4)], fill=INK, width=3)
        draw.point((x + 5 + walk, body - 4), fill=white)
        for foot, y in ((x - 3, 15 + walk), (x + 2, 15 - walk)):
            draw.rectangle((foot, body + 1, foot + 2, y), fill=INK)
            draw.line([(foot + 1, body + 2), (foot + 1, y - 1)], fill=white, width=1)
        draw.polygon([(x - 4, body - 2), (x + 3, body - 2), (x + 4, body + 1),
                      (x + 2, body + 3), (x - 2, body + 3), (x - 4, body + 1)], fill=INK)
        draw.rectangle((x - 2, body - 1, x + 2, body + 2), fill=coat)
        top = body - 8 - head
        if head:
            draw.polygon([(x - 5, top + 1), (x - 4, top), (x - 1, top + 5), (x + 1, top + 4),
                          (x + 4, top), (x + 5, top + 1), (x + 4, top + 8), (x - 4, top + 8)], fill=INK)
            for s in (-1, 1):
                draw.line([(x + s * 4, top + 2), (x + s * 3, top + 6)], fill=highlight, width=1)
        draw.rounded_rectangle((x - 5, body - 6, x + 5, body + 1), radius=2, fill=INK)
        draw.rounded_rectangle((x - 4, body - 5, x + 4, body), radius=2, fill=coat)
        draw.line([(x - 2, body - 5), (x + 1, body - 5)], fill=highlight, width=1)
        if not head:
            for s in (-1, 1):
                draw.rectangle((x + s * 4 - 1, body - 5, x + s * 4 + 1, body - 1), fill=shadow)
        if view == 1:
            draw.rectangle((x - 2, body - 2, x + 2, body), fill=white)
            draw.rectangle((x - 1, body - 2, x, body - 2), fill=INK)
            draw.point((x - 3, body - 3), fill=INK)
            draw.point((x + 2, body - 3), fill=INK)
        draw.line([(x - 2, body + 1), (x + 2, body + 1)], fill=collar, width=1)
    return pixel


sheet = Image.new("RGBA", (4 * WIDTH, 9 * HEIGHT))
for breed in range(3):
    for direction in range(3):
        for frame in range(4):
            sheet.paste(dog(breed, direction, frame), (frame * WIDTH, (breed * 3 + direction) * HEIGHT))
sheet.save(ART / "campus-dogs.png")
