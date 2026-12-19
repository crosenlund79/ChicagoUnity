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


# ---------------------------------------------------------------- U011: the new places
def T(c, k=.72): return tuple(int(v * k) for v in c[:3]) + (255,)
def box_coffin(p, c): p.poly([(-12, -34), (12, -34), (21, -12), (12, 34), (-12, 34), (-21, -12)], c); p.poly([(-8, -28), (8, -28), (15, -11), (8, 28), (-8, 28), (-15, -11)], T(c)); p.box(-2, -20, 4, 26, c); p.box(-8, -12, 16, 4, c)
def glove(p, c): p.dot(-2, -8, 20, c); p.dot(-18, 2, 10, c); p.box(-16, 4, 28, 16, c, 4); p.box(-18, 20, 32, 10, T(c), 3); p.line([(-10, -2), (-2, 6)], 3, T(c))
def needle(p, c): p.line([(-24, 28), (22, -22)], 5, c); p.dot(24, -25, 7, c); p.dot(24, -25, 3, SHOP + (255,)); p.arc(-4, -8, 22, 60, 300, 3.5, T(c, .85)); p.arc(10, 18, 14, 200, 80, 3.5, T(c, .85))
def comb(p, c): p.box(-30, -20, 60, 12, c, 4); [p.box(x, -10, 4, 32, c, 1.5) for x in range(-28, 28, 8)]; p.box(-30, -10, 5, 34, c, 2); p.box(25, -10, 5, 34, c, 2)
def eye(p, c): p.poly([(-34, 0), (-18, -15), (0, -20), (18, -15), (34, 0), (18, 15), (0, 20), (-18, 15)], c); p.dot(0, 0, 13, INK); p.dot(-4, -4, 4, c)
def shoe(p, c): p.poly([(-24, -26), (-4, -26), (-2, -6), (16, 2), (32, 10), (32, 20), (-28, 20), (-28, 0)], c); p.box(-30, 21, 62, 6, T(c), 2); p.box(-30, 26, 16, 6, T(c), 1); [p.line([(-4, y), (6, y - 3)], 2.5, INK) for y in (-14, -7)]
def star_(p, c): o = ring(5, 34); i = ring(5, 15, math.pi / 5); p.poly([v for k in range(5) for v in (o[k], i[k])], c); p.dot(0, 2, 6, NIGHT + (255,))
def key(p, c): p.arc(0, -16, 14, 0, 360, 8, c); p.box(-4, -2, 8, 36, c); p.box(2, 16, 14, 6, c); p.box(2, 26, 11, 6, c)
def vote(p, c): p.box(-28, 0, 56, 30, c, 3); p.box(-16, 5, 32, 5, INK, 2); p.poly([(-13, -32), (13, -32), (13, 6), (-13, 6)], T(c, .9)); p.line([(-7, -18), (-1, -11), (8, -25)], 4, RED + (255,))
def camera(p, c): p.box(-30, -18, 60, 40, c, 5); p.box(-12, -28, 24, 12, c, 3); p.dot(0, 2, 15, INK); p.dot(0, 2, 10, T(c)); p.dot(-4, -2, 3, c)
def scales(p, c):
    p.box(-2.5, -30, 5, 54, c); p.box(-16, 24, 32, 6, c, 2); p.line([(-26, -20), (26, -20)], 4.5, c)
    for x in (-24, 24): p.line([(x, -20), (x - 9, 4)], 2, c); p.line([(x, -20), (x + 9, 4)], 2, c); p.poly([(x - 12, 4), (x + 12, 4), (x + 6, 13), (x - 6, 13)], c)
