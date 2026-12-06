"""Draw original pixel cels and assemble the offline catalog. Requires Pillow."""
from base64 import b64encode
from io import BytesIO
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont
from people import PEOPLE

ROOT = Path(__file__).parent
W, H = 36, 52
INK = '#2c212b'
SKINS = (
    ('744838', 'ab6c53', 'dd9d75', 'f4c18c'),
    ('784737', 'ad6852', 'db9a74', 'f5c295'),
    ('714834', '9f6243', 'c9885d', 'ecae78'),
    ('633d31', '89523d', 'b1724f', 'd69968'),
    ('492c2a', '774736', '9e6748', 'c88963'),
)
BUILDS = {
    'compact': (5, 5), 'slender': (5, 3), 'average': (6, 4),
    'heavy': (8, 7), 'athletic': (8, 5), 'broad': (8, 6),
}
HEMS = {
    'worker': 12, 'quilt': 13, 'duster': 20, 'training': 11, 'turtleneck': 11,
    'overalls': 13, 'sweater': 13, 'waistcoat': 13, 'chore': 16, 'wrap': 17,
    'suit': 14, 'knit': 13,
}


def rgb(code):
    code = code.removeprefix('#')
    return tuple(int(code[i:i+2],16) for i in (0,2,4))


def mix(one, two, amount):
    return tuple(round(a+(b-a)*amount) for a,b in zip(rgb(one),rgb(two)))


def ramp(colour):
    return (mix(colour,'211b29',.76), mix(colour,'352735',.48),
            rgb(colour), mix(colour,'ffd4a2',.40))


class Cel:
    def __init__(self):
        self.im = Image.new('RGBA',(W,H))
        self.d = ImageDraw.Draw(self.im)

    def fill(self, points, colour, outline=None):
        self.d.polygon(points, fill=colour, outline=outline)

    def line(self, points, colour, width=1):
        self.d.line(points, fill=colour, width=width)

    def dot(self, x, y, colour):
        self.d.point((x,y), fill=colour)

    def spot(self, x, y, w, h, colour, outline=None):
        self.d.rectangle((x,y,x+w-1,y+h-1), fill=colour, outline=outline)

    def ellipse(self, x, y, w, h, colour, outline=None):
        self.d.ellipse((x,y,x+w-1,y+h-1), fill=colour, outline=outline)


