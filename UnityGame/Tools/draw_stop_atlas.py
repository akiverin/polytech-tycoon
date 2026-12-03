"""Paint the Pryanishnikova stop furniture atlas at its native pixel resolution."""
from pathlib import Path
from PIL import Image, ImageDraw

out = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusModel/street-stop.png"
atlas = Image.new("RGBA", (128, 128), "#34494b")
ink = ImageDraw.Draw(atlas)
cream, teal, outline = "#f3deb1", "#367a78", "#293e49"

# Six-pixel Cyrillic enamel lettering. One nameplate is shared by the two directions.
letters = {
    "П": ("1111","1001","1001","1001","1001","1001"),
    "Р": ("1110","1001","1110","1000","1000","1000"),
    "Я": ("0111","1001","0111","0101","1001","1001"),
    "Н": ("1001","1001","1111","1001","1001","1001"),
    "И": ("1001","1001","1011","1101","1001","1001"),
    "Ш": ("10101","10101","10101","10101","10101","11111"),
    "К": ("1001","1010","1100","1010","1001","1001"),
    "О": ("0110","1001","1001","1001","1001","0110"),
    "В": ("1110","1001","1110","1001","1001","1110"),
    "А": ("0110","1001","1111","1001","1001","1001"),
}

def lettering(x, y, word, color):
    for letter in word:
        bitmap = letters[letter]
        for j, row in enumerate(bitmap):
            for i, pixel in enumerate(row):
                if pixel == "1":
                    ink.point((x+i, y+j), fill=color)
        x += len(bitmap[0]) + 1

# A dark porcelain name strip with the amber bee-line used on the modern canopy.
ink.rectangle((0,0,95,13), fill="#344e53")
ink.line((0,0,95,0),fill="#a9beb0")
ink.line((0,12,95,12),fill="#203c45")
ink.rectangle((2,2,13,10),fill="#e1af67")
ink.rectangle((4,4,11,7),fill=outline)
ink.rectangle((5,5,7,6),fill="#b5cfc4")
ink.rectangle((9,5,10,6),fill="#b5cfc4")
ink.point([(5,8),(10,8)],fill=outline)
lettering(19,3,"ПРЯНИШНИКОВА",cream)
ink.line((84,8,90,8),fill="#839d92")

# Black-ink pictograms designed in pixels, including the tram's diamond current collector.
def flag(x, tram):
    bg = "#386d91" if tram else teal
    ink.rectangle((x,18,x+23,45), fill=bg)
    ink.rectangle((x+1,19,x+22,43), outline="#90afab")
    ink.rectangle((x+3,21,x+20,39), fill=cream)
    if tram:
        ink.line([(x+7,25),(x+11,22),(x+16,25),(x+12,27),(x+7,25)],fill=outline)
    y = 28 if tram else 26
    ink.rectangle((x+6,y,x+17,35), fill=outline)
    ink.rectangle((x+8,y-1,x+15,y), fill=outline)
    ink.rectangle((x+7,y+1,x+10,y+3),fill="#9dc1bd")
    ink.rectangle((x+12,y+1,x+16,y+3),fill="#c9ded0")
    ink.point([(x+7,34),(x+16,34)],fill="#ffc16a")
    if tram:
        ink.line((x+7,37,x+16,37),fill=outline)
        ink.point([(x+9,36),(x+14,36)],fill=outline)
    else:
        ink.line((x+7,36,x+9,36),fill=outline)
        ink.line((x+14,36,x+16,36),fill=outline)
    ink.rectangle((x+5,41,x+11,41),fill="#efd197")
    ink.rectangle((x+13,41,x+18,41),fill="#b6cebf")
flag(0,False)
flag(26,True)

# A schematic of the actual lakeside campus: the diagonal street and tramway, the two wings and water.
ink.rectangle((54,17,95,72),fill="#d7ccaa")
ink.rectangle((55,18,94,24),fill="#3b6569")
ink.rectangle((57,20,61,22),fill="#f1ca83")
ink.line((64,21,88,21),fill="#d1dfc7")
ink.rectangle((56,26,93,61),fill="#afbc8c")
ink.polygon([(57,55),(69,49),(78,50),(87,46),(93,47),(93,61),(57,61)],fill="#639ca3")
ink.line([(56,54),(68,48),(78,49),(87,45),(93,46)],fill="#ecddb5",width=2)
ink.polygon([(73,35),(82,31),(90,32),(90,35),(83,34),(75,38)],fill="#b3735b")
ink.line([(73,34),(82,30),(91,31)],fill="#e5aa79")
ink.line([(76,28),(80,27),(86,27)],fill="#8d6856",width=2)
ink.line([(59,26),(62,36),(65,42),(67,52),(69,59)],fill="#f3ddb0",width=4)
ink.line([(59,26),(62,36),(65,42),(67,52),(69,60)],fill="#b26a4d")
for x,y in [(61,32),(63,38),(66,47),(68,55)]:
    ink.rectangle((x-1,y-1,x+1,y+1),fill=outline)
    ink.point((x,y),fill=cream)
for x,y in [(60,64),(60,68),(77,64)]:
    ink.rectangle((x-2,y-1,x,y),fill=teal)
    ink.line((x+2,y,x+10,y),fill="#948c77")
# Draw the transparent frit directly into glass: broad steps catch light, darker at the bottom.
glass=Image.new("RGBA",(26,40),(145,191,181,64))
g=ImageDraw.Draw(glass)
g.polygon([(1,23),(24,9),(24,12),(1,26)], fill=(205,224,193,111))
g.polygon([(1,28),(24,14),(24,15),(1,29)], fill=(191,218,200,76))
g.rectangle((0,32,25,39),fill=(83,132,132,90))
for x in range(2,26,4):
    g.rectangle((x,24,x+1,24),fill=(236,217,170,165))
atlas.paste(glass,(99,18))

# Folded zinc trays. Long ribs and a few offset patina blocks read when the camera orbits.
steel=("#568282","#588384","#517e80","#557d7e")
for y in range(48):
    for x in range(128):
        fill=steel[((x//22)*5+(y//13)*3)%len(steel)]
        ink.point((x,y+80),fill=fill)
for x in [9,31,53,75,97,119]:
    ink.line((x,80,x,127),fill="#3f666c")
    ink.line((x+1,80,x+1,127),fill="#86a799")
    ink.line((x+2,83,x+2,103),fill="#71958d")
for x,y,w in [(4,14,4),(22,18,5),(38,8,9),(69,29,4),(87,39,9),(106,12,5)]:
    ink.line((x,80+y,x+w,80+y),fill="#71938c")
atlas.save(out,optimize=True)