def vault(p, c): p.dot(0, 0, 32, c); p.dot(0, 0, 25, T(c)); [p.line([(0, 0), (20 * math.cos(a), 20 * math.sin(a))], 5, c) for a in (.5, 2.6, 4.7)]; p.dot(0, 0, 8, c)
def knight(p, c): p.poly([(-20, 30), (20, 30), (18, 8), (22, -12), (8, -30), (2, -26), (-4, -32), (-8, -20), (-26, -4), (-20, 6), (-4, 0), (-14, 14)], c); p.dot(-4, -13, 3, INK)
def coin(p, c): p.dot(0, 0, 30, c); p.dot(0, 0, 23, T(c)); p.box(-3, -19, 6, 38, c); p.arc(0, -7, 9, 90, 330, 5.5, c); p.arc(0, 7, 9, 270, 150, 5.5, c)
def mask(p, c): p.poly([(-28, -24), (28, -24), (25, 8), (0, 32), (-25, 8)], c); p.dot(-12, -7, 6, INK, 4); p.dot(12, -7, 6, INK, 4); p.arc(0, 4, 13, 20, 160, 4.5, INK)
def book(p, c): p.poly([(-34, -20), (-4, -14), (-4, 26), (-34, 18)], c); p.poly([(34, -20), (4, -14), (4, 26), (34, 18)], c); [p.line([(s * 28, y), (s * 10, y + 4)], 2.5, INK) for s in (-1, 1) for y in (-9, -1, 7)]
def shake(p, c): p.poly([(-36, -14), (-20, -20), (8, -6), (20, 8), (8, 18), (-14, 12), (-36, 12)], c); p.poly([(36, -14), (20, -20), (-2, -10), (4, 0), (22, 12), (36, 12)], T(c, .85))
def gear(p, c): [p.poly([(math.cos(a - .2) * 22, math.sin(a - .2) * 22), (math.cos(a - .13) * 34, math.sin(a - .13) * 34), (math.cos(a + .13) * 34, math.sin(a + .13) * 34), (math.cos(a + .2) * 22, math.sin(a + .2) * 22)], c) for a in [k * math.pi / 4 for k in range(8)]]; p.dot(0, 0, 25, c); p.dot(0, 0, 9, WORK + (255,))
def doll(p, c): p.dot(0, -17, 14, c); p.poly([(-8, -4), (8, -4), (22, 28), (-22, 28)], c); p.line([(-7, 0), (-24, 12)], 6, c); p.line([(7, 0), (24, 12)], 6, c); p.dot(-5, -18, 2.6, INK); p.dot(5, -18, 2.6, INK); p.arc(0, -15, 5, 20, 160, 2, INK)
def fuel(p, c): p.box(-22, -10, 26, 40, c, 3); p.dot(-9, -22, 12, c); p.box(-17, 0, 16, 10, INK, 2); p.arc(10, 6, 14, 270, 80, 5, c); p.box(20, 4, 6, 18, c, 2); p.box(-27, 28, 36, 6, c, 2)
def beer(p, c): p.box(-20, -14, 32, 42, c, 3); p.arc(14, 6, 12, 270, 90, 6, c); [p.dot(x, -17, 9, c) for x in (-15, -4, 7)]; [p.box(x, -4, 4, 26, WORK + (255,), 1) for x in (-13, -5, 3)]
def crate(p, c): p.box(-28, -26, 56, 54, c, 2); p.box(-21, -19, 42, 40, T(c), 1); p.line([(-19, -17), (19, 19)], 7, c); p.line([(19, -17), (-19, 19)], 7, c)
def soup(p, c): p.poly([(-30, 0), (30, 0), (20, 24), (-20, 24)], c); p.box(-34, -4, 68, 6, c, 3); p.box(-12, 24, 24, 5, c, 2); [p.line([(x, -12), (x + 4, -20), (x, -28)], 4, T(c, .9)) for x in (-14, 0, 14)]
def bird(p, c): p.arc(0, -4, 24, 180, 360, 4.5, c); [p.box(x - 1.5, -18 if abs(x) > 12 else -26, 3, 44 if abs(x) > 12 else 50, c) for x in (-24, -12, 0, 12, 24)]; p.box(-28, 22, 56, 7, c, 2); p.dot(0, 2, 10, GOLD + (255,)); p.dot(8, -6, 6, GOLD + (255,)); p.arc(0, -32, 5, 0, 360, 3, c)
def dice(p, c):
    p.box(-32, -14, 34, 34, c, 6); p.box(2, -24, 30, 30, T(c, .88), 6)
    for x, y in ((-24, -6), (-15, 3), (-6, 12)): p.dot(x, y, 3.6, INK)
    for x, y in ((10, -16), (24, -16), (10, -2), (24, -2)): p.dot(x, y, 3.2, INK)