class Face:
    """Integer pixel clusters keep profiles and age readable at a single game pixel."""
    def __init__(self, c, x, y, back, profile, person):
        self.c, self.x, self.y = c,x,y
        self.back, self.profile, self.person = back,profile,person
        self.hair = ramp(person.hair_colour)
        self.skin = tuple('#'+v for v in SKINS[person.skin])

    def f(self, shape, colour, outline=None):
        self.c.fill([(self.x+x,self.y+y) for x,y in shape], colour, outline)

    def l(self, shape, colour, width=1):
        self.c.line([(self.x+x,self.y+y) for x,y in shape], colour, width)

    def p(self, x,y,colour):
        self.c.dot(self.x+x,self.y+y,colour)

    def b(self,x,y,w,h,colour,border=None):
        self.c.spot(self.x+x,self.y+y,w,h,colour,border)

    def head(self):
        p=self.person
        shadow, mid, light, gleam=self.skin
        rounded = p.face in ('round','freckles','soft_lined','glass_lined')
        cheek=1 if rounded else 0
        nose=6 if p.face=='hook' or self.profile else 5
        if p.hair in ('dip','longpart','locs','white_roll','coils'):
            self.trailing()
        if self.back:
            self.f([(-4,-5),(3,-5),(5,-1),(4,5),(2,7),(-3,6),(-5,3),(-5,-1)],mid,INK)
        else:
            self.f([(-3,-6),(2,-6),(5,-3),(5,0),(nose,2),(4,3),(4,5),
                    (2+cheek,7),(-1,7),(-5-cheek,4),(-6-cheek,0),(-5,-3)],mid,INK)
            self.f([(-2,-4),(2,-5),(4,-3),(4,0),(nose-1,2),(3,3),(3,5),(1,6),
                    (-2,5),(-3,3),(-3,0)],light)
            self.f([(-2,-4),(0,-5),(2,-5),(3,-4),(2,-3),(-1,-3)],mix(gleam,light,.35))
            self.f([(-1,1),(0,1),(1,3),(0,4),(-2,3)],mix(gleam,light,.35))
            self.l([(3,0),(4,1)],gleam)
            self.p(4,2,mix(gleam,'fff7be',.42))
            self.p(-2,4,mid)
            self.p(-1,6,mid)
            self.f([(-6,0),(-4,-1),(-3,1),(-4,3),(-6,2)],mid,shadow)
            self.p(-5,0,light)
            self.p(-4,1,light)
            self.p(-5,1,gleam)
            self.p(-4,2,shadow)
            self.p(4,3,shadow)
            self.features()
        self.crown()
        if not self.back and p.face=='piercing': self.p(-5,3,'#ebc471')

    def features(self):
        p=self.person
        shadow, mid, light, gleam=self.skin
        eye='#312632' if p.skin<4 else '#271e27'
        self.l([(0,-1),(2,-1)],self.hair[1])
        self.p(2,0,eye)
        if p.face in ('almond','narrow'):
            self.p(1,0,eye)
        elif not self.profile:
            self.p(-2,0,eye)
            self.p(-2,-1,self.hair[1])
        else:
            self.p(3,0,'#e0b487')
        self.l([(1,4),(3,4)],shadow)
        self.p(2,5,gleam)
        self.p(3,5,light)
        if p.face=='freckles':
            for x,y in ((-2,2),(0,2),(3,2),(-1,3)):self.p(x,y,'#b36c4c')
        if p.age>=43:
            self.p(0,1,shadow);self.p(-2,2,mid)
            self.l([(-3,3),(-2,4),(-2,5)],shadow)
        if p.age>=59:
            self.l([(-1,-3),(2,-3)],mid)
            self.p(-1,1,light);self.p(-2,4,light)
            self.p(4,4,mid);self.p(0,5,shadow)
        if p.face in ('glasses','glass_lined'):
            frame='#be8650' if p.face=='glasses' else '#4c4a60'
            self.l([(-4,-1),(-1,-1),(0,0),(1,-1),(4,-1),(4,1),(3,2),(1,2),(0,1),(-1,2),(-3,1)],frame)
            self.p(2,0,'#e5d7b3')
        if p.face=='moustache':
            self.l([(0,3),(2,3),(4,4)],self.hair[0],2)
            self.p(2,3,'#b4a09a')
        if p.face in ('beard','long_beard','stubble','sideburns'):
            long=p.face=='long_beard'
            if p.face=='stubble':
                self.l([(-3,3),(-2,6),(0,6),(3,5)],self.hair[1]);self.p(2,4,shadow)
                self.p(-1,5,shadow)
            elif p.face=='sideburns':
                self.l([(-6,0),(-5,5),(-3,6)],self.hair[2],2)
                self.p(-4,4,self.hair[3]);self.p(1,5,shadow)
            else:
                self.f([(-4,2),(-2,4),(0,4),(2,3),(4,4),(4,7),(2,9 if long else 7),
                        (0,10 if long else 7),(-3,7),(-5,4)],self.hair[2],self.hair[0])
                self.l([(-3,5),(-1,7),(1,8 if long else 6)],self.hair[3]);self.p(2,5,shadow)

    def trailing(self):
        kind=self.person.hair
        a,b,h,s=self.hair
        length={'dip':6,'longpart':10,'locs':7,'white_roll':4,'coils':7}[kind]
        wobble=2 if kind in ('locs','coils') else 0
        self.f([(-5,-5),(-1,-5),(-2,0),(-1,4),(-2,7),(-4,length+2),(-7,length),(-7-wobble,3),(-7,-1)],h,a)
        self.l([(-6,-1),(-6,3),(-5,length)],s)
        if self.back:
            self.f([(1,-4),(5,-4),(6,0),(6,5),(5,length),(2,length+1),(2,5)],b,a)
            self.l([(3,-1),(4,3),(4,length-1)],h)
        if kind=='dip':
            self.l([(-7,4),(-6,6),(-4,7)],'#527f7c',2);self.p(-5,7,'#8dc6a4')
        if kind=='locs':
            self.l([(-7,-2),(-8,1),(-8,6),(-7,7)],a);self.p(-7,5,'#c38b65')
        if kind=='coils':
            self.l([(-8,1),(-9,2),(-8,4),(-8,6),(-6,7)],a);self.p(-7,3,s)

    def crown(self):
        kind=self.person.hair
        dark,shade,hair,glint=self.hair
        regular=[(-6,0),(-6,-3),(-5,-6),(-2,-7),(2,-7),(5,-5),(5,-2),(3,-2),
                 (1,-3),(-1,-2),(-3,-1),(-5,2)]
        shapes={
            'dip':[(-7,3),(-7,-3),(-5,-6),(-2,-7),(3,-7),(5,-5),(6,-2),(3,-2),(0,-3),(-3,-2),(-4,1),(-5,4)],
            'undercut':[(-6,1),(-6,-3),(-5,-6),(-2,-8),(3,-8),(6,-6),(6,-4),(4,-4),(2,-3),(0,-4),(-2,-2),(-3,-2),(-5,1)],
            'headwrap':[(-7,5),(-7,-3),(-6,-6),(-3,-8),(3,-8),(6,-5),(6,-3),(3,-4),(1,-4),(-3,-2),(-3,1),(-2,5),(-1,7),(-2,8),(-6,7)],
            'softcurl':[(-7,0),(-7,-3),(-6,-4),(-6,-6),(-4,-7),(-3,-6),(-2,-8),(0,-8),(1,-7),(3,-8),(5,-7),(5,-5),(6,-4),(5,-2),(3,-3),(2,-1),(0,-2),(-2,-2),(-4,0),(-5,2)],
            'longpart':[(-7,4),(-7,-4),(-5,-6),(-2,-8),(3,-8),(5,-6),(5,-4),(3,-1),(1,-3),(0,0),(-1,-3),(-3,-1),(-4,5)],
            'shaved':[(-6,-1),(-6,-3),(-4,-5),(-1,-6),(2,-6),(4,-4),(4,-3),(1,-3),(-1,-2),(-3,-2),(-5,0)],
            'locs':[(-7,2),(-8,-2),(-7,-5),(-5,-5),(-5,-7),(-2,-8),(-1,-7),(2,-8),(4,-7),(4,-5),(6,-4),(5,-2),(3,-3),(2,-1),(0,-3),(-2,-1),(-4,-2),(-5,3)],
            'topknot':[(-6,0),(-6,-4),(-3,-6),(-3,-8),(-5,-9),(-5,-11),(-3,-12),(-1,-11),(0,-9),(-1,-7),(3,-7),(5,-5),(5,-3),(3,-3),(1,-4),(-1,-3),(-4,0)],
            'sidestreak':[(-7,2),(-7,-3),(-6,-5),(-2,-8),(2,-8),(5,-6),(6,-3),(4,-2),(2,-4),(0,-3),(-2,-1),(-4,3)],
            'brush':[(-6,1),(-6,-3),(-5,-5),(-3,-5),(-2,-8),(0,-8),(1,-7),(3,-8),(4,-7),(5,-4),(5,-2),(2,-3),(0,-2),(-2,-3),(-4,-1),(-5,2)],
            'wave':[(-7,1),(-7,-3),(-5,-6),(-2,-7),(0,-9),(3,-9),(6,-7),(6,-5),(4,-4),(2,-5),(0,-4),(-1,-2),(-3,1),(-4,4),(-6,4)],
            'braid_crown':[(-7,1),(-7,-3),(-6,-5),(-5,-5),(-4,-7),(-2,-7),(-1,-8),(2,-8),(2,-7),(4,-7),(5,-5),(6,-4),(5,-2),(3,-3),(1,-4),(-1,-4),(-2,-2),(-4,-1),(-5,2)],
            'receding':[(-6,2),(-7,-2),(-6,-5),(-4,-5),(-4,-2),(-2,-3),(1,-3),(3,-5),(5,-5),(5,-3),(2,-2),(0,-1),(-3,0),(-4,2)],
            'silver_fan':[(-7,2),(-8,-1),(-7,-3),(-8,-5),(-6,-7),(-5,-6),(-4,-8),(-2,-7),(-1,-9),(2,-8),(2,-7),(4,-8),(6,-6),(5,-4),(3,-2),(2,-4),(-1,-4),(-3,-2),(-5,1)],
            'white_roll':[(-7,2),(-8,-1),(-7,-4),(-5,-5),(-4,-8),(-2,-8),(-1,-7),(1,-9),(4,-8),(5,-6),(6,-4),(4,-2),(2,-4),(0,-3),(-2,-4),(-4,-1),(-5,2)],
            'bald':[(-6,3),(-7,0),(-6,-3),(-4,-4),(-4,-1),(-3,1),(-4,4),(-5,4)],
            'coils':[(-8,2),(-9,-1),(-8,-3),(-8,-5),(-6,-5),(-6,-7),(-4,-8),(-2,-7),(-1,-9),(2,-9),(3,-8),(5,-8),(7,-6),(7,-3),(5,-2),(4,-3),(2,-2),(1,-4),(-2,-2),(-4,0),(-5,4)],
            'sidesweep':[(-6,2),(-6,-3),(-5,-6),(-2,-8),(3,-8),(6,-6),(7,-4),(4,-4),(2,-5),(0,-4),(-1,-1),(-3,-2),(-4,2)],
        }
        shape=shapes.get(kind,regular)
        if kind=='headwrap':
            dark,shade,hair,glint=ramp(self.person.detail)
        if self.back and kind not in ('bald','receding'):
            underside=[(4,4),(2,6),(-1,6),(-4,4)]
            cutoff=next(i for i,(_,y) in enumerate(shape) if i>=4 and y>=-3)
            shape=shape[:cutoff]+underside
        self.f(shape,hair,dark)
        if kind=='bald':
            self.l([(-5,-3),(-6,-1),(-5,3)],glint)
            if self.back:self.l([(-4,3),(-2,5),(2,5),(4,3)],hair,2)
            return
        if kind=='receding':
            self.p(-5,-3,glint);self.l([(1,-3),(3,-4),(4,-4)],glint)
            if self.back:self.l([(-5,1),(-3,4),(2,4),(4,1)],hair,2)
            return
        self.l([(-5,-3),(-4,-5),(-2,-6),(1,-7)],glint)
        self.p(-4,-5,mix(self.person.hair_colour,'f8c892',.55))
        self.p(2,-7,glint)
        self.l([(-3,-3),(-2,-4),(0,-5)],shade)
        self.l([(4,-4),(5,-4),(5,-3)],shade)
        self.p(3,-5,glint)
        if kind in ('softcurl','braid_crown','coils','white_roll','locs'):
            for x,y in ((-6,-1),(-4,-4),(-1,-6),(1,-4),(4,-7)):
                self.p(x,y,glint);self.p(x+1,y+1,shade)
        if kind=='headwrap':
            self.l([(-5,-4),(-6,-1),(-5,3),(-4,6)],shade)
            self.l([(-4,-4),(-4,-2),(-5,1)],glint)
            self.p(-2,7,'#b47a3e');self.p(-1,8,'#ca8d54')
        if kind in ('sidestreak','parted','sidesweep','silver_fan','undercut'):
            self.l([(-5,0),(-4,-3),(-2,-5),(1,-6),(4,-6)],'#b9aba4' if kind in ('sidestreak','silver_fan','sidesweep') else glint)
            if kind=='undercut':self.l([(-6,-1),(-4,-1),(-3,-2)],'#64545b')
        if self.back:
            self.l([(-1,-1),(-3,1),(-2,4)],glint)
            self.l([(3,-1),(4,1),(2,4)],shade)


