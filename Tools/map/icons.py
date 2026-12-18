"""U005: the map's own marks - enamelled badges drawn here from plain shapes, one outline for each kind of place, so that
they can be told apart by shape and colour at thirty pixels.   python Tools/map/icons.py [sheet.png]"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Chicago/Resources/Art/map")
N, K = 128, 4
CREAM, INK = (250, 240, 214, 255), (38, 26, 17, 255)
SHOP, NIGHT, HOME, LAW, CIVIC, WORK, GOLD, TEAL, RED = (138, 44, 32), (88, 38, 74), (38, 92, 66), (28, 52, 98), (74, 84, 92), (110, 74, 34), (222, 164, 44), (28, 98, 104), (192, 40, 28)


class Pen:
    def __init__(s):
        s.im = Image.new("RGBA", (N * K, N * K), (0, 0, 0, 0)); s.d = ImageDraw.Draw(s.im)
    def q(s, pts): return [((x + 64) * K, (y + 64) * K) for x, y in pts]
    def poly(s, pts, c): s.d.polygon(s.q(pts), fill=c)
    def line(s, pts, w, c, closed=False):
        p = s.q(pts + [pts[0]] if closed else pts); s.d.line(p, fill=c, width=round(w * K), joint="curve")
        for x, y in p: s.d.ellipse([x - w * K / 2, y - w * K / 2, x + w * K / 2, y + w * K / 2], fill=c)
    def dot(s, x, y, r, c, ry=None):
        ry = ry or r; s.d.ellipse([(x - r + 64) * K, (y - ry + 64) * K, (x + r + 64) * K, (y + ry + 64) * K], fill=c)
    def box(s, x, y, w, h, c, r=0): s.d.rounded_rectangle([(x + 64) * K, (y + 64) * K, (x + w + 64) * K, (y + h + 64) * K], r * K, fill=c)
    def arc(s, x, y, r, a, b, w, c): s.d.arc([(x - r + 64) * K, (y - r + 64) * K, (x + r + 64) * K, (y + r + 64) * K], a, b, fill=c, width=round(w * K))


def ring(n, r, turn=0): return [(r * math.sin(2 * math.pi * k / n + turn), -r * math.cos(2 * math.pi * k / n + turn)) for k in range(n)]
def scaled(pts, k, dy=0): return [(x * k, y * k + dy) for x, y in pts]


SHAPES = {
    "round": ring(48, 54),
    "eight": ring(8, 58, math.pi / 8),
    "square": [(-44, -52), (44, -52), (52, -44), (52, 44), (44, 52), (-44, 52), (-52, 44), (-52, -44)],
    "house": [(0, -60), (58, -8), (50, 0), (50, 52), (-50, 52), (-50, 0), (-58, -8)],
    "shield": [(0, -58), (20, -48), (50, -50), (52, -6), (40, 28), (0, 60), (-40, 28), (-52, -6), (-50, -50), (-20, -48)],
    "diamond": [(0, -62), (62, 0), (0, 62), (-62, 0)],
}


def badge(shape, colour, glyph, face=CREAM):
    p, o = Pen(), SHAPES[shape]
    p.poly(o, INK); p.poly(scaled(o, .93), CREAM); p.poly(scaled(o, .80), INK); p.poly(scaled(o, .765), colour + (255,))
    glyph(p, face)
    return p


# ---------------------------------------------------------------- what is on them
def glass(p, c): p.poly([(-24, -24), (24, -24), (0, 4)], c); p.box(-2.5, 0, 5, 22, c); p.box(-14, 20, 28, 5, c, 2); p.dot(8, -30, 5, c); p.line([(8, -30), (-2, -12)], 2.5, c)
def owl_bar(p, c): glass(p, c)
def barber(p, c):
    p.box(-9, -26, 18, 52, c, 4); p.box(-13, -31, 26, 7, c, 3); p.box(-13, 24, 26, 7, c, 3)
    for y in (-18, -3, 12): p.poly([(-9, y + 8), (9, y - 4), (9, y + 3), (-9, y + 15)], RED + (255,))
def basket(p, c): p.poly([(-28, -6), (28, -6), (20, 26), (-20, 26)], c); p.arc(0, -6, 20, 180, 360, 5, c); [p.line([(x, 0), (x * .75, 20)], 2.5, SHOP + (255,)) for x in (-14, 0, 14)]
def hammer(p, c): p.poly([(-6, 2), (2, -6), (28, 22), (21, 29)], c); p.poly([(-28, -10), (-8, -30), (8, -22), (12, -12), (2, -6), (-6, 2), (-12, 6)], c)
def home(p, c): p.poly([(0, -30), (32, -2), (24, -2), (24, 30), (-24, 30), (-24, -2), (-32, -2)], c); p.box(-6, 8, 12, 22, HOME + (255,))
def cross(p, c): p.box(-9, -28, 18, 56, RED + (255,)); p.box(-28, -9, 56, 18, RED + (255,))
def badge_star(p, c):
    o = ring(5, 30); i = ring(5, 13, math.pi / 5); p.poly([v for k in range(5) for v in (o[k], i[k])], c); p.dot(0, 0, 6, LAW + (255,))
def columns(p, c): p.poly([(0, -32), (32, -14), (-32, -14)], c); [p.box(x - 4, -10, 8, 30, c) for x in (-21, -7, 7, 21)]; p.box(-32, 22, 64, 7, c)
def hook(p, c): p.box(-3.5, -30, 7, 36, c); p.arc(0, 8, 20, -10, 190, 7, c); p.poly([(-30, 6), (-12, 4), (-20, -10)], c); p.poly([(30, 6), (12, 4), (20, -10)], c); p.box(-13, -22, 26, 6, c, 3); p.dot(0, -30, 6, c)
def bed(p, c): p.box(-32, -20, 6, 44, c, 2); p.box(-32, 4, 64, 12, c, 2); p.box(26, 2, 6, 22, c, 2); p.box(-22, -8, 18, 11, c, 5); p.poly([(0, 2), (26, 2), (26, -5), (4, -5)], c)
def note(p, c): p.dot(-14, 20, 11, c, 8.5); p.dot(18, 14, 11, c, 8.5); p.box(-7, -26, 4.5, 46, c); p.box(24.5, -32, 4.5, 46, c); p.poly([(-7, -26), (29, -32), (29, -20), (-7, -14)], c)
def fork(p, c):
    for x in (-20, -14, -8): p.box(x - 1.7, -30, 3.6, 18, c, 1)
    p.box(-21.7, -14, 15.6, 6, c, 3); p.box(-16.5, -10, 5.5, 40, c, 2); p.poly([(12, -30), (22, -24), (22, 4), (12, 4)], c); p.box(12, 0, 5.5, 30, c, 2)
def stall(p, c):
    for k in range(4): p.poly([(-32 + 16 * k, -24), (-16 + 16 * k, -24), (-16 + 16 * k, -4), (-24 + 16 * k, 3), (-32 + 16 * k, -4)], c if k % 2 == 0 else (214, 178, 130, 255))
    p.box(-28, 2, 5, 28, c); p.box(23, 2, 5, 28, c); p.box(-28, 14, 56, 6, c)
def balls(p, c): p.dot(0, -18, 11, c); p.dot(-17, 12, 11, c); p.dot(17, 12, 11, c); p.line([(-17, 0), (0, -8), (17, 0)], 3, c)
def truck(p, c): p.box(-34, -18, 40, 30, c, 2); p.poly([(9, -8), (22, -8), (33, 3), (33, 12), (9, 12)], c); p.dot(-20, 17, 8.5, c); p.dot(20, 17, 8.5, c); p.dot(-20, 17, 3.5, INK); p.dot(20, 17, 3.5, INK)
def coffin(p, c): p.poly([(-10, -32), (10, -32), (19, -12), (10, 32), (-10, 32), (-19, -12)], c); p.box(-2, -20, 4, 24, CIVIC + (255,)); p.box(-8, -12, 16, 4, CIVIC + (255,))
def man(p, c): p.dot(0, -6, 12, c); p.box(-19, -17, 38, 5, c, 2); p.box(-11, -30, 22, 15, c, 4); p.poly([(-28, 32), (-22, 13), (-8, 8), (8, 8), (22, 13), (28, 32)], c); p.poly([(-4, 9), (4, 9), (0, 26)], TEAL + (255,))
def star5(p, c): o = ring(5, 36); i = ring(5, 15, math.pi / 5); p.poly([v for k in range(5) for v in (o[k], i[k])], c)
def query(p, c): p.arc(0, -12, 15, 170, 405, 8, c); p.line([(9, -2), (0, 8), (0, 14)], 8, c); p.dot(0, 28, 5.5, c)
def steps(p, c): p.poly([(-30, 28), (-30, 16), (-14, 16), (-14, 2), (2, 2), (2, -12), (18, -12), (18, -26), (32, -26), (32, 28)], c)
def stairs_up(p, c): steps(p, c); p.poly([(-20, -34), (-6, -16), (-34, -16)], c); p.box(-24, -18, 8, 14, c)
def stairs_down(p, c): steps(p, c); p.poly([(-20, 2), (-6, -16), (-34, -16)], c); p.box(-24, -32, 8, 18, c)
def paper(p, c):
    p.box(-26, -30, 52, 60, c, 3); ink = CIVIC + (255,)
    p.box(-20, -24, 40, 9, ink); p.box(-20, -9, 18, 16, ink)
    for y in (-9, -2, 5): p.box(3, y, 17, 3, ink)
    for y in (13, 20): p.box(-20, y, 40, 3, ink)
def phone(p, c): p.arc(0, 4, 26, 200, 340, 11, c); p.box(-31, -8, 15, 14, c, 4); p.box(16, -8, 15, 14, c, 4); p.poly([(-12, 4), (12, 4), (20, 28), (-20, 28)], c); p.dot(0, 16, 6, LAW + (255,))


def lid(p, c):
    """U008: a manhole cover, the cast iron's grid in it."""
    p.arc(0, 0, 30, 0, 360, 7, c)
    for k in (-13, 0, 13):
        e = math.sqrt(26 ** 2 - k ** 2)
        p.line([(k, -e), (k, e)], 4, c); p.line([(-e, k), (e, k)], 4, c)
