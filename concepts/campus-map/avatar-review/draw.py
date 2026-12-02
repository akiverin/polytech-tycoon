"""Draw original Polytech portraits and animation cels. Requires Pillow."""
from dataclasses import dataclass
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageColor

ROOT = Path(__file__).parent
W, H = 36, 52
INK = '#30272b'
SKIN = ('f7caaa','eab18c','c68668','8d563f')

@dataclass(frozen=True)
class Character:
    name: str
    group: int
    jacket: str
    cut: str
    hair: str
    cap: str
    colour: str
    under: str
    prop: str
    build: int
    stature: int
    note: str
    tone: int = 0

PEOPLE = [
 Character('Лера',0,'parka','wide','bun','none','a54742','414f65','drawings',1,0,'Красная парка, высокий пучок и тубус с чертежами.'),
 Character('Миша',0,'vest','cargo','fade','beanie','ce903b','465c56','parts',2,1,'Вязаная шапка, жилет и ящик с деталями.',1),
 Character('Нина',0,'overalls','wide','braids','goggles','418384','4f4558','robot',0,-1,'Комбинезон, косы и робот со светодиодом.'),
 Character('Тимур',0,'bomber','cargo','curls','none','665782','3d5c64','laptop',1,2,'Кудри, широкий бомбер и ноутбук под рукой.',1),
 Character('Яна',0,'anorak','straight','bob','hood','2a7776','37384c','meter',0,1,'Анорак и измерительный прибор на ремне.'),
 Character('Даша',1,'coat','skirt','page','beret','7a4162','504155','portfolio',0,0,'Берет, складчатая юбка и папка с работами.'),
 Character('Федя',1,'cardigan','straight','sweep','glasses','47678a','606551','camera',1,1,'Синяя вязаная кофта, очки и фотоаппарат.'),
 Character('Ася',1,'poncho','boots','shag','none','bf723f','5f624f','sketchbook',1,-1,'Пончо, рыжие волосы и альбом для зарисовок.'),
 Character('Рома',1,'tracksuit','cargo','crop','headphones','2f7167','424754','recorder',0,2,'Наушники, спортивная куртка и рекордер.',1),
 Character('Соня',1,'bomber','wide','pony','visor','a45b76','444f68','vinyl',1,0,'Кепка, хвост и конверт с пластинкой.'),
 Character('Проф. Соколова',2,'blazer','skirt','silver','glasses','53677a','404957','books',0,1,'Седая прядь, жакет и стопка книг.'),
 Character('Преп. Орлов',2,'coat','straight','beard','scarf','797152','454558','briefcase',2,2,'Длинное пальто, борода, шарф и портфель.',1),
 Character('Преп. Белова',2,'cardigan','wide','bob','none','5d7c58','4b4754','tablet',1,0,'Кардиган с поясом, каре и планшет.'),
 Character('Преп. Громов',2,'blazer','straight','part','glasses','76534d','454a56','mug',1,2,'Твидовый пиджак, усы и кружка.'),
 Character('Ирина, библиотекарь',2,'vest','skirt','bun','ribbon','956b49','5b6265','book',0,-1,'Бант, тёплый жилет и книга с закладкой.'),
 Character('Олег, техник',3,'overalls','boots','fade','cap','545e77','454b59','toolbag',2,1,'Рабочий комбинезон, кепка и открытая сумка с инструментами.',1),
 Character('Аня, волонтёр',3,'parka','straight','braids','earmuffs','967438','4a5a58','tote',0,0,'Наушники от холода, длинные косы и холщовая сумка.'),
 Character('Кирилл, гребец',3,'raincoat','boots','curls','hood','a76c2e','4c545a','paddle',2,2,'Непромокаемая куртка, высокие сапоги и весло.'),
 Character('Вика, спортсменка',3,'tracksuit','shorts','pony','none','a74744','3d4d69','ball',0,0,'Спортивная форма, высокий хвост и мяч.'),
 Character('Паша, рыбак',3,'vest','boots','beard','bucket','65734d','524c57','fishing',2,0,'Панама, рыбацкий жилет и сложенная удочка.',1),
]

