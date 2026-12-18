"""U008: Greenlawn Cemetery and its chapel, painted to sit beside the original's street furniture.

Headstones, crosses, a ledger slab, an obelisk, an angel on her plinth, a family vault, the gate piers and the iron arch
over the gate, a wreath, the chapel's votive stand; the chapel's own stone and lancet windows (and the same windows lit),
and a slate roof. Seen from above like the rest, a standing stone shown by its face toward the path with a sliver of its
top, the way the original draws its fences.

    python Tools/art/u008_cemetery.py                 # writes Resources/Art/... and adds the sizes to Data/specs.json
    python Tools/art/u008_cemetery.py --sheet out.png # a contact sheet only

Needs Pillow and numpy.
"""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from u006_pieces import Piece, INK, RES, SS

ART = os.path.join(RES, "Art")
GRANITE, MARBLE, LIME, SLATE = (132, 130, 128), (196, 192, 182), (160, 150, 128), (92, 96, 104)
MOSS, BRONZE, IRON = (88, 104, 64), (92, 110, 96), (40, 40, 44)


def worn(p, x0, y0, x1, y1, n=3):
    """Moss and lichen in the stone's lower corners."""
    for _ in range(n):
        x = x0 + p.rng.random() * (x1 - x0)
        y = y1 - p.rng.random() * (y1 - y0) * .35
        p.dot(x, y, .5 + p.rng.random() * .9, MOSS, a=110)


def headstone(name, w, h, colour, top, seed):
    """A headstone seen from the path: its face, the top's sliver above it, lines cut in it."""
    p = Piece(name, w, h, "", seed)
    x0, x1, y0, y1 = 1.5, w - 1.5, 1.6, h - 1.6
    if top == "round":
        m = p.mask(); dd = ImageDraw.Draw(m)
        r = (x1 - x0) / 2
        dd.rectangle(p.s(x0, y0 + r * .55, x1, y1), fill=255)
        dd.ellipse(p.s(x0, y0, x1, y0 + r * 1.5), fill=255)
        p.paint(m, colour)
    elif top == "shoulder":
        p.poly([(x0, y1), (x0, y0 + 2.2), (x0 + 1.6, y0 + 2.2), (x0 + 2.4, y0), (x1 - 2.4, y0), (x1 - 1.6, y0 + 2.2), (x1, y0 + 2.2), (x1, y1)], colour)
    else:
        p.box(x0, y0, x1, y1, colour, r=.4)
    p.flat(x0 + .6, y0 + .8, x1 - .6, y0 + 1.5, tuple(min(255, int(c * 1.18)) for c in colour), a=150)   # the top, catching the light
    cx = (x0 + x1) / 2
    p.line([(cx - (x1 - x0) * .28, y0 + h * .42), (cx + (x1 - x0) * .28, y0 + h * .42)], (60, 56, 52), .35, 200)
    p.type(x0 + 2.2, y0 + h * .55, x1 - 2.2, y1 - 1.6, 1.1, (70, 66, 62), 150)
    worn(p, x0, y0, x1, y1)
    p.flat(x0 - .4, y1 - .6, x1 + .4, y1 + .4, (70, 74, 52), a=160)   # the turf at its foot
    return p.done(.55)


def cross(seed):
    p = Piece("props/grave_cross", 14, 16, "", seed)
    p.box(5.6, 1.2, 8.4, 13.2, MARBLE, r=.3)
    p.box(2.2, 4.0, 11.8, 6.8, MARBLE, r=.3)
    p.box(3.6, 12.6, 10.4, 15.0, GRANITE, r=.3)   # its plinth
    worn(p, 3.6, 10, 10.4, 15, 2)
    return p.done(.6)


def ledger(seed):
    """A slab over a grave, flat on the turf: a cross cut in it, a name, moss along the edges."""
    p = Piece("props/ledger", 16, 28, "", seed)
    p.box(1.4, 1.4, 14.6, 26.6, (150, 148, 140), r=.6, light=.08)
    p.line([(8, 5), (8, 13)], (88, 84, 78), .5, 210)
    p.line([(5.4, 7.6), (10.6, 7.6)], (88, 84, 78), .5, 210)
    p.type(3.6, 16, 12.4, 23.5, 1.3, (88, 84, 78), 150)
    for _ in range(7):
        side = p.rng.integers(4)
        x = 1.6 + p.rng.random() * 12.8 if side < 2 else (1.8 if side == 2 else 14.2)
        y = (1.8 if side == 0 else 26.2) if side < 2 else 1.6 + p.rng.random() * 24.8
        p.dot(x, y, .6 + p.rng.random() * .7, MOSS, a=120)
    return p.done(.2)