def kirk(p, c):
    """U008: a small chapel with its cross, for Greenlawn."""
    p.poly([(0, -10), (28, 10), (22, 10), (22, 32), (-22, 32), (-22, 10), (-28, 10)], c); p.box(-3.5, -38, 7, 30, c); p.box(-11, -31, 22, 6, c); p.box(-6, 16, 12, 16, (70, 84, 70, 255), 5)


def flag():
    """The followed case: a red pennant whose foot stands on the place."""
    p = Pen()
    p.line([(-26, 58), (-26, -54)], 15, INK); p.poly([(-30, -62), (62, -32), (-30, 4)], INK)
    p.line([(-26, 56), (-26, -52)], 8, GOLD + (255,)); p.poly([(-21, -51), (45, -32), (-21, -8)], RED + (255,)); p.dot(-26, -56, 8, INK); p.dot(-26, -56, 5, CREAM)
    p.poly(scaled([v for k in range(5) for v in (ring(5, 13)[k], ring(5, 5.5, math.pi / 5)[k])], 1, 0) and [(x - 4, y - 31) for k in range(5) for x, y in (ring(5, 13)[k], ring(5, 5.5, math.pi / 5)[k])], CREAM)
    return p


def goal():
    """Where Danny has said he is going: a ringed cross, as marked by hand with a red pencil."""
    p = Pen()
    for r, c in ((60, INK), (54, CREAM), (46, RED + (255,)), (32, CREAM)): p.dot(0, 0, r, c)
    for a, b in (((-19, -19), (19, 19)), ((-19, 19), (19, -19))): p.line([a, b], 11, RED + (255,))
    return p


