"""Generate the guards' pixel-art uniforms from the campus character cels."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageOps

ART = Path(__file__).resolve().parents[1] / "Assets/Resources/CampusArt"
W, H, STEPS = 36, 52, 4
LOOKS = (8, 10, 15)
WALK_POSES = 4
SEATED = WALK_POSES + 1
EQUIPPED = SEATED + 3
POSES = EQUIPPED + WALK_POSES
# The three uniform fabrics share a dark ink and a gold campus badge.
DARK = (30, 34, 47)
BELT = (45, 50, 63)
GOLD = (218, 172, 91)
BRASS = (156, 105, 61)
SHIRT = (125, 150, 155)
COATS = (
    ((38, 49, 62), (46, 65, 81), (54, 80, 99), (69, 98, 117), (94, 122, 137)),
    ((35, 51, 57), (43, 69, 74), (53, 86, 89), (68, 105, 106), (92, 130, 126)),
    ((40, 47, 67), (47, 64, 86), (55, 81, 109), (71, 100, 130), (99, 125, 148)),
)
TROUSERS = ((34, 42, 55), (41, 54, 68), (48, 65, 80), (57, 78, 93), (71, 91, 104))


def shade(palette, r, g, b, offset=0):
    tone = round((3 * r + 5 * g + 2 * b) / 10)
    if tone <= 51:
        return DARK
    return palette[max(0, min(len(palette) - 1, (tone - 50) // 27 + offset))]


def skin(r, g, b):
    return r >= 133 and 16 < r - g < 95 and 9 < g - b < 85


def uniform(source, model, back, seated):
    coat = COATS[model]
    top = source.getchannel("A").point(lambda a: 255 if a >= 110 else 0).getbbox()[1]
    result = source.copy()
    pixels = result.load()
    hand_offset = ((16, 20), (12, 17), (13, 16))[model]
    for y in range(top, H):
        for x in range(W):
            r, g, b, a = pixels[x, y]
            if not a:
                continue
            row = y - top
            if row < 7:
                # The cap sits above the face. Keep the warm pixels at the brow.
                if row < 5 or not skin(r, g, b):
                    pixels[x, y] = (*shade(coat, r, g, b, -1), a)
                continue
            if row < 12:
                continue
            if model == 1 and x < 14 and row < 17 and r < 77:
                continue
            # Preserve the source's neck and hands, including warm shadow pixels.
            hand = (21 <= row <= 27 and hand_offset[0] <= x <= hand_offset[1]) or (
                20 <= row <= 30 and x >= 23)
            if (row < 14 or hand) and skin(r, g, b):
                continue
            if seated and row > 19 and y < 42 and x > 13 and min(r, g, b) > 129:
                # Change the source tray into a dark tablet in the seated pose.
                tint = (86, 117, 129) if r + g + b > 644 else (58, 83, 98)
            elif (seated and row >= 25) or (not seated and row >= 33):
                tint = shade(TROUSERS, r, g, b, -1 if row > 43 else 0)
            elif not seated and row >= 24 and x < 15:
                # Keep the outline of the satchel, redrawn in the uniform's utility fabric.
                tint = shade(TROUSERS, r, g, b, -1)
            else:
                tint = shade(coat, r, g, b, -1 if back and 13 < x < 23 else 0)
            pixels[x, y] = (*tint, a)

    def put(x, row, shade_color):
        yp = top + row
        if 0 <= x < W and 0 <= yp < H and pixels[x, yp][3] >= 180:
            pixels[x, yp] = (*shade_color, 255)

    brim = 5
    for x in range(13, 24):
        if not skin(*source.getpixel((x, top + brim))[:3]):
            put(x, brim, coat[1])
    if not back:
        cap_badge = 21 if model != 2 else 18
        put(cap_badge, 3, GOLD)
        put(cap_badge - 1, 4, BRASS)
        put(cap_badge, 4, GOLD)

        # Collar, chest shield and radio are anchored to the unchanged coat silhouette.
        chest = 17 if model == 0 else 15
        put(chest + 4, 14, SHIRT)
        put(chest + 3, 15, SHIRT)
        put(chest + 3, 16, coat[3])
        put(chest, 16, GOLD)
        put(chest - 1, 16, BRASS)
        put(chest, 17, BRASS)
        for row in (18, 19, 20):
            put(21, row, coat[3] if row == 19 else DARK)
        if not seated:
            for x in (11, 12, 13):
                put(x, 29, BELT)
            put(12, 29, BRASS)
    else:
        for x in range(14, 23):
            put(x, 20, coat[2])
            put(x, 21, coat[3])
        for x in (17, 18, 20):
            put(x, 21, SHIRT)
    return result, top


def detector(image, model, top, back):
    # A thin graphite scanner with the warm edge and a one-pixel status LED.
    # Anchoring to the existing bent hand keeps the tool in place through the walk cycle.
    hand_x = (18, 15, 15)[model] if not back else 25
    hand_y = top + (23 if not back else 25)
    grip = image.getpixel((hand_x, hand_y))
    draw = ImageDraw.Draw(image)
    draw.polygon(((hand_x - 2, hand_y + 3), (hand_x - 3, hand_y + 1),
                  (hand_x + 3, hand_y - 4), (hand_x + 6, hand_y - 4),
                  (hand_x + 6, hand_y - 2), (hand_x + 3, hand_y),
                  (hand_x, hand_y + 3)), fill=DARK)
    draw.line(((hand_x, hand_y + 1), (hand_x + 5, hand_y - 3)), fill=(97, 122, 137))
    draw.point((hand_x + 5, hand_y - 2), fill=(146, 221, 175))
    if grip[3] == 255 and skin(*grip[:3]):
        draw.point((hand_x, hand_y), fill=grip)


def generate(art=ART):
    atlas = Image.new("RGBA", (W * STEPS * len(LOOKS), H * POSES))
    seats = Image.open(art / "student-seated.png").convert("RGBA")
    for model, look in enumerate(LOOKS):
        source = Image.open(art / f"student-{look}.png").convert("RGBA")
        for pose in range(POSES):
            equipped = pose >= EQUIPPED
            direction = pose - EQUIPPED if equipped else pose
            seated = SEATED <= pose < EQUIPPED
            for step in range(STEPS):
                if seated:
                    # Use the empty hands / eating scale cels for the working-at-a-desk gesture.
                    row = (3 + pose - SEATED) * STEPS + step
                    cel = seats.crop((look * W, row * H, (look + 1) * W, (row + 1) * H))
                else:
                    cel = source.crop((step * W, direction * H, (step + 1) * W, (direction + 1) * H))
                back = direction == 2 or pose == SEATED + 1
                left = direction == 1
                if left:
                    cel = ImageOps.mirror(cel)
                cel, top = uniform(cel, model, back, seated)
                if equipped:
                    detector(cel, model, top, back)
                if left:
                    cel = ImageOps.mirror(cel)
                atlas.paste(cel, ((model * STEPS + step) * W, pose * H))
    atlas.save(art / "campus-security.png", optimize=True)


if __name__ == "__main__":
    generate()
