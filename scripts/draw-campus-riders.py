"""Generate Polytech rider cels from the campus portraits. Requires Pillow."""
from collections import Counter
import math
from pathlib import Path

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "UnityGame/Assets/Resources/CampusArt"
WIDTH, HEIGHT, FRAMES = 72, 66, 4
ROWS = (0, 2, 3)  # toward the camera, away, right
INK, TIRE, RIM, HUB = (38, 34, 39), (62, 58, 64), (125, 128, 120), (213, 203, 169)
FRAME_COLORS = ("549c95", "bd754f", "8275a5", "c69d59", "637ba1", "87924f")
JACKETS = (
    "b49372", "335d55", "bc8241", "6e465d", "b49372", "335d55", "58704e", "4d647c",
    "ad5e4d", "486486", "788757", "88599b", "c29357", "527976", "ae6689", "536b8e",
    "4f6b58", "484875", "69715c", "4d6656", "a75067", "337078", "94697b", "52637f",
)
LEGS = (
    "4d5663", "8e775e", "58475e", "5d6047", "4d5663", "8e775e", "4b465a", "5d6047",
    "4d5663", "8e775e", "58475e", "4b535d", "4d5663", "8e775e", "58475e", "525a47",
    "4d5663", "8e775e", "545367", "5d6047", "585368", "68705a", "4f5363", "4e5e56",
)

def rgb(hex_color, shift=0):
    return tuple(max(0, min(255, int(hex_color[index:index+2], 16)+shift)) for index in (0, 2, 4))

def tint(color, shift):
    return tuple(max(0, min(255, value+shift)) for value in color)

def project(direction, point, lateral=0):
    x, y = point
    if direction == 2:
        return round(x+lateral*.26), round(y+lateral*.28)
    return (
        round(35+(x-35)*.57+lateral*.92),
        round(y+(x-53)*.25 if direction == 0 else y-(x-19)*.25),
    )

def polygon(draw, points, color):
    draw.polygon(points, fill=color, outline=INK)

def tube(draw, a, b, color, width=3):
    draw.line((a, b), fill=INK, width=width)
    draw.line(((a[0], a[1]-1), (b[0], b[1]-1)), fill=color, width=1)

def wheel(draw, center, radius, direction, phase, little):
    x, y = center
    ry = radius
    rx = ry-1 if direction == 2 else round(ry*.59)
    draw.ellipse((x-rx, y-ry, x+rx, y+ry), fill=TIRE, outline=INK, width=1)
    if little:
        draw.ellipse((x-rx+2, y-ry+1, x+rx-2, y+ry-1), fill=RIM, outline=INK)
        draw.point((x, y), fill=HUB)
        draw.point((x-1, y+(-1 if phase%2 else 1)), fill=HUB)
        return
    draw.ellipse((x-rx+2, y-ry+2, x+rx-2, y+ry-2), fill=RIM)
    draw.ellipse((x-rx+3, y-ry+3, x+rx-3, y+ry-3), fill=(0, 0, 0, 0))
    for angle in (.16+phase*math.pi/8, 1.73+phase*math.pi/8):
        dx, dy = round((rx-3)*math.cos(angle)), round((ry-3)*math.sin(angle))
        draw.line(((x-dx, y-dy), (x+dx, y+dy)), fill=(103, 105, 101))
    draw.rectangle((x-1, y-1, x+1, y+1), fill=RIM)
    draw.point((x, y), fill=HUB)
    draw.point((x-rx+2, y-2+(phase%2)*2), fill=(221, 170, 104))

def jointed_limb(draw, points, color, stroke, highlight):
    draw.line(points, fill=INK, width=stroke, joint="curve")
    draw.line(points, fill=color, width=stroke-2, joint="curve")
    if highlight:
        start, bend = points[:2]
        draw.line(((start[0]-1,start[1]),(bend[0]-1,bend[1])), fill=tint(color, 18))

def boot(draw, foot, front, shade):
    x, y = foot
    tail = -2 if front else -1
    toe = 4 if front else 2
    polygon(draw, [(x+tail,y-4), (x+1,y-4), (x+toe,y-2), (x+toe,y), (x+tail,y)], shade)
    draw.line(((x+tail+1,y-1), (x+toe-1,y-1)), fill=(176, 154, 121))