def danny():
    p, o = Pen(), [(0, -60), (44, 50), (0, 30), (-44, 50)]
    p.line(o, 12, INK, True); p.poly(o, INK); p.line(scaled(o, .86, 1), 7, CREAM, True); p.poly(scaled(o, .86, 1), CREAM); p.poly(scaled(o, .66, 3), RED + (255,)); p.poly([(0, -36), (0, 21), (-27, 33)], (226, 84, 62, 255))
    return p


def motor():
    p = Pen()
    p.box(-58, -32, 116, 64, INK, 22); p.box(-52, -26, 104, 52, CREAM, 17); p.box(-46, -20, 92, 40, (196, 118, 52, 255), 13); p.box(2, -15, 15, 30, INK, 4); p.box(-32, -14, 11, 28, INK, 4); p.box(-19, -15, 19, 30, (224, 158, 92, 255), 3); p.dot(45, -14, 4, CREAM); p.dot(45, 14, 4, CREAM)
    return p


def arrow():
    """The compass hand by the little map: which way to the place Danny is going to."""
    p, o = Pen(), [(0, -58), (36, 6), (14, 0), (14, 54), (-14, 54), (-14, 0), (-36, 6)]
    p.line(o, 13, INK, True); p.poly(o, INK); p.line(o, 3, CREAM, True); p.poly(scaled(o, .9, 0), (232, 176, 60, 255)); p.poly([(0, -50), (0, 48), (-12, 48), (-12, -4), (-30, 1)], (250, 212, 120, 255))
    return p


