"""Rebuild the point-sampled rain sprites from the game's character sheets (Pillow)."""
from pathlib import Path
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusArt"
WIDTH, HEIGHT = 52, 64
STUDENTS, CLEANERS = 24, 3
WALK_ROWS, SEAT_ROWS = 20, 12
INK = (41, 38, 48, 255)
CLOTH = (
    (145, 89, 84), (76, 110, 108), (160, 122, 74), (109, 91, 128),
    (74, 106, 133), (113, 128, 88), (162, 103, 76), (119, 90, 112),
)


def shade(color, factor):
    return (*[min(255, round(channel * factor)) for channel in color], 255)


def rain_frame(source, look, toward, step):
    result = Image.new("RGBA", (WIDTH, HEIGHT))
    alpha = source.getchannel("A")
    bounds = alpha.point(lambda a: 255 if a > 110 else 0).getbbox()
    if not bounds:
        return result

    left, top, right, bottom = bounds
    dx = (WIDTH - source.width) // 2
    dy = HEIGHT - source.height
    rim = max(11, top + dy - 4)
    center = (left + right) // 2 + dx + toward * (3 + step % 2)
    hand_y = top + round((bottom - top) * .59)
    cast = [x for x in range(left, right) if alpha.getpixel((x, hand_y)) > 110]
    grip = ((cast[-1] if toward > 0 else cast[0]) if cast else
            (right - 1 if toward > 0 else left)) + dx
    hand_y += dy
    grip += toward
    tint = CLOTH[(look * 5 + look // 6) % len(CLOTH)]
    draw = ImageDraw.Draw(result)

    # Narrow steel shaft, behind the shoulder, with a grip at the hand.
    tip = (center, rim - 7)
    handle = (grip, hand_y)
    draw.line((tip, handle), fill=INK, width=2)
    draw.line(((center + toward, rim - 3), (grip, hand_y - 3)),
              fill=(172, 171, 151, 255))
    result.alpha_composite(source, (dx, dy))
    draw.line((handle, (grip, hand_y + 2), (grip - toward, hand_y + 3),
               (grip - toward * 2, hand_y + 2)), fill=INK, width=1)

    # Curved canopy with asymmetric panels, ribs and a scalloped lip.
    widths = (2, 6, 9, 11, 12, 14, 15, 15, 16, 16)
    for row, width in enumerate(widths):
        y = rim - len(widths) + row + 1
        for offset in range(-width, width + 1):
            panel = offset / max(1, width)
            raised = row == len(widths) - 1 and (abs(offset) % 8) in (2, 3, 4)
            if raised:
                continue
            edge = row == 0 or row == len(widths) - 1 or abs(offset) == width
            rib = abs(abs(offset) - round(width * .43)) == 0 and row > 2
            light = (.96 if panel < -.43 else 1.16 if panel < .12 else
                     1.03 if panel < .43 else .81)
            if rib:
                light *= .82
            if row >= 7:
                light *= .86
            draw.point((center + offset, y), fill=INK if edge else shade(tint, light))
    draw.point((center, rim - 10), fill=INK)
    draw.line((center - 3, rim - 7, center + 2, rim - 7), fill=shade(tint, 1.36))
    return result


def cut(sheet, x, y, width, height):
    return sheet.crop((x, y, x + width, y + height))


def save_atlas():
    atlas = Image.new("RGBA", ((STUDENTS + CLEANERS) * WIDTH, (WALK_ROWS + SEAT_ROWS) * HEIGHT))
    seated = [Image.open(ART / name).convert("RGBA") for name in
              ("student-seated.png", "student-seated-autumn.png")]

    def place(sprite, look, row, toward, step):
        atlas.alpha_composite(rain_frame(sprite, look, toward, step), (look * WIDTH, row * HEIGHT))

    for look in range(STUDENTS):
        standing = Image.open(ART / f"student-{look}.png").convert("RGBA")
        for pose in range(5):
            for frame in range(4):
                place(cut(standing, frame * 36, pose * 52, 36, 52), look, pose * 4 + frame,
                      -1 if pose == 1 else 1, frame)
        for row in range(SEAT_ROWS):
            place(cut(seated[look // 16], (look % 16) * 36, row * 52, 36, 52), look,
                  WALK_ROWS + row, 1, row % 4)

    for cleaner in range(CLEANERS):
        sheet = Image.open(ART / f"service-worker-{cleaner}.png").convert("RGBA")
        for frame in range(4):
            place(cut(sheet, frame * 40, 0, 40, 54), STUDENTS + cleaner, frame, 1, frame)

    atlas.save(ART / "campus-rain.png", optimize=True)


if __name__ == "__main__":
    save_atlas()