def head_and_skin(look, direction):
    sheet = Image.open(ART / f"student-{look}.png").convert("RGBA")
    y = ROWS[direction]*52
    head = sheet.crop((0, y, 36, y+18))
    colors = Counter(
        (r, g, b)
        for r, g, b, a in sheet.crop((17, y+8, 27, y+17)).get_flattened_data()
        if a and r > 163 and 100 < g < r and b < g and g-r*.59 > 0
    )
    skin = colors.most_common(1)[0][0] if colors else (212, 161, 125)
    return head, skin

def paint(look, direction, phase, bike, head, skin):
    image = Image.new("RGBA", (WIDTH, HEIGHT))
    draw = ImageDraw.Draw(image)
    paintwork = rgb(FRAME_COLORS[look % len(FRAME_COLORS)])
    jacket, legs = rgb(JACKETS[look]), rgb(LEGS[look])

    def at(x, y, lateral=0):
        return project(direction, (x, y), lateral)

    if bike:
        rear, front = at(16, 54), at(54, 55)
        crank, saddle, down_tube, bar = at(34, 52), at(28, 36), at(49, 37), at(49, 31)
        wheel_order = (front, rear) if direction == 1 else (rear, front)
        for center in wheel_order:
            wheel(draw, center, 10, direction, phase, False)
        tube(draw, rear, crank, tint(paintwork,-16))
        tube(draw, rear, saddle, paintwork)
        tube(draw, saddle, crank, paintwork)
        tube(draw, crank, down_tube, paintwork, 4)
        tube(draw, saddle, down_tube, tint(paintwork,22))
        tube(draw, front, bar, paintwork, 4)
        draw.ellipse((crank[0]-2,crank[1]-2,crank[0]+2,crank[1]+2), fill=RIM, outline=INK)
        draw.line(((saddle[0]-4,saddle[1]),(saddle[0]+3,saddle[1])), fill=INK, width=3)
        draw.line(((saddle[0]-3,saddle[1]-1),(saddle[0]+1,saddle[1]-1)), fill=(103,82,73))
        hip, shoulder = (28,35), (36,23)
        head_center, head_top = at(39,7)
        handle = (49,31)
    else:
        rear, front, bar = at(20,59), at(54,59), at(50,30)
        wheel_order = (front, rear) if direction == 1 else (rear, front)
        for center in wheel_order:
            wheel(draw, center, 5, direction, phase, True)
        deck = [at(20,55,-2), at(52,55,-2), at(52,57,2), at(20,57,2)]
        polygon(draw, deck, tint(paintwork,-38))
        draw.line((at(22,55),at(51,55)), fill=RIM)
        tube(draw, front, at(52,48), paintwork, 4)
        tube(draw, at(52,48), bar, paintwork, 3)
        draw.line((at(51,48),at(50,39)), fill=tint(paintwork,34))
        draw.point(at(53,53), fill=(216,151,80))
        hip, shoulder = (35,35), (39,22)
        bob = (0, 1, 0, -1)[phase]
        shoulder = (shoulder[0],shoulder[1]+bob)
        head_center, head_top = at(40,5+bob)
        handle = (50,30)

    near_grip = at(*handle,6)
    far_grip = at(*handle,-6)
    if direction == 2:
        near_grip = (bar[0]+4,bar[1]+1)
        far_grip = (bar[0]-1,bar[1]-1)
    draw.line((far_grip,bar,near_grip), fill=INK, width=3)
    draw.line((far_grip,bar,near_grip), fill=HUB)

    def paint_leg(far):
        lateral = -4 if far else 4
        hip_screen = at(*hip,lateral)
        if bike:
            crank_angle = (phase+2*far)*math.pi/2
            ankle = (34+round(4*math.cos(crank_angle)), 52+round(4*math.sin(crank_angle)))
            knee = (40+(ankle[0]-34)//2, 40+(ankle[1]-52)//3)
            pedal = at(*ankle,lateral)
            draw.line((at(34,52,lateral),pedal), fill=RIM)
            draw.line(((pedal[0]-2,pedal[1]),(pedal[0]+3,pedal[1])), fill=INK, width=2)
        elif far:
            ankle, knee = (39,54),(38,45)
        else:
            ankle = ((35,53),(31,58),(23,63),(26,54))[phase]
            knee = ((39,44),(33,46),(31,48),(36,41))[phase]
        foot = at(*ankle,lateral)
        jointed_limb(draw,(hip_screen,at(*knee,lateral),foot),tint(legs,-21) if far else legs,6,not far)
        boot(draw,foot,direction==2,(73,63,59) if far else (84,73,66))

    def paint_arm(far):
        lateral = -5 if far else 5
        grip = far_grip if far else near_grip
        elbow = at(42 if bike else 44, 27 if bike else 26, lateral)
        jointed_limb(draw,(at(*shoulder,lateral),elbow,grip),tint(jacket,-22) if far else jacket,5,not far)
        x, y = grip
        draw.rectangle((x-1,y-1,x+1,y),fill=skin)
        draw.point((x,y-1),fill=tint(skin,17))

    paint_leg(True)
    paint_arm(True)
    if direction == 0:
        paint_leg(False)

    collar = at(shoulder[0]+1,shoulder[1]-4)
    chest = at(*shoulder,4)
    back = at(shoulder[0]-3,shoulder[1],-5)
    waist = at(*hip,4)
    lower_back = at(hip[0]-3,hip[1]+1,-4)
    polygon(draw,[collar,chest,waist,lower_back,back],jacket)
    draw.line(((collar[0]-1,collar[1]+3),(lower_back[0]+1,lower_back[1]-2)),fill=tint(jacket,22))
    draw.point((waist[0]-1,waist[1]-1),fill=tint(jacket,-17))

    if direction:
        # The backpack and front edge of the shirt stay readable as the torso leans.
        bag_x, bag_y = at(31 if bike else 35,27 if bike else 28,-2)
        bag_w = 4 if direction == 2 else 5
        polygon(draw,[(bag_x-bag_w,bag_y-3),(bag_x+3,bag_y-4),(bag_x+4,bag_y+2),
                      (bag_x+2,bag_y+5),(bag_x-bag_w,bag_y+4)],(116,84,66))
        draw.line(((bag_x-bag_w+1,bag_y-2),(bag_x+2,bag_y-3)),fill=(172,129,85))
        draw.line(((bag_x-bag_w+1,bag_y+2),(bag_x+2,bag_y+2)),fill=(146,109,77))
        draw.point((bag_x,bag_y+3),fill=(191,154,96))

    if direction:
        paint_leg(False)
    paint_arm(False)

    if direction == 0:
        # In the oncoming pose the grips and lamps sit in front of the rider.
        draw.point(bar,fill=HUB)
        draw.rectangle((bar[0]-1,bar[1]+2,bar[0]+1,bar[1]+3),fill=(249,220,143))
    elif direction == 1:
        draw.point((rear[0],rear[1]-6),fill=(215,110,82))
    else:
        draw.line(((bar[0]+1,bar[1]+4),(bar[0]+3,bar[1]+4)),fill=(248,209,127))
        draw.point((rear[0]-3,rear[1]-6),fill=(201,112,83))

    image.alpha_composite(head,(head_center-18,head_top))
    return image

def main():
    sheets = [Image.new("RGBA",(WIDTH*FRAMES*len(ROWS),HEIGHT*len(JACKETS))) for _ in range(2)]
    for look in range(len(JACKETS)):
        for direction in range(len(ROWS)):
            head, skin = head_and_skin(look,direction)
            for phase in range(FRAMES):
                offset = (WIDTH*(direction*FRAMES+phase),HEIGHT*look)
                for i,sheet in enumerate(sheets):
                    sheet.paste(paint(look,direction,phase,i==0,head,skin),offset)
    for sheet,name in zip(sheets,("bicycle","scooter"),strict=True):
        sheet.save(ART / f"campus-rider-{name}.png",optimize=True)

if __name__ == "__main__":
    main()