def obelisk(seed):
    p = Piece("props/obelisk", 16, 34, "", seed)
    p.box(1.6, 26.0, 14.4, 32.6, GRANITE, r=.3)                       # the plinth
    p.box(3.2, 22.8, 12.8, 26.6, (150, 148, 144), r=.3)
    p.poly([(5.0, 23.0), (6.2, 4.2), (8.0, 1.2), (9.8, 4.2), (11.0, 23.0)], (176, 172, 166))   # the needle
    p.line([(8.0, 2.0), (8.0, 22.6)], (236, 232, 222), .3, 120)       # its lit edge
    p.type(4.0, 28.0, 12.0, 31.4, 1.1, (70, 66, 62), 150)
    worn(p, 1.6, 26, 14.4, 32.6, 3)
    return p.done(.6)


def angel(seed):
    """A marble angel on a plinth, her wings raised, seen from the path."""
    p = Piece("props/angel", 30, 34, "", seed)
    p.box(5.0, 25.0, 25.0, 32.6, GRANITE, r=.4)
    p.box(7.0, 22.6, 23.0, 25.6, (150, 148, 144), r=.3)
    for s in (-1, 1):   # the wings
        cx = 15 + s * 2
        pts = [(cx, 9.0), (cx + s * 9.5, 2.0), (cx + s * 12.0, 6.5), (cx + s * 10.5, 14.0), (cx + s * 6.0, 19.0), (cx, 17.0)]
        p.poly(pts, (204, 200, 190))
        for k in range(4): p.line([(cx + s * (3 + k * 2), 6 + k * 1.6), (cx + s * (5 + k * 1.6), 13 + k)], (150, 146, 138), .3, 160)
    p.poly([(11.8, 22.8), (12.6, 11.0), (17.4, 11.0), (18.2, 22.8)], (214, 210, 200))   # her robe
    p.oval(12.8, 5.6, 17.2, 10.6, (218, 214, 204))                                      # her head, bowed
    p.line([(13.6, 16), (16.4, 14.4)], (160, 156, 148), .4, 180)                         # her arms folded
    worn(p, 5, 24, 25, 32.6, 4)
    return p.done(.6)


def vault(seed):
    """A family vault from above: its pitched stone roof, the pediment over the bronze door toward the path."""
    p = Piece("props/mausoleum", 60, 46, "", seed)
    p.box(2.0, 2.0, 58.0, 44.0, (120, 118, 114), r=.6)                  # the plinth round it
    p.poly([(5.0, 5.0), (55.0, 5.0), (55.0, 22.0), (5.0, 22.0)], (138, 136, 134))   # the roof, its far slope
    p.poly([(5.0, 22.0), (55.0, 22.0), (55.0, 36.0), (5.0, 36.0)], (164, 162, 158))  # its near slope, in the light
    p.line([(5.0, 22.0), (55.0, 22.0)], (200, 198, 192), .6, 220)                    # the ridge
    for x in np.arange(8, 54, 4.2): p.line([(x, 6), (x, 21.4)], (112, 110, 108), .25, 120)
    p.poly([(16.0, 36.0), (30.0, 31.6), (44.0, 36.0), (44.0, 43.0), (16.0, 43.0)], (184, 180, 172))   # the pediment and front
    p.box(25.0, 37.2, 35.0, 43.4, BRONZE, r=.3)                         # the door
    p.words("FAHEY", 30, 34.6, 2.6, (80, 76, 70), 220)
    worn(p, 4, 30, 56, 44, 6)
    return p.done(.6)


def pier(seed):
    p = Piece("props/gate_post", 14, 14, "", seed)
    p.box(1.4, 1.4, 12.6, 12.6, LIME, r=.4)
    p.box(3.0, 3.0, 11.0, 11.0, (184, 174, 150), r=.6)   # the cap
    p.dot(7, 7, 1.6, (150, 140, 118))
    worn(p, 1.4, 6, 12.6, 12.6, 3)
    return p.done(.6)