def boot(c,x,y,leather,far):
    a,b,h,s=ramp(leather)
    c.fill([(x-2,y-3),(x+1,y-3),(x+2,y-2),(x+4,y-1),(x+4,y),(x+2,y+1),(x-3,y+1),(x-3,y-1)],b if far else h,INK)
    c.line([(x-2,y),(x+2,y)],h if far else mix(leather,'e9c69e',.58))
    c.line([(x-1,y-2),(x+1,y-2),(x+2,y-1)],h if far else s)
    c.dot(x+3,y-1,h if far else s)
    if not far:c.dot(x+1,y,mix(leather,'fff0c1',.71))


def leg(c,hip,knee,ankle,p,far):
    x,y=hip;k,l=knee;a,b=ankle
    darkest,shadow,cloth,light=ramp(p.trousers)
    width=3 if p.build=='heavy' else 2
    c.fill([(x-width-1,y),(x+width,y),(k+width,l),(a+2,b),(a-2,b+1),(k-2,l+1)],shadow if far else cloth,darkest)
    if not far:
        c.line([(x-1,y+1),(k-1,l-2)],light)
        c.line([(k-1,l),(k,l+2),(a,b-2)],light)
        c.line([(k+1,l-2),(k+1,l+1),(a+1,b-2)],shadow)
        c.dot(k-1,l+1,mix(p.trousers,'edd2a3',.53))
        c.dot(a-1,b-1,cloth)
    else:
        c.line([(k,l+1),(a,b-1)],cloth)
    if p.jacket in ('worker','overalls','training'):
        c.spot(k-2,l-4,2,2,shadow)
        if p.jacket=='training':c.line([(k-1,l-3),(a-1,b-2)],light)
    boot(c,a,b+1,'5f493e' if p.build!='athletic' else '5d6066',far)