GROUPS = ('Инженеры', 'Дизайн и медиа', 'Преподаватели и библиотека', 'Службы, спорт и пруд')
HAIR = dict(bun='54332b',fade='2f292c',braids='3f2a29',curls='634233',bob='30262a',page='653d2f',sweep='4a3128',shag='9c502d',crop='302b36',pony='4b2d26',silver='6f6b72',beard='5e4d44',part='443038')
OUTER = { # shoulder, end width, hem distance, waist width
 'parka':(7,7,17,6), 'vest':(6,5,13,5), 'overalls':(6,5,14,5), 'bomber':(8,5,12,6),
 'anorak':(7,6,14,6), 'coat':(7,8,22,6), 'cardigan':(6,7,16,5), 'poncho':(7,10,14,8),
 'tracksuit':(6,5,13,5), 'blazer':(7,6,15,5), 'raincoat':(8,8,19,6),
}

def add(colour, amount):
    rgb = ImageColor.getrgb('#'+colour.removeprefix('#'))
    return tuple(max(0,min(255,c+amount)) for c in rgb)

class Cel:
    def __init__(self):
        self.im = Image.new('RGBA',(W,H))
        self.d = ImageDraw.Draw(self.im)

    def fill(self, points, colour, lit=-1, texture=1, outline=INK):
        """Shade only the interior of a hand-shaped integer polygon."""
        self.d.polygon(points, fill=add(colour,0), outline=outline)
        if not texture:
            return
        x0=min(x for x,y in points); x1=max(x for x,y in points)
        y0=min(y for x,y in points); y1=max(y for x,y in points)
        mask=Image.new('1',(W,H));ImageDraw.Draw(mask).polygon(points,fill=1,outline=0)
        width=max(1,x1-x0);height=max(1,y1-y0)
        pixels=self.im.load(); shape=mask.load()
        for y in range(max(y0,0),min(y1+1,H)):
            for x in range(max(x0,0),min(x1+1,W)):
                if not shape[x,y]:continue
                edge=(x-x0)/width if lit<0 else (x1-x)/width
                fleck=(x*17+y*11+x*y*3)%23
                shade=(20 if edge<.28 else 7 if edge<.49 else -15 if edge>.73 else -3)
                shade+=5 if (y-y0)/height<.35 else 0
                shade+=(-9 if fleck<4 else 8 if fleck>19 else 0) * texture
                pixels[x,y]=(*add(colour,shade),255)

    def line(self, points, colour, width=1): self.d.line(points,fill=colour,width=width)
    def box(self,x,y,w,h,colour,border=None): self.d.rectangle((x,y,x+w-1,y+h-1),fill=colour,outline=border)
    def pix(self,x,y,colour): self.d.point((x,y),fill=colour)


def boot(c,x,y,side,outfit):
    toe=2*side
    c.fill([(x-2,y-2),(x+2,y-2),(x+2+max(0,toe),y-1),(x+2+max(0,toe),y+1),
            (x-2+min(0,toe),y+1),(x-2+min(0,toe),y)],'59423a' if outfit in ('boots','skirt') else '424347')
    sole='#ab8a62' if outfit in ('boots','skirt') else '#c7b598'
    c.line([(x-1+min(toe,0),y),(x+1+max(toe,0),y)],sole)


def leg(c,hip,knee,ankle,cloth,cut,side,skin,far):
    x,y=hip;k,l=knee;a,b=ankle
    fat=2 if cut in ('wide','cargo','overalls') else 1
    colour=skin if cut in ('shorts','skirt') else cloth
    colour=('%02x%02x%02x'%add(colour,-15)) if far else colour
    c.fill([(x-2-fat,y),(x+2+fat,y),(k+1+fat,l),(a+1+fat,b),(a-1-fat,b),(k-1-fat,l+1)],colour)
    if cut in ('shorts','skirt'):
        c.line([(a-1,b-4),(a+1,b-4)],'#ae875b' if cut=='skirt' else '#dfd2b7')
    if cut=='boots':
        top=b-6
        c.fill([(a-3,top),(a+2,top),(a+2,b),(a-3,b)],'5b493d')
    elif cut=='cargo':c.box(k-1,l-4,3,3,add(cloth,10),'#3c3b39')
    boot(c,a,b,side,cut)