def arch(seed):
    """The iron arch over the gate: scrollwork, the name in cut-out letters, a cross at its crown."""
    p = Piece("props/cemetery_arch", 90, 18, "", seed)
    p.line([(3, 15.4), (87, 15.4)], IRON, 1.1)
    for k in range(60):
        t = k / 59
        x = 3 + t * 84
        y = 15.4 - math.sin(t * math.pi) * 9.0
        if k: p.line([(px, py), (x, y)], IRON, 1.1)
        px, py = x, y
    for x in np.arange(8, 84, 6): p.line([(x, 15.2), (x, 15.4 - math.sin((x - 3) / 84 * math.pi) * 9.0)], IRON, .45)
    p.words("GREENLAWN", 45, 10.6, 5.2, (226, 210, 150))
    p.line([(45, 1.0), (45, 6.4)], IRON, .8)
    p.line([(42.8, 2.8), (47.2, 2.8)], IRON, .8)
    return p.done(.4)


def wreath(seed):
    p = Piece("props/wreath", 12, 12, "", seed)
    p.oval(1.0, 1.0, 11.0, 11.0, (54, 86, 50))
    p.oval(3.6, 3.6, 8.4, 8.4, (70, 74, 52), line=0)
    for k in range(9):
        a = k / 9 * 6.283 + p.rng.random() * .3
        p.dot(6 + math.cos(a) * 3.8, 6 + math.sin(a) * 3.8, .9, [(196, 40, 44), (236, 226, 210), (226, 186, 60)][k % 3])
    return p.done(.4)


def candles(seed):
    """A votive stand: rows of small candles in red glass, a few of them lit, the box for the nickels."""
    p = Piece("interiors/candles", 32, 14, "", seed)
    p.box(1.2, 2.0, 30.8, 12.0, (60, 40, 28), r=.6)
    for row, y in enumerate((4.6, 8.8)):
        for k in range(7):
            x = 4.0 + k * 3.8 + row * 1.2
            p.oval(x - 1.3, y - 1.3, x + 1.3, y + 1.3, (150, 34, 30), line=.3)
            if p.rng.random() < .55:
                p.glow(x, y, 2.4, (255, 190, 110), 170)
                p.dot(x, y, .55, (255, 236, 180))
    p.box(27.6, 3.0, 30.0, 11.0, (120, 92, 52), r=.3)
    return p.done(.5)


def stone_wall(seed, lit=False):
    """The chapel's walls, in the facades' manner (256 x 192 for two storeys): rough limestone courses and two tall lancet
    windows of coloured glass; lit, only the glass, warm, the colours showing."""
    rng = np.random.default_rng(seed)
    W, H = 256, 192
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0) if lit else (150, 144, 128, 255))
    d = ImageDraw.Draw(im)
    if not lit:
        y = 0
        while y < H:
            h = int(rng.integers(14, 20))
            x = -int(rng.integers(0, 30))
            while x < W:
                w = int(rng.integers(26, 48))
                k = 0.86 + rng.random() * .2
                c = tuple(int(v * k) for v in (160, 152, 134))
                d.rectangle([x + 1, y + 1, x + w - 1, y + h - 1], fill=c + (255,))
                x += w
            d.line([(0, y), (W, y)], fill=(104, 98, 86, 255), width=1)
            y += h
        im = im.filter(ImageFilter.GaussianBlur(.6))
        d = ImageDraw.Draw(im)
    for cx in (64, 192):
        x0, x1, y0, y1 = cx - 17, cx + 17, 34, 176
        shape = [(x0, y1), (x0, y0 + 26)] + [(cx - 17 * math.cos(a), y0 + 26 - 30 * math.sin(a)) for a in np.linspace(0, math.pi, 24)] + [(x1, y1)]
        if not lit:
            d.polygon([(x - 0, y) for x, y in shape], fill=(118, 110, 96, 255))
            inner = [(cx + (x - cx) * .82, y0 + 6 + (y - y0) * .95) for x, y in shape]
            d.polygon(inner, fill=(34, 40, 58, 255))
        else:
            inner = [(cx + (x - cx) * .82, y0 + 6 + (y - y0) * .95) for x, y in shape]
            glass = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            gd = ImageDraw.Draw(glass)
            gd.polygon(inner, fill=(255, 210, 140, 235))
            for k, col in enumerate([(220, 90, 70), (90, 120, 210), (230, 190, 80), (120, 180, 110)]):
                for j in range(5):
                    yy = y0 + 30 + j * 26 + k * 6
                    gd.rectangle([cx - 11 + (k % 2) * 11, yy, cx - 2 + (k % 2) * 11, yy + 9], fill=col + (200,))
            mask = Image.new("L", (W, H), 0)
            ImageDraw.Draw(mask).polygon(inner, fill=255)
            im.paste(glass, (0, 0), mask)
            d = ImageDraw.Draw(im)
        # the leading
        for yy in range(y0 + 36, y1, 18): d.line([(cx - 14, yy), (cx + 14, yy)], fill=(30, 26, 24, 255 if not lit else 200), width=2)
        d.line([(cx, y0 + 8), (cx, y1 - 2)], fill=(30, 26, 24, 255 if not lit else 200), width=2)
    if not lit:
        d.rectangle([0, H - 8, W, H], fill=(118, 112, 98, 255))   # the plinth course
    return im


