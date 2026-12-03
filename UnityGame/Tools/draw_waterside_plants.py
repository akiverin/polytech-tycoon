"""Draw the campus flowerbeds, reeds and pond birds on the game's native pixel grid."""
from math import hypot
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

SIZE = 48
ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusArt"
LEAF = ("#394946", "#496149", "#648259", "#98a669")
SAGE = ("#474d50", "#5a746a", "#7d9684", "#b9bd96")
COPPER = ("#523e45", "#88554c", "#b87a50", "#d0a063")


def leaf(d, base, tip, width, colors):
    x, y = base
    dx, dy = tip[0] - x, tip[1] - y
    length = max(1, hypot(dx, dy))
    px, py = -dy / length * width, dx / length * width
    def point(t, across):
        return round(x + dx*t + px*across), round(y + dy*t + py*across)
    d.polygon([base, point(.26, .62), point(.42, 1), point(.66, .72), tip,
               point(.72, -.64), point(.45, -.92), point(.25, -.59)], fill=colors[0])
    d.polygon([point(.1, 0), point(.45, .68), point(.64, .48), point(.91, 0),
               point(.59, -.43), point(.38, -.52)], fill=colors[1])
    d.line([point(.18, 0), point(.51, .38), point(.80, .16)], fill=colors[2])
    if width > 2:
        d.line([point(.50, .58), point(.68, .39)], fill=colors[3])


def aster(d, x, y, shades, large):
    deep, petal, lit, pollen = shades
    extent = 5 if large else 4
    for dx, dy in [(-1, -3), (2, -3), (4, -1), (extent, 1), (3, 3),
                   (0, 4), (-3, 3), (-extent, 1), (-4, -1)]:
        d.line((x, y, x + dx, y + dy), fill=deep, width=3)
        d.line((x, y, x + dx, y + dy - 1), fill=petal, width=2)
        if dy <= 0:
            d.point((x + dx, y + dy - 1), fill=lit)
    d.ellipse((x-2, y-1, x+2, y+1), fill=deep)
    d.line((x-1, y-1, x+1, y-1), fill=pollen)


def marigold(d, x, y):
    d.polygon([(x-5,y-1),(x-4,y-4),(x-1,y-4),(x+1,y-5),(x+4,y-3),
               (x+5,y),(x+3,y+3),(x,y+4),(x-3,y+3)], fill="#944d38")
    d.polygon([(x-4,y-1),(x-3,y-3),(x,y-3),(x+1,y-4),(x+4,y-2),
               (x+3,y+1),(x+1,y+2),(x-2,y+2)], fill="#df853c")
    for dx, dy in [(-3,-2),(0,-3),(2,-1),(-1,0)]:
        d.line((x+dx,y+dy,x+dx+1,y+dy),fill="#f7bd54")
    d.line((x-2,y-3,x-1,y-3),fill="#ffe49a")


