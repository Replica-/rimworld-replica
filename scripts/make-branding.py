"""Draws the branding images for every mod: About/ModIcon.png (the icon in the
game's mod list), About/Preview.png (the picture in the mod list and on the
Steam Workshop) and branding/banner.png for the workspace README.

Run from anywhere:  python scripts/make-branding.py
Needs Pillow (pip install pillow) and Windows' Segoe UI fonts.
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONTS = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts")

BADGE = 1024  # badges are drawn at this size and scaled down

INK = (226, 232, 238)
DIM = (150, 160, 172)


def font(bold, size):
    return ImageFont.truetype(os.path.join(FONTS, "segoeuib.ttf" if bold else "segoeui.ttf"), size)


def mix(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def vertical_gradient(size, top, bottom):
    w, h = size
    img = Image.new("RGBA", size)
    d = ImageDraw.Draw(img)
    for y in range(h):
        d.line([(0, y), (w, y)], fill=mix(top, bottom, y / max(1, h - 1)) + (255,))
    return img


def layer():
    return Image.new("RGBA", (BADGE, BADGE), (0, 0, 0, 0))


def mask_of(draw_fn):
    m = Image.new("L", (BADGE, BADGE), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def paste_masked(base, src, mask):
    clear = layer()
    base.alpha_composite(Image.composite(src, clear, mask))


def quad(p0, p1, p2, steps=24):
    pts = []
    for i in range(steps + 1):
        t = i / steps
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]
        pts.append((x, y))
    return pts


# ---------------------------------------------------------------- emblems

def emblem_portraits(img, accent):
    d = ImageDraw.Draw(img)
    card = (262, 196, 762, 760)
    d.rounded_rectangle(card, 64, fill=(52, 62, 74))
    # Portrait light from above
    paste_masked(img, vertical_gradient((BADGE, BADGE), (78, 96, 110), (40, 48, 58)),
                 mask_of(lambda m: m.rounded_rectangle(card, 64, fill=255)))
    # Head and shoulders, clipped to the card
    person = layer()
    p = ImageDraw.Draw(person)
    skin = (214, 220, 228)
    p.ellipse((402, 300, 622, 520), fill=skin)
    p.ellipse((300, 560, 724, 920), fill=skin)
    paste_masked(img, person, mask_of(lambda m: m.rounded_rectangle(card, 64, fill=255)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(card, 64, outline=accent, width=22)
    # Mood bar
    d.rounded_rectangle((262, 800, 762, 852), 26, fill=(30, 36, 44))
    d.rounded_rectangle((262, 800, 612, 852), 26, fill=(112, 204, 116))
    # Marker: a gold diamond pinned to the corner
    cx, cy, r = 748, 214, 96
    d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=(26, 30, 36))
    r2 = r - 22
    d.polygon([(cx, cy - r2), (cx + r2, cy), (cx, cy + r2), (cx - r2, cy)], fill=(244, 194, 64))
    r3 = 26
    d.polygon([(cx, cy - r3), (cx + r3, cy), (cx, cy + r3), (cx - r3, cy)], fill=(255, 236, 170))


def emblem_missions(img, accent):
    d = ImageDraw.Draw(img)
    sheet = (196, 236, 790, 800)
    d.rounded_rectangle(sheet, 36, fill=(30, 78, 140))
    grid = layer()
    g = ImageDraw.Draw(grid)
    for x in range(196, 791, 54):
        g.line([(x, 236), (x, 800)], fill=(80, 130, 196, 255), width=5)
    for y in range(236, 801, 54):
        g.line([(196, y), (790, y)], fill=(80, 130, 196, 255), width=5)
    paste_masked(img, grid, mask_of(lambda m: m.rounded_rectangle(sheet, 36, fill=255)))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(sheet, 36, outline=accent, width=20)
    # Floor plan in white chalk: two rooms, doors, a bed and a table
    wall = (226, 238, 252)
    w = 26
    walls = [
        [(386, 710), (276, 710), (276, 326), (610, 326), (610, 710), (466, 710)],  # outer, door at bottom
        [(276, 500), (380, 500)],  # dividing wall, door gap to the right
        [(456, 500), (610, 500)],
    ]
    for seg in walls:
        d.line(seg, fill=wall, width=w, joint="curve")
        for x, y in (seg[0], seg[-1]):
            d.rectangle((x - w // 2, y - w // 2, x + w // 2, y + w // 2), fill=wall)
    furn = (150, 190, 236)
    d.rounded_rectangle((320, 366, 404, 470), 10, outline=furn, width=12)  # bed
    d.rectangle((320, 366, 404, 398), fill=furn)  # pillow end
    d.rounded_rectangle((470, 570, 566, 650), 10, outline=furn, width=12)  # table
    # Mission flag planted on the sheet
    d.line([(712, 760), (712, 268)], fill=(26, 30, 36), width=40)
    d.line([(712, 760), (712, 268)], fill=(236, 240, 246), width=22)
    d.polygon([(723, 270), (872, 330), (723, 392)], fill=(26, 30, 36))
    d.polygon([(723, 290), (842, 330), (723, 372)], fill=(240, 140, 58))
    d.ellipse((672, 740, 752, 790), fill=(26, 30, 36))
    d.ellipse((686, 748, 738, 782), fill=(236, 240, 246))


def shield_points():
    left = quad((512, 200), (400, 250), (262, 258))[:-1] + \
        quad((262, 258), (262, 390), (262, 520))[:-1] + quad((262, 520), (276, 740), (512, 860))
    right = [(BADGE - x, y) for x, y in reversed(left)]
    return left + right


def emblem_defensive(img, accent):
    pts = shield_points()
    paste_masked(img, vertical_gradient((BADGE, BADGE), (176, 74, 56), (96, 34, 30)),
                 mask_of(lambda m: m.polygon(pts, fill=255)))
    d = ImageDraw.Draw(img)
    d.line(pts + [pts[0]], fill=mix(accent, (255, 255, 255), 0.25), width=22, joint="curve")
    # Reticle over the spot to hold
    white = (240, 236, 230)
    cx, cy = 512, 500
    d.ellipse((cx - 150, cy - 150, cx + 150, cy + 150), outline=white, width=22)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        d.line([(cx + dx * 92, cy + dy * 92), (cx + dx * 214, cy + dy * 214)], fill=white, width=22)
    d.ellipse((cx - 32, cy - 32, cx + 32, cy + 32), fill=white)


def emblem_ui(img, accent):
    cx, cy, r = 512, 512, 318
    disc = lambda m: m.ellipse((cx - r, cy - r, cx + r, cy + r), fill=255)
    sky = vertical_gradient((BADGE, BADGE), (52, 104, 178), (152, 200, 238))
    paste_masked(img, sky, mask_of(disc))
    # Sun with a soft glow, up on the morning side
    glow = layer()
    ImageDraw.Draw(glow).ellipse((222, 222, 502, 502), fill=(255, 226, 140, 150))
    glow = glow.filter(ImageFilter.GaussianBlur(40))
    paste_masked(img, glow, mask_of(disc))
    d = ImageDraw.Draw(img)
    d.ellipse((292, 292, 432, 432), fill=(255, 214, 92))
    # Cloud
    cloud = (246, 248, 252)
    for box in ((520, 360, 660, 500), (600, 320, 760, 480), (690, 380, 800, 490)):
        d.ellipse(box, fill=cloud)
    d.rounded_rectangle((540, 430, 790, 500), 35, fill=cloud)
    # Ground below the horizon
    ground = vertical_gradient((BADGE, BADGE), (78, 98, 66), (44, 56, 40))
    paste_masked(img, ground, mask_of(lambda m: (m.ellipse((cx - r, cy - r, cx + r, cy + r), fill=255),
                                                   m.rectangle((0, 0, BADGE, cy + 40), fill=0))))
    d = ImageDraw.Draw(img)
    d.line([(cx - r, cy + 40), (cx + r, cy + 40)], fill=(32, 40, 30), width=10)
    # Rim with hour marks at 6, 12 and 18
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=accent, width=26)
    for ang in (180, 270, 0):
        a = math.radians(ang)
        x0, y0 = cx + math.cos(a) * (r - 62), cy + math.sin(a) * (r - 62)
        x1, y1 = cx + math.cos(a) * (r - 14), cy + math.sin(a) * (r - 14)
        d.line([(x0, y0), (x1, y1)], fill=accent, width=22)


MODS = [
    {
        "folder": "rimworld-replica-portraits-markers",
        "name": "Portraits & Markers",
        "tagline": "A better colonist bar: mechs and animals, adjustable portraits, mood, need bars and markers on your pawns.",
        "accent": (64, 186, 170),
        "emblem": emblem_portraits,
    },
    {
        "folder": "rimworld-replica-missions-blueprints",
        "name": "Missions & Blueprints",
        "tagline": "Shuttle missions that remember their crew and supplies. Copy part of your base and build it again anywhere.",
        "accent": (82, 150, 224),
        "emblem": emblem_missions,
    },
    {
        "folder": "rimworld-replica-defensive-positions",
        "name": "Defensive Positions",
        "tagline": "Save where everyone stands in a fight. One click drafts them and sends them to their spots.",
        "accent": (214, 96, 70),
        "emblem": emblem_defensive,
    },
    {
        "folder": "rimworld-replica-hud-editor",
        "name": "UI",
        "tagline": "Drag, resize and restyle your HUD, with gradients, a sky dial, and the UI mods you'd miss, in one.",
        "accent": (230, 172, 62),
        "emblem": emblem_ui,
    },
]


# ---------------------------------------------------------------- badge

def badge(mod):
    img = layer()
    shape = (24, 24, BADGE - 24, BADGE - 24)
    bg = vertical_gradient((BADGE, BADGE), (46, 54, 66), (20, 24, 30))
    paste_masked(img, bg, mask_of(lambda m: m.rounded_rectangle(shape, 210, fill=255)))
    # Soft accent glow behind the emblem
    glow = layer()
    ImageDraw.Draw(glow).ellipse((212, 212, 812, 812), fill=mod["accent"] + (70,))
    glow = glow.filter(ImageFilter.GaussianBlur(110))
    paste_masked(img, glow, mask_of(lambda m: m.rounded_rectangle(shape, 210, fill=255)))
    mod["emblem"](img, mod["accent"])
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(shape, 210, outline=mod["accent"], width=26)
    # Faint inner bevel line (blended, not painted over)
    line = layer()
    ImageDraw.Draw(line).rounded_rectangle((62, 62, BADGE - 62, BADGE - 62), 174,
                                           outline=(255, 255, 255, 26), width=5)
    img.alpha_composite(line)
    return img


def scaled(img, size):
    return img.resize((size, size), Image.LANCZOS)


# ---------------------------------------------------------------- preview

def wrap(text, fnt, width, draw):
    lines, line = [], ""
    for word in text.split():
        trial = (line + " " + word).strip()
        if draw.textlength(trial, font=fnt) <= width:
            line = trial
        else:
            lines.append(line)
            line = word
    lines.append(line)
    return lines


def spaced(draw, xy, text, fnt, fill, spacing):
    x, y = xy
    for ch in text:
        draw.text((x, y), ch, font=fnt, fill=fill)
        x += draw.textlength(ch, font=fnt) + spacing


def background(size, accent):
    w, h = size
    img = vertical_gradient(size, (30, 35, 43), (14, 16, 20))
    # Faint accent light from the left, and a fine diagonal hatch
    glow = Image.new("RGBA", size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((-h // 2, -h // 4, h, h + h // 4), fill=accent + (40,))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(h // 5)))
    hatch = Image.new("RGBA", size, (0, 0, 0, 0))
    hd = ImageDraw.Draw(hatch)
    for x in range(-h, w, 28):
        hd.line([(x, h), (x + h, 0)], fill=(255, 255, 255, 7), width=2)
    img.alpha_composite(hatch)
    return img


def preview(mod, b):
    S = 2
    W, H = 640 * S, 360 * S
    img = background((W, H), mod["accent"])
    d = ImageDraw.Draw(img)
    size = 264 * S
    img.alpha_composite(scaled(b, size), (36 * S, (H - size) // 2))
    x = 332 * S
    width = W - x - 30 * S
    spaced(d, (x, 74 * S), "RIMWORLD REPLICA", font(True, 15 * S), mod["accent"], 3 * S)
    title_font = font(True, (52 if len(mod["name"]) < 4 else 34) * S)
    y = 98 * S
    for line in wrap(mod["name"], title_font, width, d):
        d.text((x, y), line, font=title_font, fill=INK)
        y += round(title_font.size * 1.18)
    y += 8 * S
    d.line([(x, y), (x + 56 * S, y)], fill=mod["accent"], width=4 * S)
    y += 18 * S
    body = font(False, 16 * S)
    for line in wrap(mod["tagline"], body, width, d):
        d.text((x, y), line, font=body, fill=DIM)
        y += round(body.size * 1.4)
    foot = font(False, 12 * S)
    d.text((x, H - 40 * S), "RimWorld 1.7  \u00b7  Requires Harmony", font=foot, fill=(110, 118, 128))
    d.rectangle((0, H - 6 * S, W, H), fill=mod["accent"])
    return img.resize((640, 360), Image.LANCZOS).convert("RGB")


def banner(badges):
    S = 2
    W, H = 1280 * S, 320 * S
    img = background((W, H), (120, 130, 150))
    d = ImageDraw.Draw(img)
    spaced(d, (64 * S, 92 * S), "RIMWORLD", font(True, 26 * S), DIM, 8 * S)
    d.text((60 * S, 120 * S), "Replica", font=font(True, 84 * S), fill=INK)
    d.text((66 * S, 236 * S), "Mods for RimWorld 1.7", font=font(False, 20 * S), fill=DIM)
    size, gap = 150 * S, 28 * S
    x = W - 56 * S - len(badges) * size - (len(badges) - 1) * gap
    for mod, b in badges:
        img.alpha_composite(scaled(b, size), (x, 64 * S))
        label = mod["name"].replace(" & ", " &\n") if mod["name"] != "UI" else "UI"
        ly = 64 * S + size + 12 * S
        for line in label.split("\n"):
            f = font(True, 14 * S)
            d.text((x + (size - d.textlength(line, font=f)) // 2, ly), line, font=f, fill=mod["accent"])
            ly += 18 * S
        x += size + gap
    d.rectangle((0, H - 6 * S, W, H), fill=(230, 172, 62))
    stripe = W // len(badges)
    for i, (mod, _) in enumerate(badges):
        d.rectangle((i * stripe, H - 6 * S, (i + 1) * stripe, H), fill=mod["accent"])
    return img.resize((1280, 320), Image.LANCZOS).convert("RGB")


def main():
    made = []
    for mod in MODS:
        about = os.path.join(ROOT, "Mods", mod["folder"], "About")
        assert os.path.isdir(about), about
        b = badge(mod)
        scaled(b, 128).save(os.path.join(about, "ModIcon.png"), optimize=True)
        preview(mod, b).save(os.path.join(about, "Preview.png"), optimize=True)
        made.append((mod, b))
        print("made", mod["folder"])
    out = os.path.join(ROOT, "branding")
    os.makedirs(out, exist_ok=True)
    banner(made).save(os.path.join(out, "banner.png"), optimize=True)
    sheet = Image.new("RGBA", (4 * 272, 272), (0, 0, 0, 0))
    for i, (_, b) in enumerate(made):
        sheet.alpha_composite(scaled(b, 256), (i * 272 + 8, 8))
    sheet.save(os.path.join(out, "badges.png"), optimize=True)
    print("made branding/banner.png and branding/badges.png")


if __name__ == "__main__":
    main()