def coat(p, c): p.poly([(-12, -30), (12, -30), (30, -14), (24, 6), (16, 2), (20, 32), (-20, 32), (-16, 2), (-24, 6), (-30, -14)], c); p.poly([(-8, -30), (8, -30), (0, -8)], INK); p.line([(0, -6), (0, 30)], 2.5, INK); p.dot(5, 4, 2.5, INK); p.dot(5, 16, 2.5, INK)
def clock(p, c): p.dot(0, 0, 32, c); p.dot(0, 0, 26, T(c, .95)); p.line([(0, 0), (0, -18)], 5, INK); p.line([(0, 0), (12, 8)], 5, INK); [p.dot(22 * math.cos(a), 22 * math.sin(a), 2.2, INK) for a in [k * math.pi / 6 for k in range(12)]]
def heart(p, c): p.dot(-13, -9, 16, c); p.dot(13, -9, 16, c); p.poly([(-28, -3), (28, -3), (0, 32)], c)
def cradle(p, c): p.poly([(-30, -6), (30, -6), (22, 18), (-22, 18)], c); p.arc(0, -6, 32, 25, 155, 5, c); p.arc(-16, -8, 16, 180, 350, 8, T(c, .9)); p.dot(-12, -8, 6, c)
def tea(p, c): p.box(-16, -14, 32, 30, c, 10); p.box(-9, -24, 18, 8, c, 3); p.dot(0, -28, 4, c); p.line([(16, -2), (28, -8)], 6, c); p.arc(-18, 0, 10, 90, 270, 4, c); p.box(-7, 14, 14, 10, c); p.box(-16, 23, 32, 6, c, 2)
def pill(p, c): p.poly([(-24, -2), (24, -2), (14, 22), (-14, 22)], c); p.box(-28, -7, 56, 7, c, 3); p.box(-14, 22, 28, 6, c, 2); p.line([(6, -8), (22, -32)], 7, c); p.box(-2.5, 2, 5, 16, RED + (255,)); p.box(-8, 7.5, 16, 5, RED + (255,))
def radio(p, c): p.box(-10, -32, 20, 34, c, 10); [p.line([(-10, y), (10, y)], 2, INK) for y in (-24, -17, -10)]; p.arc(0, -8, 19, 0, 180, 4.5, c); p.box(-2.5, 10, 5, 16, c); p.box(-15, 25, 30, 6, c, 2)
def phone_(p, c): p.arc(0, 4, 26, 200, 340, 11, c); p.box(-31, -8, 15, 14, c, 4); p.box(16, -8, 15, 14, c, 4); p.poly([(-12, 4), (12, 4), (20, 28), (-20, 28)], c); p.dot(0, 16, 6, CIVIC + (255,))
def hat(p, c): p.box(-16, -28, 32, 40, c, 3); p.box(-32, 10, 64, 8, c, 4); p.box(-16, 0, 32, 7, RED + (255,))
def frame(p, c): p.box(-30, -24, 60, 50, c, 2); p.box(-22, -16, 44, 34, TEAL + (255,)); p.poly([(-22, 18), (-6, -4), (6, 10), (12, 2), (22, 18)], T(c, .8)); p.dot(12, -8, 4.5, GOLD + (255,))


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
    # U011
    "coffin": badge("eight", CIVIC, box_coffin), "law": badge("eight", CIVIC, scales), "bank": badge("eight", CIVIC, vault), "vote": badge("eight", CIVIC, vote), "book": badge("eight", CIVIC, book), "phone": badge("eight", CIVIC, phone_), "soup": badge("eight", CIVIC, soup),
    "needle": badge("round", SHOP, needle), "comb": badge("round", SHOP, comb), "shoe": badge("round", SHOP, shoe), "camera": badge("round", SHOP, camera), "bird": badge("round", SHOP, bird), "coat": badge("round", SHOP, coat), "clock": badge("round", SHOP, clock), "pill": badge("round", SHOP, pill), "coin": badge("round", SHOP, coin), "frame": badge("round", SHOP, frame),
    "glove": badge("round", NIGHT, glove), "note": badge("round", NIGHT, note), "star": badge("round", NIGHT, star_), "mask": badge("round", NIGHT, mask), "dice": badge("round", NIGHT, dice), "chess": badge("round", NIGHT, knight), "tea": badge("round", NIGHT, tea), "radio": badge("round", NIGHT, radio), "club": badge("round", NIGHT, hat),
    "eye": badge("round", TEAL, eye), "heart": badge("round", TEAL, heart), "cradle": badge("house", HOME, cradle), "key": badge("house", HOME, key), "shake": badge("eight", CIVIC, shake),
    "gear": badge("eight", WORK, gear), "doll": badge("eight", WORK, doll), "fuel": badge("eight", WORK, fuel), "beer": badge("eight", WORK, beer), "crate": badge("eight", WORK, crate),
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
        sheet = Image.new("RGB", (10 * 100, (len(out) + 9) // 10 * 150), (234, 223, 195))
        for k, im in enumerate(out):
            x, y = k % 10 * 100, k // 10 * 150; a = im.resize((84, 84), Image.LANCZOS); sheet.paste(a, (x + 8, y + 4), a); a = im.resize((36, 36), Image.LANCZOS); sheet.paste(a, (x + 32, y + 98), a)
        sheet.save(sys.argv[1])
