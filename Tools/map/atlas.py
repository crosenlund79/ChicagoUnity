"""U005: draws the game's street atlas - an original drawing in the manner of a printed city map of 1932 - from the
city's own layout (layout.json, written by the game: "Chicago 1932.exe" -smoke <folder> u005views).

    python Tools/map/atlas.py            the nine sheets, the paper and the small map in the corner
    python Tools/map/atlas.py preview    one small picture of the whole, for a look

Everything is drawn here from shapes and the game's own typeface (Caladea); nothing is traced or taken from a real map.
Names that must stay sharp at every distance (streets, districts, places) are set by the game, over this.
"""
import json, math, os, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "../../Assets/Chicago/Resources/Art/map")
FONTS = os.path.join(HERE, "../../Assets/Chicago/Resources/Fonts")
L = json.load(open(os.path.join(HERE, "layout.json"), encoding="utf8"))
BX, BY, BW, BH = L["bounds"]
MARGIN = 300                                   # map pixels of sheet beyond the city (CityMap.SheetMargin)

PAPER, STREET, INK, INK2 = "#eadfc3", "#f8f2e0", "#43321f", "#7b6546"
TINT = {"riverside": "#ecd2a4", "halloran": "#dcd6ab", "yards": "#dfc6b4", "market": "#eec7a2", "terrace": "#cfd8bf"}
AVENUE, WATER, WATERLINE, PARK, TREE = "#f4cf7c", "#b4cfcd", "#6f9a9b", "#b7c891", "#6d8552"
RED, RAIL, LOT, QUAY = "#b5432e", "#2b2420", "#e2d6b6", "#8a7a5e"


def rgb(h): return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))
def shade(h, k): return tuple(max(0, min(255, int(v * k))) for v in rgb(h))
def mix(a, b, t): return tuple(int(x + (y - x) * t) for x, y in zip(rgb(a), rgb(b)))


def cemetery(l):
    """A lot that is a burial ground: one of the city's landmarks named a cemetery stands in it (U008, Greenlawn)."""
    x, y, w, h = l["rect"]
    return any("Cemetery" in m["label"] and x <= m["pos"][0] <= x + w and y <= m["pos"][1] <= y + h for m in L["landmarks"])


def district(x, y):
    for d in L["districts"]:
        a, b, w, h = d["bounds"] if d["id"] != "riverside" else d["play"]
        a, b, w, h = d["play"]
        if a <= x < a + w and b <= y < b + h: return d["id"]
    best = min(L["districts"], key=lambda d: max(d["play"][0] - x, 0, x - d["play"][0] - d["play"][2]) + max(d["play"][1] - y, 0, y - d["play"][1] - d["play"][3]))
    return best["id"]


class Sheet:
    """A window on the city: map pixels from (x, y), k picture pixels to each."""
    def __init__(s, x, y, w, h, k, small=False):
        s.x, s.y, s.k, s.small = x, y, k, small
        s.im = Image.new("RGB", (round(w * k), round(h * k)), rgb(PAPER))
        s.d = ImageDraw.Draw(s.im)
    def p(s, x, y): return ((x - s.x) * s.k, (y - s.y) * s.k)
    def rect(s, r, fill=None, line=None, width=0, grow=0):
        a, b = s.p(r[0] - grow, r[1] - grow); c, d = s.p(r[0] + r[2] + grow, r[1] + r[3] + grow)
        if c < 0 or d < 0 or a > s.im.width or b > s.im.height or c - a < .5 or d - b < .5: return
        s.d.rectangle([a, b, c - 1, d - 1], fill=fill, outline=line, width=max(1, round(width * s.k)) if line else 0)
    def line(s, pts, fill, width): s.d.line([s.p(*p) for p in pts], fill=fill, width=max(1, round(width * s.k)))
    def dot(s, x, y, r, fill, line=None, width=0):
        a, b = s.p(x, y); r *= s.k
        if a < -r or b < -r or a > s.im.width + r or b > s.im.height + r: return
        s.d.ellipse([a - r, b - r, a + r, b + r], fill=fill, outline=line, width=max(1, round(width * s.k)) if line else 0)
    def poly(s, pts, fill, line=None, width=0):
        q = [s.p(*p) for p in pts]; s.d.polygon(q, fill=fill)
        if line: s.d.line(q + [q[0]], fill=line, width=max(1, round(width * s.k)), joint="curve")
    def text(s, x, y, words, size, fill, font="Caladea-Bold", spacing=0, turn=0):
        f = ImageFont.truetype(os.path.join(FONTS, font + ".ttf"), max(4, round(size * s.k)))
        gap = spacing * size * s.k
        w = sum(f.getlength(c) + gap for c in words) - gap
        box = f.getbbox("H")   # centred on its capitals
        t = Image.new("L", (round(w) + 8, (box[3] - box[1]) * 2 + 8), 0)
        d, at = ImageDraw.Draw(t), 4
        for c in words: d.text((at, t.height / 2 - (box[1] + box[3]) / 2), c, font=f, fill=255); at += f.getlength(c) + gap
        if turn: t = t.rotate(turn, expand=True, resample=Image.BICUBIC)
        a, b = s.p(x, y)
        s.im.paste(Image.new("RGB", t.size, fill), (round(a - t.width / 2), round(b - t.height / 2)), t)