def sleeve(c,shoulder,elbow,hand,p,far):
    sx,sy=shoulder;ex,ey=elbow;hx,hy=hand
    a,b,j,l=ramp(p.colour)
    s=tuple('#'+v for v in SKINS[p.skin])
    width=3 if p.build in ('broad','heavy') else 2
    c.fill([(sx-width,sy),(sx+1,sy-1),(ex+2,ey-1),(hx+2,hy-2),(hx,hy),(ex-width,ey+1),(sx-width,sy+4)],b if far else j,a)
    c.line([(sx-width+1,sy+1),(ex-width+1,ey-1)],j if far else l)
    c.line([(ex-width+1,ey),(hx-1,hy-2)],j if far else l)
    c.line([(ex,ey),(hx+1,hy-2)],b)
    if not far:
        c.dot(sx-width+1,sy+1,mix(p.colour,'f8c796',.6))
        c.dot(ex-width+1,ey-2,mix(p.colour,'f8c796',.52))
    if p.jacket in ('quilt','knit','training'):
        c.line([(ex-width+1,ey-2),(ex+1,ey-2)],b)
    c.fill([(hx-1,hy-2),(hx+1,hy-2),(hx+1,hy+1),(hx-1,hy+1),(hx-2,hy)],s[1] if far else s[2],s[0])
    if not far:
        c.dot(hx,hy-1,s[3]);c.dot(hx-1,hy,s[3]);c.dot(hx,hy+1,s[1])