def head(c,p,x,y,d,blink):
    hair=HAIR[p.hair]; skin=SKIN[p.tone]
    profile=d in ('left','right'); back=d=='back'
    side=-1 if d=='left' else 1
    face=side*2 if profile else -1
    size=5+(p.build==2); bx=x+face
    if p.hair in ('braids','shag','pony','page'):
        trail=x-side*5 if profile else x+5
        c.fill([(trail-3,y+1),(trail+1,y+1),(trail+2,y+7),(trail+1,y+13 if p.hair!='page' else y+8),
                (trail-1,y+14 if p.hair=='braids' else y+10),(trail-3,y+9)],hair)
        if p.hair=='braids' and not profile:
            c.fill([(x-5,y+4),(x-3,y+6),(x-3,y+14),(x-5,y+15),(x-6,y+11)],hair)
            c.pix(x-4,y+12,'#b49458'); c.pix(trail,y+11,'#b49458')
    if p.cap=='hood':
        c.fill([(x-8,y+7),(x-8,y-1),(x-5,y-6),(x+3,y-7),(x+7,y-3),(x+8,y+3),(x+6,y+9),(x-5,y+9)],p.colour,texture=1)
    if not back:
        c.fill([(x-4,y-2),(x+3,y-3),(bx+size-1,y),(bx+size,y+3),(bx+size-1,y+6),
                (bx+1,y+9),(bx-3,y+8),(bx-size+1,y+5),(x-5,y+2)],skin,-1,0,'#'+SKIN[3])
        c.line([(bx-2,y+2),(bx-2,y+4),(bx,y+6)],'#fbd0ac' if not p.tone else '#f1b895')
        c.line([(bx+1,y+7),(bx+3,y+6)],'#be765d')
        if profile:
            eye=x+side*4;c.pix(eye,y+2,'#432f2b');c.pix(eye,y+3,INK if not blink else '#a97867')
            c.pix(x+side*7,y+4,'#d89572');c.pix(x-side*3,y+4,'#f3af89')
        else:
            for eye in (bx-2,bx+3):
                c.pix(eye,y+2,INK);c.pix(eye,y+3,'#b57b66' if blink else '#433137')
            c.pix(bx,y+4,'#c27d61');c.pix(bx-3,y+5,'#dc9171');c.pix(bx+4,y+5,'#dc9171')
        if p.hair=='beard':
            c.fill([(bx-4,y+5),(bx-1,y+7),(bx+3,y+5),(bx+4,y+8),(bx+2,y+10),(bx-2,y+9)],hair,texture=0)
        elif p.hair=='part': c.line([(bx,y+6),(bx+2,y+6)],'#5a3b31')
    crown=[(x-size-1,y+2),(x-size,y-2),(x-3,y-5),(x+2,y-6),(x+size-1,y-4),(x+size+1,y-1),(x+size,y+1)]
    if p.hair=='curls':crown=[(x-7,y+1),(x-7,y-2),(x-5,y-2),(x-5,y-5),(x-2,y-5),(x-1,y-7),(x+2,y-6),(x+4,y-6),(x+4,y-4),(x+7,y-3),(x+7,y+2)]
    if back:fringe=[(x+size,y+4),(x+3,y+8),(x-4,y+7),(x-size,y+4)]
    elif profile:fringe=[(x+size,y+1),(bx-2*side,y),(bx-4*side,y+3),(x-side*4,y+6),(x-side*6,y+4)] if side==1 else [(x+size,y+5),(x+1,y+6),(bx+3,y+2),(x-4,y),(x-6,y+1)]
    else:fringe=[(x+size,y+4),(x+3,y+1),(x+1,y-1),(x-3,y+2),(x-5,y+3)]
    if p.hair=='fade' and not back:fringe=[(x+size,y+1),(x+3,y-1),(x-3,y),(x-5,y+3)]
    if p.hair=='sweep' and not back:fringe=[(x+size,y+1),(x+1,y+2),(x-2,y+4),(x-4,y+1),(x-size,y+4)]
    c.fill(crown+fringe,hair)
    c.line([(x-4,y-2),(x-2,y-4),(x+2,y-4),(x+4,y-3)],add(hair,32))
    c.pix(x-3,y-1,add(hair,45));c.pix(x+2,y-2,add(hair,19))
    if p.hair=='bun':
        c.fill([(x-6,y-4),(x-8,y-7),(x-7,y-10),(x-4,y-11),(x-1,y-9),(x-1,y-6),(x-4,y-4)],hair)
        c.pix(x-5,y-9,add(hair,39))
    if p.cap in ('cap','visor','beanie','beret','bucket'):
        cap={'cap':'596358','visor':'926252','beanie':'855235','beret':'a3584c','bucket':'a69366'}[p.cap]
        if p.cap=='beret':outline=[(x-7,y-3),(x-6,y-6),(x-1,y-8),(x+5,y-7),(x+8,y-4),(x+6,y-1),(x-6,y)]
        elif p.cap=='beanie':outline=[(x-6,y),(x-6,y-4),(x-3,y-8),(x+2,y-9),(x+6,y-5),(x+6,y),(x-2,y+1)]
        else:outline=[(x-6,y-1),(x-4,y-6),(x+3,y-7),(x+6,y-4),(x+6,y+1),(x-6,y+1)]
        c.fill(outline,cap)
        if p.cap in ('cap','visor') and not back:
            c.fill([(x-5,y),(x+5,y-1),(x+side*9,y+1),(x+side*6,y+3),(x-5,y+2)],cap,texture=0)
        if p.cap=='bucket':c.line([(x-7,y),(x+8,y-1)],'#cab081',2)
        if p.cap=='beanie':
            for stripe in range(-4,5,2):c.line([(x+stripe,y-3),(x+stripe,y-1)],add(cap,28))
        c.pix(x-2,y-6,add(cap,40))
    if p.cap in ('goggles','earmuffs','headphones'):
        band='#d9b17c' if p.cap!='headphones' else '#8291a3'
        c.line([(x-6,y),(x-5,y-5),(x-2,y-7),(x+3,y-7),(x+6,y-5),(x+7,y-1)],INK,2)
        c.line([(x-4,y-5),(x,y-7),(x+4,y-6)],band)
        c.box(x-7,y-1,4,6,band,INK);c.box(x+5,y-1,3,6,band,INK)
        if p.cap=='goggles':
            c.box(x-3,y-4,4,3,'#83baae',INK);c.box(x+2,y-4,4,3,'#83baae',INK)
    if p.cap=='glasses' and not back:
        c.line([(bx-5,y+1),(bx+5,y+1)],'#554236')
        c.box(bx-4,y+1,4,4,None,INK);c.box(bx+1,y+1,4,4,None,INK)
        c.pix(bx-3,y+2,'#f3dec2');c.pix(bx+2,y+2,'#e1c49f')
    if p.cap=='ribbon':
        c.fill([(x-6,y-6),(x-9,y-9),(x-12,y-8),(x-10,y-4),(x-6,y-5),(x-4,y-1),(x-2,y-2),(x-3,y-6)],'939860',texture=0)