def tracks(s, a, b, gauge, tie, every, ink, rail, long=1.0):
    """A railway as atlases draw it: rails with ties across."""
    along = math.hypot(b[0] - a[0], b[1] - a[1])
    ux, uy = (b[0] - a[0]) / along, (b[1] - a[1]) / along
    s.line([a, b], ink, rail)
    n = int(along / every)
    for i in range(n + 1):
        x, y = a[0] + ux * i * every, a[1] + uy * i * every
        s.line([(x - uy * gauge * long, y + ux * gauge * long), (x + uy * gauge * long, y - ux * gauge * long)], ink, tie)


def city(s):
    small = s.small
    # what lies beyond the streets: the sheet's own paper; the far bank
    for r in L["water"]: s.rect(r, WATER)
    for l in L["lots"]:
        if l["rect"][0] >= BX + BW - 520: s.rect(l["rect"], mix(PAPER, LOT, .6))
    # waterlines along both banks, closer together at the shore
    for r in L["water"]:
        x, y, w, h = r
        for k, off in enumerate((14, 36, 66, 106, 158)):
            c = mix(WATER, WATERLINE, .75 - k * .13)
            if h > w: s.line([(x + off, y), (x + off, y + h)], c, 5); s.line([(x + w - off, y), (x + w - off, y + h)], c, 5)
            else: s.line([(x, y + off), (x + w, y + off)], c, 5); s.line([(x, y + h - off), (x + w, y + h - off)], c, 5) if off < h / 2 else None
    # blocks, in their ward's printed tint, with a drawn edge: the streets are the paper left between them
    for st in L["streets"]: s.rect(st["rect"], AVENUE if st["avenue"] else STREET)
    for st in L["streets"]:
        if st["avenue"]: s.rect(st["rect"], AVENUE)
    for j in L["junctions"]: s.rect(j, AVENUE if any(st["avenue"] and st["rect"][0] <= j[0] + 1 and st["rect"][0] + st["rect"][2] >= j[0] + j[2] - 1 and st["rect"][1] <= j[1] + 1 and st["rect"][1] + st["rect"][3] >= j[1] + j[3] - 1 for st in L["streets"]) else STREET)
    for b in L["blocks"]:
        t = TINT[district(b[0] + b[2] / 2, b[1] + b[3] / 2)]
        s.rect(b, rgb(t), shade(t, .55), 16 if small else 11)
    for l in L["lots"]:
        x, y, w, h = l["rect"]
        if x >= BX + BW - 520: continue
        t = TINT[district(x + w / 2, y + h / 2)]
        if l["kind"] == "grass": s.rect(l["rect"], PARK, shade(PARK, .72), 8)
        elif w * h > 60000 and h > 60: s.rect(l["rect"], mix(t, "#ffffff", .25))
    for a in L["alleys"]:
        s.rect(a["rect"], STREET)
        x, y, w, h = a["rect"]
        for e in ([(x, y), (x + w, y)], [(x, y + h), (x + w, y + h)]) if w > h else ([(x, y), (x, y + h)], [(x + w, y), (x + w, y + h)]): s.line(e, INK2, 5)
    # houses: a block's fronts as one tinted mass with party lines, public and named houses in red
    named = {i["building"] for i in L["interiors"] if i["marker"]} | {i["building"] for i in L["interiors"] if i["id"] in ("city_hall", "doran_office", "regulars_club", "quilty_office", "dispatch_office", "freight_shed")}
    for i, b in enumerate(L["buildings"]):
        x, y, w, h = b["rect"]
        if b["roof"] == "roofs/ballast":
            s.rect(b["rect"], mix(PAPER, "#b9a888", .75), INK2, 10)
            # each road track of the embankment
            n = max(1, round(h / 128))
            for k in range(n + (1 if h > 300 else 0)):
                yy = y + (k + .5) * h / (n + (1 if h > 300 else 0))
                tracks(s, (x, yy), (x + w, yy), 24, 7, 60 if not small else 110, RAIL, 10 if not small else 16)
            continue
        t = TINT[district(x + w / 2, y + h / 2)]
        fill = rgb(RED) if i in named else shade(t, .80)
        if b["facade"] == "steel": fill = (150, 150, 146)
        s.rect(b["rect"], fill, shade(t, .42) if i not in named else shade(RED, .6), 12 if small else 6)
        if not small:   # hatched, as engravers do it: close and dark for what matters, light for the rest
            step, ink, wide = (30, shade(RED, .78), 5) if i in named else (40, shade(t, .70), 4)
            for q in range(step // 2, int(w + h), step):
                a = (x + min(q, w), y + max(0, q - w)); c = (x + max(0, q - h), y + min(q, h))
                s.line([a, c], ink, wide)
            s.rect(b["rect"], None, shade(RED, .5) if i in named else shade(t, .42), 9 if i in named else 7)
            # the front wall's shadow side
            s.line([(x + w, y + 4), (x + w, y + h), (x + 4, y + h)], shade(RED, .4) if i in named else shade(t, .34), 11)
        if "hurch" in b["label"] + b["name"] and "St." in b["label"] + b["name"] or "Chapel" in b["label"]:
            cx, cy = x + w / 2, y + h / 2
            s.line([(cx, cy - 62), (cx, cy + 62)], rgb(INK), 18); s.line([(cx - 38, cy - 20), (cx + 38, cy - 20)], rgb(INK), 18)
    # bridges over Wharf Street, drawn from bank to bank
    for p in L["props"]:
        if p["kind"] == "props/rail_bridge":
            x, y = p["pos"]
            s.rect([x - 284, y - 175, 568, 350], mix(PAPER, "#b9a888", .75))
            for k in range(4): tracks(s, (x - 290, y - 175 + (k + .5) * 87.5), (x + 290, y - 175 + (k + .5) * 87.5), 24, 7, 60 if not small else 110, RAIL, 10 if not small else 16)
            for yy in (y - 175, y + 175): s.line([(x - 300, yy), (x + 300, yy)], rgb(INK), 20)
    # trees
    if not small:
        r = random.Random(1932)
        for p in L["props"]:
            if p["kind"] == "props/tree":
                x, y = p["pos"]; s.dot(x + 6, y + 8, 34, shade(TREE, .75)); s.dot(x, y, 32, rgb(TREE)); s.dot(x - 8, y - 9, 14, mix(TREE, "#ffffff", .28))
            elif p["kind"] == "props/fountain": s.dot(*p["pos"], 55, rgb(WATER), rgb(INK), 8); s.dot(*p["pos"], 18, STREET, rgb(INK), 6)
        for l in L["lots"]:
            if l["kind"] != "grass": continue
            x, y, w, h = l["rect"]
            if cemetery(l):   # U008: a burial ground, the way the atlases mark one: rows of small crosses
                for yy in range(int(y + 45), int(y + h - 30), 64):
                    for xx in range(int(x + 40 + (yy // 64) % 2 * 30), int(x + w - 30), 60):
                        if any(b["rect"][0] - 40 < xx < b["rect"][0] + b["rect"][2] + 40 and b["rect"][1] - 40 < yy < b["rect"][1] + b["rect"][3] + 40 for b in L["buildings"]): continue
                        s.line([(xx, yy - 11), (xx, yy + 13)], shade(PARK, .55), 5); s.line([(xx - 8, yy - 3), (xx + 8, yy - 3)], shade(PARK, .55), 5)
                continue
            for _ in range(int(w * h / 5200)): s.dot(x + r.uniform(14, w - 14), y + r.uniform(14, h - 14), 4.5, shade(PARK, .74))
    # surface lines and sidings
    for a, b in L["rails"]:
        yard = a[1] > 5000
        if yard: tracks(s, a, b, 13, 5, 40 if not small else 90, RAIL, 6 if not small else 12)
        else: s.line([a, b], rgb(RED), 9 if not small else 16)
    # the Elevated: the heavy black-and-white line every street map of the city knows
    if L["el"]:
        (x0, y0), (x1, y1) = L["el"]
        x1 += 150
        s.line([(x0, y0), (x1, y0)], rgb(INK), 62 if not small else 84)
        n = int((x1 - x0) / 150)
        for k in range(n):
            if k % 2: s.line([(x0 + k * 150, y0), (x0 + (k + 1) * 150, y0)], rgb(PAPER), 38 if not small else 44)
        s.dot(x1 - 60, y0, 62, rgb(PAPER), rgb(INK), 18)
    # the bascule at Marlowe Avenue
    for st in L["streets"]:
        x, y, w, h = st["rect"]
        if not st["avenue"]: continue
        for r in L["water"]:
            if r[3] > r[2] and x < r[0] + r[2] and x + w > r[0] and y >= r[1] and y < r[1] + r[3] or (r[3] > r[2] and x >= r[0] + r[2] - 2 and y >= r[1] and y < r[1] + r[3]):
                s.rect([r[0], y + 40, r[2], h - 80], AVENUE)
                for yy, v in ((y + 40, -60), (y + h - 40, 60)):
                    s.line([(r[0] - 50, yy + v), (r[0], yy), (r[0] + r[2], yy), (r[0] + r[2] + 50, yy + v)], rgb(INK), 18)
                s.line([(r[0] + r[2] / 2, y + 40), (r[0] + r[2] / 2, y + h - 40)], rgb(INK), 8)
    for q in L["quays"]: s.line(q, rgb(INK), 14)
    # ward lines
    for d in L["districts"]:
        x, y, w, h = d["play"]
        for a, b in (((x, y), (x + w, y)), ((x + w, y), (x + w, y + h)), ((x, y + h), (x + w, y + h)), ((x, y), (x, y + h))):
            n = int(math.hypot(b[0] - a[0], b[1] - a[1]) / 110)
            for i in range(n):
                t0, t1 = i / n, (i + .62) / n
                s.line([(a[0] + (b[0] - a[0]) * t0, a[1] + (b[1] - a[1]) * t0), (a[0] + (b[0] - a[0]) * t1, a[1] + (b[1] - a[1]) * t1)], mix(RED, PAPER, .25), 13 if not small else 20)


def star(s, x, y, r, turn, inner, a, b):
    """One eight-armed half-shaded star of a compass rose."""
    for k in range(4):
        t = math.pi / 2 * k + turn
        tip = (x + r * math.sin(t), y - r * math.cos(t))
        for side, c in ((-1, a), (1, b)):
            q = t + side * math.pi / 4
            s.poly([(x, y), tip, (x + inner * math.sin(q), y - inner * math.cos(q))], c, rgb(INK), 5)


def cartouche(s):
    """The title, the rose and the scale, in the corner of the sheet where there is no city."""
    cx, cy = -4010, -3960
    ink, red = rgb(INK), rgb(RED)
    x0, y0, w, h = cx - 1660, cy - 900, 3320, 1250
    s.rect([x0, y0, w, h], rgb("#f1e8d0"), ink, 22)
    s.rect([x0 + 48, y0 + 48, w - 96, h - 96], None, ink, 8)
    for ex, ey in ((x0 + 48, y0 + 48), (x0 + w - 48, y0 + 48), (x0 + 48, y0 + h - 48), (x0 + w - 48, y0 + h - 48)):
        s.dot(ex, ey, 62, rgb("#f1e8d0"), ink, 10); s.dot(ex, ey, 24, red)
    s.text(cx, cy - 650, "NEW STREET ATLAS OF", 150, ink, "Caladea-Regular", .16)
    s.text(cx, cy - 330, "CHICAGO", 500, red, "Caladea-Bold", .12)
    s.line([(cx - 1150, cy - 20), (cx - 190, cy - 20)], ink, 9); s.line([(cx + 190, cy - 20), (cx + 1150, cy - 20)], ink, 9)
    s.text(cx, cy - 32, "1932", 190, ink, "Caladea-Bold", .12)
    s.text(cx, cy + 152, "SHOWING ALL STREETS, SURFACE & ELEVATED LINES,", 92, ink, "Caladea-Regular", .08)
    s.text(cx, cy + 262, "PARKS, BRIDGES AND PUBLIC HOUSES", 92, ink, "Caladea-Regular", .08)
    # rose
    rx, ry = cx - 1050, cy + 1180
    s.dot(rx, ry, 420, rgb(PAPER), ink, 10); s.dot(rx, ry, 385, rgb(PAPER), ink, 5)
    star(s, rx, ry, 300, math.pi / 4, 95, mix(INK, PAPER, .35), rgb("#f1e8d0"))
    star(s, rx, ry, 500, 0, 120, red, rgb("#f1e8d0"))
    s.text(rx, ry - 590, "N", 190, ink)
    # scale: a quarter of a foot to the pixel
    sx, sy = cx - 250, cy + 1180
    s.text(sx + 900, sy - 250, "SCALE OF FEET", 110, ink, "Caladea-Regular", .14)
    for k in range(4):
        s.rect([sx + k * 450, sy - 40, 450, 70], ink if k % 2 == 0 else rgb("#f1e8d0"), ink, 9)
    for k, t in ((0, "0"), (2, "225"), (4, "450")): s.text(sx + k * 450, sy + 130, t, 110, ink, "Caladea-Regular")


def frame(s):
    """The neat line round the sheet, its degrees, and the letters and figures of the index squares."""
    ink = rgb(INK)
    s.rect([BX - 40, BY - 40, BW + 80, BH + 80], None, ink, 10)
    cols, rows = 8, 8
    for k in range(cols * 4):
        x = BX + BW * k / (cols * 4)
        for y in (BY - 100, BY + BH + 40): s.rect([x, y, BW / (cols * 4), 60], ink if k % 2 else rgb("#f1e8d0"), ink, 8)
    for k in range(rows * 4):
        y = BY + BH * k / (rows * 4)
        for x in (BX - 100, BX + BW + 40): s.rect([x, y, 60, BH / (rows * 4)], ink if k % 2 else rgb("#f1e8d0"), ink, 8)
    s.rect([BX - 128, BY - 128, BW + 256, BH + 256], None, ink, 16)
    for k in range(cols):
        for y in (BY - 205, BY + BH + 205): s.text(BX + BW * (k + .5) / cols, y, "ABCDEFGH"[k], 120, ink)
    for k in range(rows):
        for x in (BX - 205, BX + BW + 205): s.text(x, BY + BH * (k + .5) / rows, str(k + 1), 120, ink)


def lettering(s):
    blue = shade(WATERLINE, .72)
    s.text(4895, -2700, "NORTH BRANCH", 190, blue, "Caladea-Bold", .55, -90)
    s.text(4895, 3500, "CHICAGO RIVER", 190, blue, "Caladea-Bold", .55, -90)
    for r in L["water"]:
        if r[2] > r[3]: s.text(r[0] + r[2] * .58, r[1] + r[3] / 2, "WEST FORK CANAL", 150, blue, "Caladea-Bold", .7)
    s.text(BX + BW - 250, BY + BH * .46, "TO THE LAKE  2 MI.", 120, rgb(INK2), "Caladea-Regular", .2, -90)


def grid(s):
    c = mix(PAPER, "#5d7c8c", .55)
    over = Image.new("L", s.im.size, 0); d = ImageDraw.Draw(over)
    for k in range(1, 8):
        a = s.p(BX + BW * k / 8, BY); b = s.p(BX + BW * k / 8, BY + BH); d.line([a, b], fill=95, width=max(1, round(6 * s.k)))
        a = s.p(BX, BY + BH * k / 8); b = s.p(BX + BW, BY + BH * k / 8); d.line([a, b], fill=95, width=max(1, round(6 * s.k)))
    s.im.paste(Image.new("RGB", s.im.size, c), (0, 0), over)


def draw(x, y, w, h, k, small=False, over=2):
    s = Sheet(x, y, w, h, k * over, small)
    city(s)
    if not small: lettering(s); cartouche(s); frame(s); grid(s)
    return hand(s.im.resize((round(w * k), round(h * k)), Image.LANCZOS), x, y, k)


def hand(im, x, y, k):
    """No printed line is ruled by a machine: everything wavers by a pixel or so, the same from sheet to sheet."""
    a = np.asarray(im); h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    mx, my = xx / k + x, yy / k + y
    dx = (np.sin(mx / 71 + my / 47) + np.sin(my / 29 + 1.7) * .6 + np.sin(my / 163 - mx / 211) * 1.1) * 1.5 * k
    dy = (np.sin(my / 67 - mx / 53) + np.sin(mx / 31 + .6) * .6 + np.sin(mx / 157 + my / 223) * 1.1) * 1.5 * k
    u = np.clip(xx + dx, 0, w - 1.001); v = np.clip(yy + dy, 0, h - 1.001)
    i, j = u.astype(int), v.astype(int); f, g = (u - i)[..., None], (v - j)[..., None]
    b = a.astype(np.float32)
    out = (b[j, i] * (1 - f) + b[j, i + 1] * f) * (1 - g) + (b[j + 1, i] * (1 - f) + b[j + 1, i + 1] * f) * g
    return Image.fromarray(out.astype(np.uint8))


def noise(n, cells, rng):
    """Smooth noise that repeats at the edge."""
    g = rng.random((cells, cells)); g = np.pad(g, ((0, 1), (0, 1)), mode="wrap")
    t = np.linspace(0, cells, n, endpoint=False); i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f)
    a = g[i][:, i] * (1 - f)[None] + g[i][:, i + 1] * f[None]; b = g[i + 1][:, i] * (1 - f)[None] + g[i + 1][:, i + 1] * f[None]
    return a * (1 - f)[:, None] + b * f[:, None]


def paper():
    """What sixty foldings and a glove box do to a sheet: fibres, foxing, worn creases. Laid over the print."""
    n, rng = 1024, np.random.default_rng(1932)
    stain = noise(n, 4, rng) * .5 + noise(n, 9, rng) * .3 + noise(n, 23, rng) * .2
    grain = rng.normal(0, 1, (n, n)); grain = (grain + np.roll(grain, 1, 0) + np.roll(grain, 1, 1)) / 1.7
    a = np.clip((stain - .46) * .42, 0, .12) + np.clip(grain * .016 + .018, 0, .08)
    spots = noise(n, 60, rng); a += np.clip((spots - .86) * 1.6, 0, .13)
    out = np.zeros((n, n, 4), np.uint8); out[..., :3] = (96, 62, 28); out[..., 3] = np.clip(a * 255, 0, 255)
    Image.fromarray(out).save(os.path.join(ART, "paper.png"), optimize=True)
    # two creases across and three down, worn pale with a brown edge
    w, h = 1024, 1024
    c = np.zeros((h, w, 4), np.float32)
    yy, xx = np.mgrid[0:h, 0:w]
    wob = (noise(1024, 24, rng) - .5) * 3
    for at, axis in ((w / 4, xx), (w / 2, xx), (3 * w / 4, xx), (h / 3, yy), (2 * h / 3, yy)):
        d = axis + wob - at
        light = np.exp(-(d / 1.3) ** 2) * (.25 + .5 * noise(1024, 40, rng)); dark = np.exp(-((d - 3.2) / 3.4) ** 2) * .20
        for col, k in (((250, 240, 214), light), ((88, 58, 28), dark)):
            na = k + c[..., 3] * (1 - k)
            for q in range(3): c[..., q] = np.where(na > 0, (col[q] * k + c[..., q] * c[..., 3] * (1 - k)) / np.maximum(na, 1e-5), 0)
            c[..., 3] = na
    edge = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)) / w
    k = np.clip(.05 - edge, 0, .05) / .05 * .30 * (.6 + .8 * noise(1024, 7, rng))
    for q, v in enumerate((88, 56, 24)): c[..., q] = np.where(k + c[..., 3] > 0, (v * k + c[..., q] * c[..., 3] * (1 - k)) / np.maximum(k + c[..., 3] * (1 - k), 1e-5), 0)
    c[..., 3] = k + c[..., 3] * (1 - k); c[..., 3] *= 255
    Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)).save(os.path.join(ART, "creases.png"), optimize=True)


if __name__ == "__main__":
    X, Y, W, H = BX - MARGIN, BY - MARGIN, BW + 2 * MARGIN, BH + 2 * MARGIN
    if "preview" in sys.argv:
        draw(X, Y, W, H, .11, over=3).save(sys.argv[-1]); draw(900, -700, 3600, 2400, .5).save(sys.argv[-1].replace(".png", "_near.png")); sys.exit()
    os.makedirs(ART, exist_ok=True)
    # nine sheets of 2048 x 2048 (a graphics card compresses only such sizes when they have smaller copies)
    for j in range(3):
        for i in range(3):
            im = draw(X + W / 3 * i, Y + H / 3 * j, W / 3, H / 3, .5).resize((2048, 2048), Image.LANCZOS)
            im.quantize(256, dither=Image.Dither.NONE).convert("RGB").save(os.path.join(ART, f"atlas_{j}{i}.png"), optimize=True)
            print("atlas", j, i, im.size)
    k = 2048 / BW
    im = draw(BX, BY, BW, BH, k, small=True).resize((2048, 2048), Image.LANCZOS)
    im.quantize(128, dither=Image.Dither.NONE).convert("RGB").save(os.path.join(ART, "pocket.png"), optimize=True)
    print("pocket", im.size)
    paper()