def coat(c,p,x,y,width,hem,back):
    a,b,j,h=ramp(p.colour)
    _,detailshade,detail,detailglint=ramp(p.detail)
    waist=width-2 if p.build in ('slender','athletic') else width-1
    skirt=width if p.jacket in ('duster','wrap','chore') else max(4,waist-1)
    c.fill([(x-width-1,y+1),(x-3,y-1),(x+3,y-2),(x+width,y+1),(x+width,y+3),
            (x+waist,y+6),(x+skirt,hem-2),(x+skirt-1,hem),(x-skirt,hem),(x-skirt-1,hem-2),(x-waist-1,y+6)],j,a)
    c.fill([(x+3,y),(x+width-1,y+2),(x+waist-1,y+6),(x+skirt-1,hem-2),
            (x+2,hem-1),(x+3,hem-5),(x+2,y+7)],b)
    c.line([(x-width+1,y+2),(x-waist,y+5),(x-waist,y+7)],h)
    c.line([(x-waist+1,y+8),(x-skirt+1,hem-3)],h)
    c.line([(x-skirt+1,hem-1),(x+skirt-1,hem-1)],b)
    c.line([(x-width+2,y+2),(x-4,y),(x-3,y)],mix(p.colour,'fbd7a3',.58))
    if hem-y>11:
        c.fill([(x-waist+1,y+7),(x-3,y+8),(x-2,y+10),(x-4,y+11),(x-waist+1,y+11)],mix(p.colour,'f3be8c',.20))
        c.line([(x-skirt+2,hem-3),(x-3,hem-4),(x-1,hem-4)],h)
        c.dot(x+skirt-2,hem-2,a)
    c.line([(x+width-2,y+3),(x+width-2,y+5),(x+width-3,y+7)],a)
    if back:
        c.line([(x-2,y),(x-3,y+4),(x-2,y+8),(x-2,hem-4)],h)
        if p.jacket in ('quilt','training','sweater','worker'):
            c.line([(x-width+2,y+4),(x+2,y+3),(x+width-2,y+5)],detailshade)
        if p.group=='student' and p.jacket in ('worker','training','turtleneck','waistcoat'):
            c.fill([(x-6,y+3),(x-4,y+2),(x+1,y+3),(x+3,y+6),(x+2,y+12),(x-5,y+12),(x-6,y+10)],detailshade,INK)
            c.line([(x-4,y+7),(x-1,y+7),(x+1,y+8)],detailglint)
            c.dot(x-3,y+5,detail)
        return
    c.fill([(x-3,y),(x+4,y-1),(x+3,y+3),(x+1,y+5),(x-1,y+4)],detailshade,a)
    c.line([(x-2,y),(x+1,y+3),(x+3,y+1)],detail)
    c.dot(x,y+3,detailglint)
    if p.jacket in ('suit','wrap','duster','chore'):
        c.fill([(x-4,y+1),(x-4,y+4),(x-1,y+5),(x+1,y+9),(x-3,y+7),(x-5,y+4)],h,a)
        c.line([(x+4,y+1),(x+4,y+3),(x+1,y+5)],j)
        for yy in range(y+8,hem-1,3):c.dot(x+2,yy,detailglint)
        if p.jacket=='wrap':
            c.line([(x-5,y+2),(x-3,y+5),(x+3,y+6),(x+5,y+8)],detail,2)
            c.dot(x+3,y+7,detailglint)
    elif p.jacket=='overalls':
        c.fill([(x-4,y+1),(x-2,y+1),(x-2,y+5),(x+2,y+5),(x+2,y+1),(x+4,y+1),(x+4,y+11),(x-5,y+11)],detail,a)
        c.dot(x-3,y+5,detailglint);c.dot(x+3,y+5,detailglint)
        c.line([(x-2,y+8),(x+2,y+8)],detailshade)
    elif p.jacket in ('knit','sweater','turtleneck','quilt'):
        for yy in range(y+5,hem-1,3):
            if p.jacket=='quilt':
                c.line([(x-4,yy),(x+2,yy+1),(x+width-2,yy)],b)
                c.dot(x-2,yy-1,h)
            else:
                c.line([(x-3,yy),(x+1,yy+1),(x+3,yy)],detailshade if yy%2 else detail)
                c.dot(x-3,yy-1,h)
        if p.jacket=='turtleneck':c.line([(x-3,y),(x+3,y)],detail,2)
    else:
        c.line([(x+1,y+5),(x+1,hem-2)],a)
        c.dot(x+1,y+5,detailglint)
        c.line([(x-5,y+5),(x-2,y+5)],detail)
        if p.jacket=='training':
            c.line([(x+2,y+6),(x+5,y+7)],detail,2)
            c.line([(x-5,y+6),(x-2,y+7)],detail,2)
    if y+10<hem:
        c.line([(x-5,y+9),(x-3,y+11)],a)
        c.dot(x-5,y+8,h)
    if p.jacket=='waistcoat':
        c.spot(x-4,y+7,3,3,detailshade,a)
        c.spot(x+3,y+7,3,3,detailshade,a)
        c.dot(x-3,y+8,detailglint)