def sleeve(c,shoulder,elbow,hand,colour,skin,far=False):
    sx,sy=shoulder;ex,ey=elbow;hx,hy=hand
    tone=('%02x%02x%02x'%add(colour,-20)) if far else colour
    c.fill([(sx-2,sy),(sx+1,sy-1),(ex+2,ey-1),(hx+1,hy-2),(hx-2,hy),(ex-2,ey+1),(sx-2,sy+3)],tone)
    c.fill([(hx-2,hy-3),(hx+1,hy-3),(hx+1,hy),(hx,hy+1),(hx-2,hy)],skin,texture=0,outline='#825744')
    c.pix(hx-1,hy-2,add(skin,18))


def accessory(c,kind,x,y,back,action,frame):
    if back:
        c.fill([(x-6,y-3),(x-4,y-7),(x+3,y-7),(x+6,y-5),(x+6,y+3),(x+4,y+5),(x-4,y+5),(x-6,y+3)],'655046')
        c.box(x-3,y,7,4,'#a37b52',INK);c.pix(x+2,y+1,'#e3b577');return
    if action=='eat':
        if frame in (0,3):
            c.fill([(x-7,y-2),(x+6,y-2),(x+5,y+2),(x-4,y+2)],'ad8b59',texture=0)
            c.box(x-3,y-3,5,2,'#dfa46c');c.pix(x+1,y-3,'#8b9b52')
        else:
            c.box(x-2,y-1,4,3,'#e1b273',INK);c.pix(x+1,y-1,'#aa5345')
        return
    if kind in ('drawings','paddle','fishing'):
        x=max(10,min(x,24 if kind=='fishing' else 27))
        length={'drawings':16,'paddle':24,'fishing':24}[kind]
        dx=5 if kind!='fishing' else 8
        c.line([(x-4,y+4),(x+dx,y-length+4)],INK,3)
        c.line([(x-4,y+3),(x+dx,y-length+5)],'#b59165' if kind!='drawings' else '#c8b9a2')
        if kind=='paddle':c.fill([(x-7,y+2),(x-4,y+2),(x-3,y+4),(x-5,y+9),(x-8,y+8),(x-9,y+6)],'c9955d',texture=0)
        if kind=='fishing':c.line([(x+dx,y-length+4),(x+dx+2,y-length+2),(x+dx+1,y-length+7)],'#b5a68e')
    elif kind in ('briefcase','parts','toolbag','tote'):
        shade={'briefcase':'74513e','parts':'63828a','toolbag':'896247','tote':'c5ac85'}[kind]
        c.fill([(x-6,y-1),(x+5,y-2),(x+6,y+3),(x+4,y+6),(x-5,y+6),(x-6,y+3)],shade)
        c.line([(x-3,y-1),(x-3,y-4),(x+2,y-4),(x+2,y-1)],INK);c.box(x-1,y+1,2,2,'#d4ad67',INK)
        if kind=='parts':c.line([(x-5,y+2),(x-3,y+2)],'#edbb68');c.pix(x+4,y,'#b8d5c3')
        if kind=='toolbag':c.line([(x+2,y+1),(x+3,y-5)],'#aaa9a1');c.box(x+3,y-6,3,2,'#c47857',INK)
        if kind=='tote':c.line([(x-2,y+3),(x,y+1),(x+2,y+3)],'#8b7854')
    elif kind in ('portfolio','laptop','sketchbook','vinyl','tablet','books','book'):
        small=kind in ('book','tablet','sketchbook'); width=4 if small else 6
        tone=dict(portfolio='71554b',laptop='526275',sketchbook='ddbd84',vinyl='79658a',tablet='689593',books='924b4f',book='587e59')[kind]
        if kind=='laptop' and action=='signature':
            c.fill([(x-6,y-7),(x+6,y-6),(x+4,y),(x-5,y)],'596b7c',texture=0)
            c.box(x-4,y-5,8,4,'#99c5ba',INK);c.line([(x-6,y+1),(x+6,y+1)],'#ab9fa3',2)
        else:
            c.fill([(x-width,y-4),(x+width,y-5),(x+width,y+4),(x-width,y+5)],tone)
            c.line([(x-width+1,y+3),(x+width-1,y+2)],'#ead2a8' if kind!='laptop' else '#a2aab5')
            c.line([(x-2,y-2),(x+1,y-2)],add(tone,38))
        if kind=='books':c.line([(x-5,y),(x+5,y-1)],'#b4a488');c.pix(x+3,y+1,'#d1af65')
        if kind=='book':c.pix(x+1,y+4,'#d68060')
        if kind=='vinyl':c.d.ellipse((x-2,y-3,x+3,y+2),fill='#442f4e');c.pix(x,y-1,'#d09978')
    elif kind in ('robot','camera','meter','recorder'):
        c.box(x-4,y-4,8,7,'#647477' if kind=='robot' else '#555464',INK)
        c.line([(x-3,y-3),(x+2,y-3)],'#aab6ab')
        if kind=='robot':
            c.box(x-3,y+2,2,2,'#b18c64',INK);c.box(x+1,y+2,2,2,'#b18c64',INK)
            c.line([(x+1,y-4),(x+1,y-7)],INK);c.pix(x+1,y-7,'#dc8456');c.pix(x-2,y-2,'#9bedd0');c.pix(x+1,y-2,'#9bedd0')
        elif kind=='camera':
            c.d.ellipse((x-2,y-3,x+3,y+2),fill='#233342',outline='#9e8d75');c.pix(x,y-1,'#94b9b1')
        else:
            c.box(x-2,y-2,4,2,'#9fc284' if kind=='meter' else '#bd926e');c.pix(x+1,y+1,'#d4c585')
    elif kind=='ball':
        c.d.ellipse((x-4,y-5,x+4,y+3),fill='#be7043',outline=INK)
        c.line([(x-3,y-2),(x+3,y)],'#e0ad69');c.line([(x+1,y-4),(x-1,y+2)],INK)
    elif kind=='mug':
        c.box(x-3,y-4,5,7,'#a87d66',INK);c.line([(x+2,y-3),(x+4,y-3),(x+4,y),(x+2,y)],'#d39f7a');c.pix(x-2,y-3,'#f2cd9e')
        if action=='signature':c.line([(x-1+frame%2,y-6),(x+1,y-8),(x+1,y-9)],'#d8cab4')