def halo(shape_r, colour, dashed):
    p = Pen()
    if dashed:
        for k in range(12): p.arc(0, 0, shape_r, k * 30, k * 30 + 19, 7, colour)
    else: p.arc(0, 0, shape_r, 0, 360, 6, colour)
    return p


ICONS = {
    "bar": badge("round", NIGHT, glass), "dance": badge("round", NIGHT, note), "hotel": badge("round", NIGHT, bed),
    "barber": badge("round", SHOP, barber), "grocery": badge("round", SHOP, basket), "hardware": badge("round", SHOP, hammer), "eats": badge("round", SHOP, fork),
    "market": badge("round", SHOP, stall), "pawn": badge("round", SHOP, balls), "freight": badge("eight", WORK, truck),
    "home": badge("house", HOME, home), "doctor": badge("square", (250, 240, 214), cross), "police": badge("shield", LAW, badge_star), "callbox": badge("shield", LAW, phone),
    "civic": badge("eight", CIVIC, columns), "union": badge("eight", CIVIC, hook), "morgue": badge("eight", CIVIC, coffin), "press": badge("eight", CIVIC, paper),
    "contact": badge("round", TEAL, man), "job": badge("diamond", GOLD, star5, INK), "offer": badge("diamond", (250, 240, 214), query, RED + (255,)),
    "stairs_up": badge("square", HOME, stairs_up), "stairs_down": badge("square", HOME, stairs_down),
    "flag": flag(), "goal": goal(), "danny": danny(), "motor": motor(), "arrow": arrow(),
    "chosen": halo(59, (255, 196, 64, 255), False),
    "manhole": badge("round", (66, 68, 72), lid), "chapel": badge("house", (70, 84, 70), kirk),
}

if __name__ == "__main__":
    os.makedirs(ART, exist_ok=True)
    out = []
    only = sys.argv[sys.argv.index("--only") + 1].split(",") if "--only" in sys.argv else None   # U008: just these, the rest untouched
    if only: sys.argv = [a for a in sys.argv if a != "--only" and a not in (",".join(only),)]
    for name, p in ICONS.items():
        if only and name not in only: continue
        im = p.im.resize((N, N), Image.LANCZOS)
        out.append(im); im.save(os.path.join(ART, f"icon_{name}.png"), optimize=True)
    if len(sys.argv) > 1:
        sheet = Image.new("RGB", (10 * 100, 3 * 150), (234, 223, 195))
        for k, im in enumerate(out):
            x, y = k % 10 * 100, k // 10 * 150; a = im.resize((84, 84), Image.LANCZOS); sheet.paste(a, (x + 8, y + 4), a); a = im.resize((36, 36), Image.LANCZOS); sheet.paste(a, (x + 32, y + 98), a)
        sheet.save(sys.argv[1])
