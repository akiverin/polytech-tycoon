"""Draw the duty paramedic in the campus set's 36 × 52 pixel scale."""
from pathlib import Path
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusArt"
W, H = 36, 52


def draw():
    base = Image.open(ART / "student-1.png").convert("RGBA").crop((0, 4*H, W, 5*H))
    cel = Image.new("RGBA", (W, H))
    pen = ImageDraw.Draw(cel)
    # The legs keep the established gait and shaded outline of the campus sheet.
    for y in range(31, H):
        for x in range(12, 25):
            r, g, b, a = base.getpixel((x, y))
            if a:
                value = (r*3+g*6+b)//10
                palette = ("#383d43", "#425354", "#4d7372", "#77928a")
                ink = palette[min(3, value//50)] if y < 46 else ("#344744" if value < 85 else "#738578")
                pen.point((x, y), fill=ink)
    coat = [(15,14),(20,14),(24,16),(25,18),(26,26),(24,29),(25,36),(23,38),(14,38),
            (12,36),(13,28),(10,27),(10,23),(11,18),(13,16)]
    pen.polygon(coat, fill="#495450")
    pen.polygon([(15,15),(20,15),(23,17),(24,22),(23,31),(24,35),(22,37),(14,36),(14,29),
                 (13,24),(12,25),(11,23),(12,19)],fill="#abbcb2")
    pen.polygon([(14,17),(16,16),(18,20),(20,16),(22,16),(23,20),(22,25),(21,26),
                 (22,35),(18,36),(16,34),(14,35),(15,29),(13,23)],fill="#ecedce")
    pen.polygon([(16,15),(20,15),(18,21),(17,19)],fill="#368881")
    pen.line([(15,16),(15,19),(17,20),(16,21),(18,23)],fill="#93a99f")
    pen.line([(20,16),(21,18),(19,20),(20,21),(18,23),(18,34)],fill="#8da79b")
    pen.line([(23,18),(24,24),(23,27),(21,27)], fill="#d0dfcc")
    pen.line([(19,28),(22,28),(22,30),(20,31)], fill="#a5bbad")
    pen.rectangle((20,20,22,22),fill="#719d99")
    pen.line([(20,21),(22,21)],fill="#e1dec2")
    # Stethoscope, badge clip, patient clipboard and hand are drawn on separate planes.
    pen.line([(15,16),(14,18),(14,20),(16,22),(17,21)],fill="#485a59")
    pen.point((17,21), fill="#77938e")
    pen.line([(21,15),(22,17),(22,19)],fill="#515b55")
    pen.polygon([(9,17),(12,16),(17,25),(14,28),(8,19)],fill="#4f5149")
    pen.polygon([(10,18),(12,18),(16,24),(14,25)],fill="#cfa870")
    pen.line([(10,18),(12,18),(15,23)],fill="#f7e9bf")
    pen.line([(12,24),(14,25),(14,26)],fill="#b57f57")
    pen.line([(13,24),(15,25)],fill="#edbf89")
    cel.alpha_composite(base.crop((0,0,W,15)),(0,0))
    # A two-frame glance at the clipboard keeps feet, head and silhouette still.
    checked = cel.copy()
    d = ImageDraw.Draw(checked)
    d.point((11,19),fill="#9a956f")
    d.line([(13,24),(15,24)], fill="#e1b182")
    atlas=Image.new("RGBA",(W*2,H))
    atlas.paste(cel,(0,0))
    atlas.paste(checked,(W,0))
    atlas.save(ART / "campus-medic.png",optimize=True)


def kit_icon():
    kit = Image.new("RGBA", (36,36))
    p = ImageDraw.Draw(kit)
    p.polygon([(2,14),(6,10),(24,8),(32,12),(34,15),(34,26),(30,30),(10,32),(3,28)],fill="#202f43")
    p.polygon([(4,15),(9,12),(24,10),(30,13),(26,16),(10,19)],fill="#88e3be")
    p.line([(6,15),(14,13),(23,12)], fill="#fbf4c8", width=2)
    p.polygon([(4,17),(10,21),(11,29),(5,26)], fill="#296c79")
    p.polygon([(11,20),(29,15),(32,15),(32,25),(29,28),(12,30)], fill="#398a89")
    p.polygon([(12,21),(29,17),(30,18),(29,25),(13,28)], fill="#53b7a3")
    p.line([(11,28),(27,25)],fill="#79cfac")
    p.polygon([(17,20),(20,19),(20,17),(23,16),(23,18),(26,17),(26,20),(23,21),(23,24),(20,25),(20,22),(17,23)],fill="#f7e9bc")
    p.line([(11,12),(11,8),(13,6),(20,5),(23,7),(23,10)], fill="#26394a",width=3)
    p.line([(12,9),(14,7),(20,6),(21,7)],fill="#b1ceb5")
    p.line([(7,17),(10,18),(10,21)],fill="#e1ae65",width=2)
    p.line([(29,14),(30,14),(30,16)],fill="#edc781")
    kit.save(ART / "clinic-kit.png",optimize=True)


if __name__=="__main__":
    draw()
    kit_icon()