def border(kind):
    im = Image.new("RGBA", (SIZE,SIZE))
    d = ImageDraw.Draw(im)
    rng = Random(340 + kind)
    tips = [[(10,19),(24,8),(37,15)], [(8,19),(21,12),(37,10)],
            [(7,23),(24,12),(40,22)], [(10,20),(26,16),(40,13)]][kind]
    base = (24,46)
    for i, tip in enumerate(tips):
        x,y = tip
        mid = ((x+24)//2, y+10)
        d.line((base,mid,tip),fill=LEAF[0],width=2)
        d.line((mid,tip),fill=LEAF[2])
        for sign in (-1,1):
            leaf(d,mid,(mid[0]+sign*(5+i),mid[1]-5-i),1.7,LEAF)
    for i in range(21):
        a = i%2*2-1
        leaf(d,(24+rng.randint(-6,6),rng.randint(38,46)),
             (24+a*rng.randint(3,22),rng.randint(22,39)),rng.uniform(1.7,3.8),
             (SAGE if kind==1 else COPPER if kind==3 and i%3==0 else LEAF))
    for i,(x,y) in enumerate(tips):
        if kind==0:
            if i==0:
                d.polygon([(x-3,y),(x-2,y-2),(x+1,y-2),(x+3,y),(x+2,y+2),(x-1,y+3)],fill="#a65839")
                d.line((x-2,y,x,y-1,x+1,y-1),fill="#ed9e44",width=2)
                d.point((x-1,y-1),fill="#f7c973")
            else:
                marigold(d,x,y)
        elif kind==1:
            for j in range(5):
                d.line((x,y+7-j*2,x+(-1 if j%2 else 1)*(3-j//2),y+5-j*2),fill="#65596f",width=3)
                d.point((x+(-1 if j%2 else 1)*(3-j//2),y+4-j*2),fill="#c9aac9")
        else:
            palette = ("#945240","#df924d","#f8c56d","#693f39") if kind==2 else ("#914c59","#d18b89","#f1b7a3","#ecc588")
            aster(d,x,y,palette,i==1)
    return im


def wet_grass(kind):
    im=Image.new("RGBA",(SIZE,SIZE));d=ImageDraw.Draw(im);rng=Random(72+kind)
    for i in range(18):
        x=rng.randint(11,35);dx=rng.randint(-15,15);top=rng.randint(7,32)
        d.polygon([(x-2,46),(x-2+dx//4,30),(x+dx,top),(x+dx//2,33),(x+1,46)],
                  fill=["#456958","#697e4d","#888d50","#ad9f57"][i%4])
        d.line((x-1,42,x+dx//4,30,x+dx,top),fill=["#6e905c","#87a46c","#b3b76d","#d6bd78"][i%4])
    for x,y,tip in [(15,43,3),(34,44,46)]:
        bend=(x+(tip-x)//2,27+kind*3)
        d.polygon([(x-2,y),bend,(tip,26+kind*3),(tip,27+kind*3),(bend[0]+1,bend[1]+2),(x+1,y)],fill="#6e824e")
        d.line([(x-1,y-2),bend,(tip,26+kind*3)],fill="#a6aa6a")
    for i,(x,y) in enumerate(([(9,12),(26,4),(36,13)] if kind==0 else [(15,6),(32,13)])):
        d.line((x+3,45,x+2,28,x,y),fill="#544e42",width=2)
        d.line((x+3,45,x+2,28),fill="#ad9d60")
        if kind==0:
            d.line((x,y,x+1,y+6),fill="#6b4c39",width=3)
            d.line((x-1,y+1,x,y+4),fill="#b0834f")
            d.point((x,y-2),fill="#6b6147")
        else:
            for j in range(6):
                side=1 if j%2 else -1
                d.line((x,y+j*2,x+side*(2+j//2),y+j*2-3),fill="#dfbe7d",width=2)
                d.point((x+side*(2+j//2),y+j*2-4),fill="#f2d89b")
    return im


def mallard(female):
    im=Image.new("RGBA",(SIZE,SIZE));d=ImageDraw.Draw(im)
    # Pin-tail, curved breast, and a stepped reflection along the waterline.
    d.polygon([(3,29),(11,32),(17,31),(26,30),(29,26),(35,25),(39,29),
               (39,35),(36,39),(28,42),(16,42),(9,40),(7,36)],fill="#494944")
    d.polygon([(5,31),(14,34),(25,32),(31,28),(36,29),(38,33),(36,37),
               (29,40),(17,41),(11,38)],fill="#a98867" if female else "#c1bba4")
    d.polygon([(24,34),(29,28),(35,27),(38,31),(36,36),(31,38)],fill="#966b4b" if female else "#99634a")
    d.polygon([(8,33),(18,32),(26,32),(28,35),(20,38),(11,36)],fill="#7a624b" if female else "#7c8278")
    d.line((11,34,17,34,21,33),fill="#d5b789")
    d.line((15,36,21,36,24,34),fill="#597585")
    d.line((16,37,21,37),fill="#e1cf9f")
    if female:
        for x,y in [(15,34),(18,33),(20,35),(30,32),(32,35),(11,36)]:
            d.point((x,y),fill="#553f3b")
    d.polygon([(28,29),(27,24),(28,20),(32,18),(36,19),(38,22),(37,27),(34,30)],fill="#564c41" if female else "#334e48")
    d.polygon([(29,25),(29,21),(32,20),(35,20),(37,23),(35,27),(31,28)],fill="#b29870" if female else "#437569")
    d.line((30,21,33,20,35,21),fill="#dbbd88" if female else "#77a08a")
    if female:d.line((29,24,34,23,36,23),fill="#6b5244")
    else:d.line((28,29,30,30,34,30),fill="#eddfb4",width=2)
    d.polygon([(36,24),(42,25),(44,27),(37,28),(35,26)],fill="#6d5537")
    d.line((37,25,42,26),fill="#dfb556")
    d.point((35,23),fill="#2a3736")
    return im


frames=[border(i) for i in range(4)]+[wet_grass(0),wet_grass(1),mallard(False),mallard(True)]
atlas=Image.new("RGBA",(SIZE*len(frames),SIZE))
for i,im in enumerate(frames):atlas.paste(im,(i*SIZE,0))
atlas.save(ART/'waterside-botany.png')