def slate(seed):
    """A slate roof, the courses laid along its length, a few slates lighter or slipped."""
    rng = np.random.default_rng(seed)
    W = 256
    im = Image.new("RGBA", (W, W), (70, 74, 82, 255))
    d = ImageDraw.Draw(im)
    for row, y in enumerate(range(0, W, 16)):
        x = -(row % 2) * 12
        while x < W:
            k = 0.84 + rng.random() * .28
            c = tuple(int(v * k) for v in SLATE)
            d.rectangle([x + 1, y + 1, x + 23, y + 15], fill=c + (255,))
            d.line([(x + 1, y + 15), (x + 23, y + 15)], fill=(40, 42, 48, 255))
            x += 24
    return im.filter(ImageFilter.GaussianBlur(.5))


def main():
    made = [
        ("props/headstone", headstone("props/headstone", 18, 12, GRANITE, "round", 11), (18, 12), "U008: a granite headstone with a rounded top, seen from the path (its face, a sliver of its top), a name cut in it, moss at its foot."),
        ("props/headstone_b", headstone("props/headstone_b", 16, 12, (112, 112, 118), "shoulder", 12), (16, 12), "U008: a darker granite headstone with shouldered corners."),
        ("props/headstone_c", headstone("props/headstone_c", 20, 10, MARBLE, "square", 13), (20, 10), "U008: a low white marble headstone, square-topped, weathered."),
        ("props/grave_cross", cross(14), (14, 16), "U008: a marble cross on a granite plinth."),
        ("props/ledger", ledger(15), (16, 28), "U008: a flat ledger slab over a grave, a cross cut in it, moss along its edges (not solid)."),
        ("props/obelisk", obelisk(16), (16, 34), "U008: a granite obelisk on its plinth, a family's names on the base."),
        ("props/angel", angel(17), (30, 34), "U008: a marble angel on a plinth, wings raised, head bowed."),
        ("props/mausoleum", vault(18), (60, 46), "U008: a family vault (FAHEY) from above: pitched stone roof, the pediment and bronze door toward the path."),
        ("props/gate_post", pier(19), (14, 14), "U008: a limestone gate pier with its cap, from above."),
        ("props/cemetery_arch", arch(20), (90, 18), "U008: the iron arch over Greenlawn's gate, GREENLAWN in cut letters, a cross at its crown (raised: drawn over the gate)."),
        ("props/wreath", wreath(21), (12, 12), "U008: a wreath of laurel with red, white and yellow flowers, laid on a grave (not solid)."),
        ("interiors/candles", candles(22), (32, 14), "U008: the chapel's votive stand, candles in red glass, some lit, the box for the nickels."),
    ]
    sheets = [("facades/chapel", stone_wall(31)), ("facades/chapel_lit", stone_wall(31, True)), ("roofs/slate", slate(32))]
    if "--sheet" in sys.argv:
        out = Image.new("RGB", (900, 560), (96, 92, 88))
        x = y = 5
        for name, im, *_r in made + [(n, i) for n, i in sheets]:
            k = min(180 / im.width, 120 / im.height, 4)
            im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS)
            if x + im.width > 895: x, y = 5, y + 140
            out.paste(im, (x, y), im)
            ImageDraw.Draw(out).text((x, y + 124), name.split("/")[1], fill="white")
            x += max(im.width, 90) + 10
        out.save(sys.argv[sys.argv.index("--sheet") + 1])
        return
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for name, im, size, note in made:
        im.save(os.path.join(ART, name + ".png"), optimize=True)
        specs[name] = {"kind": "sprite", "template_size": [float(im.width), float(im.height)], "display_size": [float(size[0]), float(size[1])], "notes": note}
    for name, im in sheets: im.save(os.path.join(ART, name + ".png"), optimize=True)
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    print(len(made) + len(sheets), "pieces")


if __name__ == "__main__": main()