def accessory(c,kind,x,y):
    paper='#f1d6a5'; off='#978376'; wood='#b88155'; black='#332831'; teal='#6aa19a'; bronze='#deae6c'
    def poly(pts,col):c.fill([(x+a,y+b) for a,b in pts],col,black)
    def line(pts,col,w=1):c.line([(x+a,y+b) for a,b in pts],col,w)
    def dot(dx,dy,col):c.dot(x+dx,y+dy,col)
    if kind in ('blueprint','swatches','fieldbook','folio','route_map','type_block'):
        if kind=='blueprint':
            poly([(-4,1),(3,-7),(5,-7),(5,-5),(-1,4),(-4,3)],paper)
            line([(-3,1),(3,-5)],'#aab6ab');dot(3,-6,'#e7e2bb')
            return
        cover={'swatches':'#8c695a','fieldbook':'#607650','folio':'#756a8a','route_map':'#858e85','type_block':'#594638'}[kind]
        poly([(-5,-1),(-1,-5),(5,-3),(5,1),(0,4),(-5,2)],cover)
        line([(-4,-1),(-1,-4),(4,-2)],paper)
        line([(-4,1),(0,3),(4,1)],bronze)
        if kind=='swatches':
            for i,colour in enumerate(('#bd7166','#7c9f96','#d4b674')):line([(-3+i*2,-2),(i*2,0)],colour)
        elif kind=='fieldbook':
            dot(2,-2,'#acba68');dot(1,-1,'#78904e');line([(2,1),(2,3)],'#d48b5e')
        elif kind=='route_map':
            line([(-3,0),(-2,-2),(0,-1),(1,-2),(3,0)],'#ba654e');dot(1,1,'#3f767b')
        elif kind=='type_block':
            for i in range(-2,4,2):dot(i,-1,'#e1ba7d');dot(i+1,1,'#987456')
        else:line([(-1,-3),(0,2)],'#968cb2');dot(3,0,paper)
    elif kind in ('circuit','meter','parts','sampler','loupe'):
        tone={'circuit':'#679477','meter':'#9b7955','parts':'#8b825e','sampler':'#686984','loupe':'#708782'}[kind]
        if kind=='loupe':
            poly([(-4,-2),(-2,-5),(2,-5),(5,-3),(5,-1),(2,3),(-1,3),(-4,1)],tone)
            line([(-1,-3),(2,-3),(3,-1),(1,1),(-1,0)],'#b6d8bc');dot(1,-2,'#d9dcb6')
            return
        poly([(-5,-2),(0,-5),(5,-2),(5,2),(1,4),(-5,2)],tone)
        line([(-4,-2),(0,-4),(4,-2)],bronze)
        if kind=='parts':
            for i in (-2,1,3):dot(i,0,'#2c333b');dot(i,1,off)
        elif kind=='meter':
            line([(-2,-1),(0,-2),(2,-1),(2,1),(-2,1),(-2,-1)],paper);dot(0,0,'#994d48');dot(3,2,black)
        elif kind=='sampler':
            for i,v in enumerate(('#bd7d60','#c6bd72','#9ec0a2','#cca0a5')):dot(i-2,0,v)
            line([(2,-1),(3,-1)],off)
        else:
            line([(-3,0),(-1,0),(-1,-2),(2,-1),(2,1),(4,1)],'#acd18c');dot(0,1,black);dot(2,-1,'#f4b77a')
    elif kind in ('slide_rule','caliper','compass','tuning_fork'):
        poly([(-3,4),(-5,3),(-2,0),(2,-4),(4,-4),(3,-2),(0,1)], bronze if kind=='slide_rule' else '#94a1a0')
        line([(-2,2),(3,-3)],paper)
        if kind=='compass':line([(-1,1),(1,0),(4,5)],black,2);line([(1,0),(4,4)],'#a7a5a4');dot(2,-4,bronze)
        if kind=='caliper':line([(2,-5),(4,-5),(4,-3),(6,-3)],black,2);line([(2,-4),(4,-4),(5,-3)],paper)
        if kind=='tuning_fork':line([(2,-4),(4,-7),(5,-6),(4,-4),(5,-3),(7,-5)],black,2);line([(2,-4),(5,-7)],'#a7bcba')
        if kind=='slide_rule':dot(0,-1,black);dot(2,-3,black)
    elif kind in ('crystal','shape','stator','thermos','glider'):
        if kind=='glider':
            poly([(-7,-3),(-2,-3),(3,-5),(5,-4),(1,-2),(6,2),(5,3),(0,1),(-4,3),(-6,2),(-3,0)],wood)
            line([(-6,-2),(1,-2),(4,1)],paper)
        elif kind=='thermos':
            poly([(-5,-2),(-1,-3),(4,-2),(4,4),(-4,4),(-5,2)],'#ad8f73')
            poly([(-1,-7),(2,-7),(3,-5),(2,1),(-1,1),(-2,-3)],'#729085')
            line([(-1,-5),(2,-5)],paper);dot(0,-2,'#afbea2')
        elif kind=='stator':
            poly([(-5,-2),(-2,-5),(2,-5),(5,-3),(6,1),(2,4),(-2,3),(-5,1)],'#899787')
            poly([(-3,-2),(0,-4),(3,-2),(4,0),(1,2),(-1,1)],'#70564a')
            for i in (-1,1,3):dot(i,0,bronze)
        elif kind=='crystal':
            poly([(-4,1),(-2,-4),(0,-6),(4,-4),(5,0),(1,4),(-2,3)],'#82969e')
            poly([(-2,-3),(0,-5),(2,-2),(1,2),(-1,2)],'#bdd1b7');dot(2,-3,'#f3d9b5')
        else:
            poly([(-5,0),(-2,-3),(3,-5),(5,-2),(4,2),(-2,4)],'#a78d72')
            poly([(-3,0),(3,-4),(4,-2),(0,2)],'#dcc795');line([(0,2),(0,3),(4,1)],teal)