def frame_for(p,d,action,frame):
    c=Cel();side={'left':-1,'right':1}.get(d,0);back=d=='back';sit=action in ('sit','eat')
    stride=(-3,0,3,0)[frame] if action=='walk' else 0
    bob=(0,1,0,1)[frame] if action=='walk' else (-1 if action in ('idle','sit') and frame==2 else 0)
    x=18+(0 if not side else -side); y=15-p.stature+bob+(8 if sit else 0)
    neck=y+7
    sw,hw,hem,waist=OUTER[p.jacket];sw+=p.build;hw+=p.build//2
    hem_y=min(43 if sit else 43, neck+hem); hip=min(36,max(32,neck+11)) if not sit else 40
    cloth=p.under;skin=SKIN[p.tone]; trim='#d4b68c' if p.tone else '#e8c99e'
    if sit:
        h1=(x-3,hip);h2=(x+3,hip)
        k1=(x-6 if not side else x+side*9,hip+1);k2=(x+4 if not side else x+side*7,hip+1)
        a1=(k1[0]-1,min(48,hip+8)); a2=(k2[0]+1,min(49,hip+9))
    elif side:
        h1=(x-1,hip);h2=(x+1,hip)
        a1=(x-1-stride*side,47+(frame==1 and action=='walk'))
        a2=(x+2+stride*side,48-(frame==3 and action=='walk'))
        k1=(int((h1[0]+a1[0])/2)-side,42);k2=(int((h2[0]+a2[0])/2)+side,43)
    else:
        h1=(x-3,hip);h2=(x+3,hip)
        a1=(x-4+(frame==1 and stride==0),47+stride//2)
        a2=(x+3,min(49,48-stride//2)); k1=(x-4,42);k2=(x+3,43)
    leg(c,h1,k1,a1,cloth,p.cut,side,skin,True)
    leg(c,h2,k2,a2,cloth,p.cut,side,skin,False)
    if p.cut in ('skirt','shorts'):
        far=x+side*3 if sit else x
        c.fill([(x-5,hip-4),(x+5,hip-4),(far+7,hip+(3 if sit else 6)),(far-7,hip+(3 if sit else 6))],cloth)
        c.line([(x-2,hip),(far-3,hip+4)],add(cloth,17));c.line([(x+2,hip),(far+2,hip+4)],add(cloth,-17))
    lift=6 if action=='signature' and frame in (1,2) else (5 if action=='eat' and frame in (1,2) else 0)
    swing=stride//2 if action=='walk' else (frame//3 if action=='idle' else 0)
    far_x=x+sw-1 if side<=0 else x-sw+1
    far_end=far_x+(-1 if side>0 else 1)+side*swing
    sleeve(c,(far_x,neck+2),(far_end,neck+9),(far_end,neck+15 if not sit else neck+10),p.colour,skin,True)
    shift=side*2 if side else -1
    torso=[(x-sw+1,neck+2),(x-3,neck-1),(x+3,neck-1),(x+sw,neck+2),(x+waist,neck+8),
           (x+hw+shift,hem_y-2),(x+hw-1+shift,hem_y),(x-hw+shift,hem_y),(x-hw-1+shift,hem_y-2),(x-waist-1,neck+8)]
    c.fill(torso,p.colour)
    if not back:
        c.fill([(x-4,neck),(x+4,neck),(x+2,neck+5),(x-1,neck+7),(x-3,neck+3)],'ceb99b',texture=0)
        seam=x+shift
        if p.jacket in ('parka','coat','anorak','blazer','raincoat','cardigan','bomber'):
            c.line([(seam,neck+6),(seam+side,hem_y-2)],add(p.colour,-30));c.pix(seam,neck+7,'#d1a96e')
        if p.jacket in ('coat','blazer','cardigan'):
            for yy in range(neck+8,hem_y-2,3):c.pix(seam+2,yy,'#c8a47a')
            c.line([(x-4,neck+1),(seam-2,neck+6),(seam,neck+4)],add(p.colour,29))
        if p.jacket=='vest':
            for yy in range(neck+5,hem_y,3):c.line([(x-4,yy),(x+4,yy-1)],add(p.colour,-25))
        if p.jacket=='overalls':
            c.fill([(x-5,neck+2),(x-3,neck+2),(x-3,neck+6),(x+3,neck+6),(x+3,neck+2),(x+5,neck+2),(x+5,neck+11),(x-5,neck+11)],p.under)
            c.pix(x-4,neck+6,'#dfa679');c.pix(x+4,neck+6,'#dfa679')
        if p.jacket in ('anorak','tracksuit','bomber'):
            c.line([(x-4,neck+4),(x+4,neck+5)],'#cfaf82',1)
        if p.jacket=='poncho':
            c.line([(x-7,hem_y-4),(x+1,hem_y-3),(x+7,hem_y-5)],'#e6af6b',2)
            for fringe in range(-5,7,3):c.pix(x+fringe,hem_y+1,add(p.colour,24))
        if p.cap=='scarf':
            c.fill([(x-5,neck),(x+4,neck),(x+6,neck+2),(x+4,neck+4),(x+3,neck+10),(x,neck+12),(x-1,neck+4),(x-5,neck+3)],'a97559')
            c.line([(x+1,neck+7),(x+3,neck+7)],'#d4ae80')
        c.line([(x-5,hem_y-4),(x-3,hem_y-5)],add(p.colour,25))
    else:
        c.line([(x-3,neck+2),(x-4,neck+9),(x-4,hem_y-1)],add(p.colour,22))
        c.line([(x+4,neck+3),(x+5,neck+7)],add(p.colour,-23))
        if p.jacket in ('anorak','parka','raincoat'):
            c.fill([(x-4,neck),(x+5,neck),(x+5,neck+3),(x+1,neck+6),(x-4,neck+4)],p.colour)
    near=x-sw+1 if side<=0 else x+sw-1
    hx=near+(-1 if side<=0 else 1)+side*swing
    hy=neck+(12 if sit else 15)-lift
    high=action=='eat' and lift>0
    if high:hx=x+2*side;hy=neck-2
    if action=='signature' and lift>0:hx=x+(7 if side>=0 else -6);hy=neck+5
    sleeve(c,(near,neck+2),(near,neck+8-lift//3),(hx,hy),p.colour,skin)
    if p.jacket in ('tracksuit','raincoat') and not back:
        c.line([(near,neck+3),(near,neck+7-lift//3)],trim)
    head(c,p,x,y,d,action in ('idle','sit') and frame==2)
    if back:
        if p.prop in ('drawings','parts','laptop','recorder','tote','robot','fishing'):
            accessory(c,p.prop,x,neck+9,True,action,frame)
            if p.prop=='drawings':c.line([(x-6,neck+7),(x-6,neck-2)],'#c6b293',2)
    else:
        px=x+1 if action=='eat' or (action=='signature' and lift>0) else hx+side
        py=(neck-2 if high else neck+9) if sit else hy+1
        accessory(c,p.prop,px,py,False,action,frame)
        if not high and p.prop not in ('drawings','paddle','fishing'):
            c.pix(px-2,hy-2,add(skin,12))
    return c.im


ROWS = (('walk','front'),('walk','left'),('walk','back'),('walk','right'),('idle','front'),
        ('sit','front'),('sit','left'),('sit','back'),('eat','front'),('eat','left'),('eat','back'),('signature','front'))

def export():
    (ROOT/'sprites').mkdir(exist_ok=True)
    catalog=[]
    for i,p in enumerate(PEOPLE,1):
        key=f'pt-{i:02}'
        sheet=Image.new('RGBA',(W*4,H*len(ROWS)))
        for row,(action,direction) in enumerate(ROWS):
            for frame in range(4):
                sheet.alpha_composite(frame_for(p,direction,action,frame),(frame*W,row*H))
        sheet.save(ROOT/'sprites'/f'{key}.png',optimize=True)
        catalog.append(dict(id=key,name=p.name,group=p.group,description=p.note,accent='#'+p.colour))
    (ROOT/'catalog.js').write_text('window.polytechAvatarCatalog = '+json.dumps({'groups':GROUPS,'people':catalog},ensure_ascii=False,indent=2)+';\n',encoding='utf-8')

if __name__=='__main__':
    export()