def frame_for(p,direction,frame,walking):
    c=Cel()
    back=direction==2
    profile=direction in (1,3)
    flip=direction==1
    step=(-4,-1,4,1)[frame] if walking else 0
    bob=(0,1,0,1)[frame] if walking else 0
    stoop=1 if p.age>=70 else 0
    x=17+(1 if flip else 0)
    head_y=14-round((p.height-170)/7)+bob+stoop
    shoulder_y=head_y+9
    hip_y=34-round((p.height-170)/16)+bob
    sw,pw=BUILDS[p.build]
    if profile:sw=max(4,sw-2)
    if p.jacket in ('duster','chore'):sw+=1
    hem_y=min(43,shoulder_y+HEMS[p.jacket])
    width=2 if profile else max(2,pw-3)
    far_x=x+1+width//2
    near_x=x-1-width//2
    af=far_x+1+(step if profile else step//2)
    an=near_x-1-(step if profile else step//2)
    yf=46-((frame%2+1) if walking and frame in (0,1) else 0)
    yn=48-(2 if walking and frame==3 else 0)
    leg(c,(far_x,hip_y),(round((far_x+af)/2)+1,41),(af,yf),p,True)
    leg(c,(near_x,hip_y),(round((near_x+an)/2),42),(an,yn),p,False)
    far_hand=(x+sw+1-step//3,shoulder_y+9)
    sleeve(c,(x+sw-2,shoulder_y+1),(x+sw,shoulder_y+5),far_hand,p,True)
    coat(c,p,x,shoulder_y,sw,hem_y,back)
    near_hand=(x-sw+1+step//3,shoulder_y+12)
    sleeve(c,(x-sw+1,shoulder_y+2),(x-sw+(0 if back else 1),shoulder_y+7),near_hand,p,False)
    if not back:
        # The far arm holds the particular workshop item while the near arm swings.
        px=min(x+8 if not profile else x+9,29); py=shoulder_y+9
        accessory(c,p.prop,px,py)
        hand=SKINS[p.skin]
        c.line([(px-3,py+1),(px-2,py+2),(px,py+2)],'#'+hand[1],2)
        c.line([(px-2,py+1),(px-1,py+1)],'#'+hand[3])
        c.dot(px,py+2,'#'+hand[3]);c.dot(px+1,py+2,'#'+hand[1])
    Face(c,x+1+(1 if stoop else 0),head_y,back,profile,p).head()
    return c.im.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if flip else c.im


def catalog():
    records=[]
    raw=ROOT/'sprites'
    raw.mkdir(exist_ok=True)
    for i,person in enumerate(PEOPLE,1):
        key=f'cfa-{i:02}'
        sheet=Image.new('RGBA',(W*4,H*8))
        for row in range(8):
            for frame in range(4):
                sheet.alpha_composite(frame_for(person,row%4,frame,row<4),(frame*W,row*H))
        with BytesIO() as data:
            sheet.save(data,format='PNG',optimize=True)
            texture=data.getvalue()
        (raw/f'{key}.png').write_bytes(texture)
        records.append(dict(id=key,name=person.name,group=person.group,role=person.role,age=person.age,
            height=person.height,note=person.note,accent='#'+person.colour,
            image='data:image/png;base64,'+b64encode(texture).decode('ascii')))
    return records


def contact_sheet():
    large=Image.new('RGB',(960,750),'#1c2934')
    draw=ImageDraw.Draw(large)
    for i,p in enumerate(PEOPLE):
        row,col=divmod(i,5)
        x,y=col*190+8,row*173+44
        draw.rectangle((x,y,x+176,y+161),fill=mix(p.colour,'172530',.74),outline=mix(p.colour,'20323b',.5))
        draw.line((x+122,y+30,x+122,y+145),fill='#687372')
        for j in range(7):
            draw.line((x+119,y+41+j*15,x+125,y+41+j*15),fill='#687372')
        im=frame_for(p,0,0,False).resize((108,156),Image.Resampling.NEAREST)
        large.paste(im,(x+26,y+1),im)
        draw.text((x+8,y+6),f'{i+1:02}',fill='#ead7ae')
        draw.text((x+138,y+122),f'{p.age}',fill='#f0c67f')
        draw.text((x+137,y+139),f'{p.height}',fill='#c0beb9')
    draw.text((16,16),'POLYTECH / CAMPUS FACES II',fill='#ffd18a',font=ImageFont.load_default(size=20))
    draw.text((848,20),'AGE / CM',fill='#c0beb9',font=ImageFont.load_default(size=13))
    large.save(ROOT/'contact-sheet.png',optimize=True)


if __name__=='__main__':
    data=catalog()
    contact_sheet()
    template=ROOT/'catalog.html.in'
    if template.exists():
        (ROOT/'index.html').write_text(template.read_text(encoding='utf-8').replace('__CATALOG__',
            json.dumps(data,ensure_ascii=False,separators=(',',':'))),encoding='utf-8')
