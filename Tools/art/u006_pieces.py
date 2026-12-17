"""U006: the pieces the new floors need that the original never had - a press, newsprint, a boiler, a laundry, mailboxes.

Painted by code to sit beside the original's furniture: seen from above, the wall side at the top, dark uneven outlines,
worn colour, a soft shadow. Every piece is drawn eight times as large as it is shown and brought down to twice its size.

    python Tools/art/u006_pieces.py                 # writes Resources/Art/... and adds the sizes to Data/specs.json
    python Tools/art/u006_pieces.py --sheet out.png # a contact sheet only

Needs Pillow and numpy.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Chicago", "Resources"))
FONT = os.path.join(RES, "Fonts", "Caladea-Bold.ttf")
SS = 8          # painted pixels for one on the map
OUT = 2         # kept pixels for one on the map
INK = (24, 17, 13)


class Piece:
    def __init__(self, name, w, h, note, seed):
        self.name, self.w, self.h, self.note = name, w, h, note
        self.rng = np.random.default_rng(seed)
        self.im = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)
        self.lit = None

    def s(self, *v): return [int(round(x * SS)) for x in v]

    def cloud(self, cells, lo, hi):
        """Soft noise over the whole piece."""
        n = self.rng.random((max(2, int(self.h * cells) + 2), max(2, int(self.w * cells) + 2)))
        m = Image.fromarray((n * 255).astype("uint8")).resize(self.im.size, Image.BICUBIC)
        return lo + (hi - lo) * np.asarray(m, float) / 255

    def paint(self, mask, colour, light=.16, line=.55):
        """Fills a mask with worn colour, lighter toward the top left, with an ink line round it."""
        if line:
            k = int(line * SS) * 2 + 1
            self.im.paste(INK + (255,), (0, 0), mask.filter(ImageFilter.MaxFilter(k)))
        a = np.asarray(Image.new("RGB", self.im.size, colour), float)
        ys, xs = np.mgrid[0:self.im.size[1], 0:self.im.size[0]]
        box = mask.getbbox() or (0, 0, 1, 1)
        slope = 1 + light * (1 - 2 * (ys - box[1]) / max(1, box[3] - box[1])) * .7 + light * .3 * (1 - 2 * (xs - box[0]) / max(1, box[2] - box[0]))
        a = a * slope[..., None] * self.cloud(.22, .86, 1.12)[..., None] * self.cloud(1.1, .95, 1.05)[..., None]
        fill = Image.fromarray(np.clip(a, 0, 255).astype("uint8")).convert("RGBA")
        self.im.paste(fill, (0, 0), mask)

    def mask(self): return Image.new("L", self.im.size, 0)

    def box(self, x0, y0, x1, y1, colour, r=1.0, **k):
        m = self.mask(); ImageDraw.Draw(m).rounded_rectangle(self.s(x0, y0, x1, y1), int(r * SS), fill=255); self.paint(m, colour, **k)

    def oval(self, x0, y0, x1, y1, colour, **k):
        m = self.mask(); ImageDraw.Draw(m).ellipse(self.s(x0, y0, x1, y1), fill=255); self.paint(m, colour, **k)

    def poly(self, pts, colour, **k):
        m = self.mask(); ImageDraw.Draw(m).polygon([tuple(self.s(*p)) for p in pts], fill=255); self.paint(m, colour, **k)

    def line(self, pts, colour, w=.5, a=255): self.d.line([tuple(self.s(*p)) for p in pts], fill=tuple(colour) + (a,), width=max(1, int(w * SS)), joint="curve")
    def ring(self, x0, y0, x1, y1, colour, w=.5, a=255): self.d.ellipse(self.s(x0, y0, x1, y1), outline=tuple(colour) + (a,), width=max(1, int(w * SS)))
    def dot(self, x, y, r, colour, a=255): self.d.ellipse(self.s(x - r, y - r, x + r, y + r), fill=tuple(colour) + (a,))
    def flat(self, x0, y0, x1, y1, colour, a=255): self.d.rectangle(self.s(x0, y0, x1, y1), fill=tuple(colour) + (a,))

    def words(self, text, x, y, size, colour, a=255):
        f = ImageFont.truetype(FONT, int(size * SS))
        self.d.text(tuple(self.s(x, y)), text, font=f, fill=tuple(colour) + (a,), anchor="mm")

    def type(self, x0, y0, x1, y1, gap=1.2, colour=(90, 84, 78), a=170):
        """Lines of print too small to read."""
        y = y0
        while y <= y1:
            x = x0
            while x < x1:
                w = .8 + self.rng.random() * 2.4
                self.line([(x, y), (min(x1, x + w), y)], colour, .32, a)
                x += w + .6
            y += gap

    def glow(self, x, y, r, colour, a=200):
        g = Image.new("RGBA", self.im.size, (0, 0, 0, 0))
        ImageDraw.Draw(g).ellipse(self.s(x - r, y - r, x + r, y + r), fill=tuple(colour) + (a,))
        self.im.alpha_composite(g.filter(ImageFilter.GaussianBlur(r * SS * .35)))

    def done(self, shadow=.5):
        im = self.im
        # an uneven hand: every edge wanders by a fraction of a pixel
        h, w = im.size[1], im.size[0]
        dx, dy = self.cloud(.45, -.34, .34) * SS, self.cloud(.45, -.34, .34) * SS
        ys, xs = np.mgrid[0:h, 0:w]
        a = np.asarray(im)[np.clip((ys + dy).round().astype(int), 0, h - 1), np.clip((xs + dx).round().astype(int), 0, w - 1)]
        im = Image.fromarray(a)
        if shadow:
            s = Image.new("RGBA", im.size, (0, 0, 0, 0))
            dark = ImageChops.offset(im.getchannel("A"), int(.8 * SS), int(1.6 * SS)).filter(ImageFilter.GaussianBlur(1.9 * SS)).point(lambda v: int(v * shadow))
            s.putalpha(dark)
            s.alpha_composite(im)
            im = s
        return im.resize((self.w * OUT, self.h * OUT), Image.LANCZOS)


PIECES = []


def piece(name, w, h, note):
    def wrap(f):
        PIECES.append((name, w, h, note, f))
        return f
    return wrap


IRON, STEEL, BRASS, CREAM, OAK, BRICK = (62, 64, 68), (118, 122, 124), (186, 142, 66), (226, 214, 184), (104, 68, 42), (122, 64, 48)


@piece("interiors/mailboxes", 64, 18, "U006: a row of brass tenement mailboxes on a board, names on cards (wall at the top).")
def _(p):
    p.box(2, 2, 62, 15, (70, 46, 30))
    for i in range(8):
        x = 4 + i * 7.1
        p.box(x, 4, x + 6, 13, BRASS if i != 5 else (150, 116, 62), r=.6, line=.3)
        p.flat(x + 1, 5.2, x + 5, 7, CREAM if i != 3 else (120, 96, 60))
        p.line([(x + 1.6, 9), (x + 4.4, 9)], INK, .4)
        p.dot(x + 4.6, 11.3, .5, INK)
    for i in (1, 6): p.flat(4 + i * 7.1 + 3.4, 2.6, 4 + i * 7.1 + 5.6, 5.4, (236, 230, 214))


@piece("interiors/printing_press", 176, 74, "U006: the Ledger's rotary press: iron side frames, cylinders, the paper's web, the folder and the papers coming off it.")
def _(p):
    p.box(6, 8, 150, 66, (46, 48, 52), r=2)
    p.box(10, 24, 148, 50, CREAM, r=.3, light=.05)                       # the web of paper
    for x in (22, 46, 70, 94, 118):
        p.box(x, 12, x + 15, 62, STEEL, r=3, light=.1)
        for k in range(5): p.line([(x + 2 + k * 2.7, 14), (x + 2 + k * 2.7, 60)], (70, 74, 78) if k % 2 else (168, 172, 172), .5, 150)
        p.flat(x + 2, 25, x + 13, 49, CREAM, 150)
        p.type(x + 3, 27, x + 12, 47, 1.5)
    for y in (5, 57): p.box(4, y, 152, y + 12, IRON, r=2)
    for x in (18, 42, 66, 90, 114, 138):
        for y in (11, 63):
            p.oval(x - 5, y - 5, x + 5, y + 5, (84, 84, 84), line=.4)
            for k in range(8):
                c, s = np.cos(k * np.pi / 4), np.sin(k * np.pi / 4)
                p.line([(x + c * 1.6, y + s * 1.6), (x + c * 4.4, y + s * 4.4)], (48, 48, 50), .5)
            p.dot(x, y, 1.6, BRASS)
    p.box(150, 22, 172, 52, (88, 60, 40), r=1)                           # the delivery board
    for k in range(5):
        p.box(152 + k * 3.2, 25 + k * .4, 160 + k * 2.2, 49 - k * .4, (222, 214, 192), r=.3, line=.25)
    p.type(164, 28, 168, 46, 1.4)
    p.dot(146, 37, 1.6, (190, 60, 44))


@piece("interiors/paper_rolls", 58, 46, "U006: rolls of newsprint: two lying, one on its end.")
def _(p):
    for y in (3, 19):
        p.box(4, y, 38, y + 15, (214, 204, 178), r=2)
        p.oval(32, y, 42, y + 15, (196, 184, 156))
        p.ring(34.4, y + 4, 39.6, y + 11, (120, 106, 84), .4); p.dot(37, y + 7.5, 1.4, (60, 46, 34))
        p.flat(14, y, 17, y + 15, (150, 110, 72), 170)
    p.oval(33, 22, 55, 44, (222, 212, 186))
    for r in (8.4, 6.6, 4.8, 3.2): p.ring(44 - r, 33 - r, 44 + r, 33 + r, (150, 136, 110), .35)
    p.dot(44, 33, 2, (60, 46, 34))


@piece("interiors/paper_bundles", 42, 32, "U006: tonight's papers, tied in bundles.")
def _(p):
    for x, y, t in ((3, 4, 0), (21, 3, 1), (9, 15, 2), (25, 16, 3)):
        p.box(x, y, x + 14, y + 11, (212, 204, 184), r=.6)
        p.line([(x + 1, y + 2), (x + 13, y + 2)], (60, 54, 50), .9)
        p.type(x + 1.6, y + 4, x + 12.6, y + 9.6, 1.25)
        p.line([(x + 7, y), (x + 7, y + 11)], (150, 106, 60), .6); p.line([(x, y + 6), (x + 14, y + 6)], (150, 106, 60), .6)


@piece("interiors/typewriter", 18, 16, "U006: a typewriter with a sheet in it (the typist sits at the bottom).")
def _(p):
    p.flat(4, 0.6, 14, 6, (236, 230, 214)); p.type(5, 1.8, 13, 4.6, 1.1)
    p.box(2, 4, 16, 8, (40, 41, 44), r=1, line=.35)
    p.box(3, 7, 15, 14.6, (30, 31, 34), r=1.4, line=.35)
    for r in range(3):
        for k in range(8): p.dot(4.3 + k * 1.35, 9.4 + r * 1.7, .48, (198, 196, 186))
    p.dot(2.4, 6, 1, (90, 92, 96)); p.dot(15.6, 6, 1, (90, 92, 96))


@piece("interiors/paper_stack", 20, 16, "U006: copy, proofs and carbon paper in a heap.")
def _(p):
    for pts in ([(2, 4), (11, 2), (13, 12), (4, 14)], [(7, 3), (17, 4), (16, 14), (6, 13)], [(4, 5), (13, 5), (13, 14.4), (4, 14.4)]):
        p.poly(pts, (228, 222, 204), line=.25, light=.05)
    p.type(5.4, 7, 11.8, 12.6, 1.2); p.line([(14, 6), (17.4, 12.6)], (180, 60, 44), .6)


@piece("interiors/telephone", 12, 12, "U006: a candlestick telephone.")
def _(p):
    p.oval(1.6, 3, 10, 11, (28, 28, 31), line=.3); p.oval(3.8, 5.2, 7.8, 9.2, (52, 52, 56), line=.2); p.dot(5.8, 7.2, .9, BRASS)
    p.box(7.2, 1, 10.6, 4.6, (30, 30, 33), r=1, line=.25)


@piece("interiors/type_table", 72, 34, "U006: the stone, where the pages are locked up: a steel table with page forms on it.")
def _(p):
    p.box(3, 3, 69, 29, (92, 96, 100), r=1)
    for i in range(3):
        x = 6.5 + i * 20.6
        p.box(x, 6, x + 17.4, 26, (54, 56, 60), r=.5, line=.3)
        p.flat(x + 1.6, 7.6, x + 15.8, 10, (164, 168, 170))
        for c in range(3): p.type(x + 2 + c * 4.8, 12, x + 5.8 + c * 4.8, 24, 1.15, (172, 176, 178), 200)
    p.line([(64, 9), (67, 22)], (150, 110, 70), 1)


@piece("interiors/long_table", 124, 48, "U006: a conference table: ash trays, a water jug, the day's pages laid out.")
def _(p):
    p.box(3, 3, 121, 43, (92, 50, 32), r=5)
    p.box(7, 7, 117, 39, (110, 62, 38), r=4, line=0, light=.1)
    for x, y in ((14, 10), (36, 9), (60, 10), (84, 9), (102, 11), (18, 27), (44, 27), (72, 27), (96, 27)):
        t = p.rng.random() * 1.6
        p.poly([(x, y + t), (x + 10, y), (x + 10.6, y + 9), (x + .6, y + 9 + t)], (226, 218, 198), line=.2, light=.04); p.type(x + 1.4, y + 2.4, x + 9, y + 7.6, 1.2)
    p.oval(55, 19, 65, 29, (90, 130, 140), line=.35); p.dot(60, 24, 2.4, (182, 212, 216), 190)
    for x, y in ((30, 22), (90, 21)): p.oval(x, y, x + 6, y + 6, BRASS, line=.3); p.dot(x + 3, y + 3, 1.6, (60, 54, 50))


@piece("interiors/boiler", 64, 62, "U006: the house's coal boiler: riveted iron, the fire door, a gauge, pipes to the walls.")
def _(p):
    for x in (18, 44): p.box(x - 2.4, 0, x + 2.4, 18, (96, 72, 54), r=1)
    p.box(54, 24, 64, 29, (96, 72, 54), r=1)
    p.oval(6, 8, 58, 56, (58, 56, 58))
    p.oval(13, 14, 51, 49, (74, 72, 74), line=.4)
    for k in range(20): p.dot(32 + np.cos(k * np.pi / 10) * 22.6, 32 + np.sin(k * np.pi / 10) * 20.6, .75, (118, 114, 112))
    p.box(22, 42, 42, 58, (40, 38, 40), r=1.2)
    p.box(25, 45, 39, 55, (210, 96, 34), r=1, line=.3, light=.3)
    for k in range(4): p.line([(27 + k * 3.4, 45), (27 + k * 3.4, 55)], (34, 28, 28), .9)
    p.glow(32, 51, 8, (255, 140, 50), 90)
    p.oval(27, 20, 37, 30, CREAM, line=.5); p.line([(32, 25), (35, 22)], (180, 40, 30), .6); p.dot(32, 25, .8, INK)


@piece("interiors/coal_pile", 60, 42, "U006: the coal bin, half full, with a shovel.")
def _(p):
    p.box(2, 2, 58, 38, (74, 52, 36), r=1)
    p.box(5, 5, 55, 35, (22, 21, 24), r=2, line=.2)
    for _k in range(170):
        x, y = 8 + p.rng.random() * 44, 8 + p.rng.random() * 24
        if ((x - 30) / 24) ** 2 + ((y - 20) / 13) ** 2 > 1: continue
        r = .9 + p.rng.random() * 1.8; g = int(34 + p.rng.random() * 34)
        p.poly([(x - r, y), (x, y - r), (x + r, y + r * .2), (x + r * .3, y + r)], (g, g, g + 5), line=.15)
    p.line([(42, 12), (54, 30)], (132, 92, 54), 1.6); p.poly([(50, 26), (57, 29), (54, 36), (48, 32)], (110, 112, 116), line=.35)


@piece("interiors/wash_tubs", 62, 26, "U006: two wash tubs and a scrubbing board.")
def _(p):
    for i, c in ((0, (140, 158, 164)), (1, (166, 176, 176))):
        x = 3 + i * 23
        p.box(x, 3, x + 21, 22, (150, 152, 150), r=3); p.box(x + 2.4, 5.4, x + 18.6, 19.6, c, r=2.4, line=.3, light=.06)
    for x, y, r in ((9, 10, 2.6), (14, 14, 2), (33, 11, 2.4), (38, 15, 2.8)): p.dot(x, y, r, (232, 238, 238), 150)
    p.box(50, 4, 59, 20, (150, 112, 70), r=.6)
    for k in range(6): p.line([(51.4, 7 + k * 2), (57.6, 7 + k * 2)], (190, 194, 194), .8)


@piece("interiors/laundry_line", 104, 20, "U006: washing on a line: sheets, a shirt, long johns.")
def _(p):
    p.line([(1, 8), (103, 8)], (60, 48, 38), .6)
    x = 5
    for w, c in ((20, (222, 222, 214)), (13, (176, 96, 80)), (22, (206, 214, 220)), (12, (226, 218, 196)), (17, (118, 136, 156))):
        p.box(x, 5, x + w, 14, c, r=1.4, light=.2)
        for k in range(1, int(w / 3.6)): p.line([(x + k * 3.6, 6), (x + k * 3.6 + .6, 13.4)], (90, 84, 80), .4, 90)
        for q in (x + 1.6, x + w - 1.6): p.flat(q - .5, 4, q + .5, 8.4, (170, 126, 78))
        x += w + 1.6


@piece("interiors/barrels", 50, 34, "U006: barrels, one tapped.")
def _(p):
    for x, y, r in ((12, 12, 9.4), (33, 11, 9), (22, 24, 8.4)):
        p.oval(x - r, y - r, x + r, y + r, (116, 76, 44)); p.ring(x - r + 1.2, y - r + 1.2, x + r - 1.2, y + r - 1.2, (70, 68, 70), 1)
        for k in (-.5, 0, .5): p.line([(x + k * r, y - r * .74), (x + k * r, y + r * .74)], (70, 44, 26), .4, 200)
    p.box(34, 19, 48, 30, (112, 72, 42), r=3.4)
    for q in (36.4, 45): p.flat(q, 19, q + 1.4, 30, (70, 68, 70))
    p.dot(47.4, 24.6, 1.2, BRASS)


@piece("interiors/wine_rack", 72, 18, "U006: bottles in a rack (wall at the top).")
def _(p):
    p.box(2, 2, 70, 15, (74, 48, 30))
    for r in range(2):
        for k in range(13):
            x, y = 5.6 + k * 5.05, 5.4 + r * 5.6
            p.dot(x, y, 2.1, (26, 18, 14)); p.dot(x, y, 1.6, [(44, 66, 46), (88, 34, 32), (110, 78, 34)][int(p.rng.integers(3))]); p.dot(x - .4, y - .5, .5, (190, 190, 170), 190)


@piece("interiors/iron_door", 40, 22, "U006: an iron door in a cellar wall, barred and padlocked (a way on, for later).")
def _(p):
    p.box(1.5, 1.5, 38.5, 19.5, (84, 78, 74), r=1.4)
    p.box(5, 3, 35, 19.5, (70, 58, 50), r=.8)
    for x in (8, 20, 32):
        for y in (5.4, 16.6): p.dot(x, y, .8, (126, 112, 100))
    for y in (8, 14): p.box(4, y - 1, 36, y + 1, (52, 50, 52), r=.4, line=.25)
    p.box(17.4, 9, 22.6, 14.6, BRASS, r=.8, line=.35); p.dot(20, 12, .7, INK)


@piece("interiors/bricked_arch", 56, 24, "U006: an archway, bricked up long ago (a way on, for later).")
def _(p):
    p.box(1.5, 1.5, 54.5, 21.5, (92, 88, 84), r=1)
    m = p.mask(); d = ImageDraw.Draw(m); d.rectangle(p.s(8, 10, 48, 21.5), fill=255); d.ellipse(p.s(8, 2.6, 48, 22), fill=255); p.paint(m, BRICK)
    for r in range(6):
        y = 4.4 + r * 3.1
        p.line([(10 if r > 1 else 16, y), (46 if r > 1 else 40, y)], (58, 36, 30), .4, 210)
        for k in range(9): p.line([(9 + k * 5 + (r % 2) * 2.5, y), (9 + k * 5 + (r % 2) * 2.5, min(21.4, y + 3.1))], (58, 36, 30), .4, 170 if 10 < 9 + k * 5 < 44 else 0)
    p.flat(30, 12.6, 34, 15.4, (26, 18, 16))


@piece("interiors/steamer_trunk", 36, 24, "U006: a steamer trunk with labels on it.")
def _(p):
    p.box(2, 3, 34, 21, (84, 62, 44), r=1)
    for x in (6, 16.6, 27.4): p.flat(x, 3, x + 2.2, 21, (136, 100, 62), 230)
    for x, y in ((3, 4), (33, 4), (3, 20), (33, 20), (18, 4.6)): p.dot(x, y, 1, BRASS)
    p.box(10, 8, 15.4, 12, (206, 190, 150), r=.3, line=.2); p.box(21, 12, 26, 17, (168, 74, 58), r=.3, line=.2)


@piece("interiors/mop_bucket", 18, 20, "U006: a bucket and a mop.")
def _(p):
    p.oval(2, 6, 14, 18, (128, 130, 128)); p.oval(4, 8, 12, 16, (70, 84, 88), line=.3)
    p.line([(8, 12), (16, 1.6)], (150, 112, 70), 1.3)
    for k in range(6): p.line([(8, 12), (5 + k * 1.2, 15.4)], (196, 190, 170), .7)


@piece("interiors/water_cooler", 18, 18, "U006: a glass bottle on a stand.")
def _(p):
    p.box(2, 2, 16, 16, (104, 70, 44), r=1.4); p.oval(3.4, 3.4, 14.6, 14.6, (132, 176, 184), line=.35); p.dot(7.4, 7, 2.2, (226, 242, 244), 190); p.ring(6.6, 6.6, 11.4, 11.4, (90, 134, 144), .4)


@piece("interiors/switchboard", 44, 18, "U006: a telephone switchboard (wall at the top).")
def _(p):
    p.box(2, 2, 42, 15, (80, 50, 32))
    for r in range(3):
        for k in range(14): p.dot(5.4 + k * 2.55, 4.4 + r * 2.2, .62, BRASS if (k * 7 + r * 5) % 9 else (220, 70, 50))
    for k in range(5): p.line([(8 + k * 6, 8.8), (10 + k * 6.6, 13.6)], [(170, 50, 40), (60, 110, 80), (196, 180, 140)][k % 3], .6)


@piece("props/canopy_ledger", 78, 26, "U006: the Evening Ledger's canopy over its street door, which faces north (wall side at the bottom, so the letters read the right way up).")
def _(p):
    p.box(3, 3, 75, 25, (34, 40, 46), r=1)
    for k in range(6): p.line([(6 + k * 13, 24), (6 + k * 13, 11)], (92, 104, 112), .5)
    p.box(3, 3, 75, 11.4, (28, 24, 22), r=.6)
    p.words("EVENING LEDGER", 39, 7.2, 7, (214, 184, 112))


def light_canopy(p):
    p.words("EVENING LEDGER", 39, 7.2, 7, (255, 208, 120)); p.glow(39, 4, 9, (255, 190, 110), 120); p.words("EVENING LEDGER", 39, 7.2, 7, (255, 226, 160))


def sign(text, w, h, size):
    """Painted roof lettering, as the original's: worn gilt on nothing."""
    p = Piece("", w, h, "", 11)
    m = p.mask(); f = ImageFont.truetype(FONT, int(size * SS))
    ImageDraw.Draw(m).text(tuple(p.s(w / 2, h / 2)), text, font=f, fill=255, anchor="mm")
    a = np.asarray(Image.new("RGB", p.im.size, (206, 184, 126)), float) * p.cloud(.12, .74, 1.14)[..., None]
    fill = Image.fromarray(np.clip(a, 0, 255).astype("uint8")).convert("RGBA")
    worn = Image.fromarray(np.clip(np.asarray(m, float) * p.cloud(.7, .72, 1.02), 0, 255).astype("uint8"))
    p.im.paste(fill, (0, 0), worn)
    return p.im.resize((int(w * 1.7), int(h * 1.7)), Image.LANCZOS)


def press_marker():
    """The paper's pin: the brass-and-red disc of the other places (what is dark in all of them), a front page on it."""
    pins = [Image.open(os.path.join(RES, "Art/ui", f"marker_{n}.png")).convert("RGBA") for n in ("bar", "union", "hotel", "dance", "pawn")]
    blank = pins[0].copy()
    for pin in pins[1:]:
        a, b = blank.load(), pin.load()
        for y in range(blank.height):
            for x in range(blank.width):
                if sum(b[x, y][:3]) < sum(a[x, y][:3]): a[x, y] = b[x, y]
    k, s = blank.width / 64, 4
    big = Image.new("RGBA", (blank.width * s, blank.height * s)); d = ImageDraw.Draw(big)
    def box(x, y, w, h, c): d.rectangle([x * k * s, y * k * s, (x + w) * k * s, (y + h) * k * s], fill=c)
    box(21, 17, 24, 29, (40, 14, 12, 190)); box(20, 16, 24, 29, (246, 232, 200, 255)); ink = (74, 24, 20, 255)
    box(23, 19, 18, 4, ink); box(23, 26, 8, 7, ink)
    for y in (26, 29, 32): box(33, y, 8, 1.4, ink)
    for y in (36, 39.5): box(23, y, 18, 1.4, ink)
    blank.alpha_composite(big.resize(blank.size, Image.LANCZOS))
    return blank


def all_pieces():
    for i, (name, w, h, note, f) in enumerate(PIECES):
        p = Piece(name, w, h, note, 600 + i)
        f(p)
        yield name, p.done(), (w, h), "sprite", note
    p = Piece("props/canopy_ledger_lit", 78, 26, "", 99)
    light_canopy(p)
    yield "props/canopy_ledger_lit", p.done(0), (78, 26), "light", "U006: the canopy's letters and the lamp under it, alone."
    yield "ui/marker_press", press_marker(), (30, 37), "sprite", "U006 place marker: the newspaper (a front page)."
    yield "signs/ledger", sign("THE EVENING LEDGER", 225, 38, 21), (225, 38), "sprite", "U006: the Evening Ledger, painted roof lettering, transparent."
    yield "signs/marlowe_flats", sign("MARLOWE FLATS", 170, 34, 19), (170, 34), "sprite", "U006: Marlowe Flats, painted roof lettering, transparent."


def main():
    made = list(all_pieces())
    if "--sheet" in sys.argv:
        cell = 380
        rows = (len(made) + 3) // 4
        sheet = Image.new("RGB", (4 * cell, rows * 190), (104, 80, 58))
        for i, (name, im, *_rest) in enumerate(made):
            x, y = (i % 4) * cell, (i // 4) * 190
            if im.width > cell - 10: im = im.resize((cell - 10, int(im.height * (cell - 10) / im.width)))
            sheet.paste(im, (x + 5, y + 5), im)
            ImageDraw.Draw(sheet).text((x + 6, y + 172), name, fill="white")
        sheet.save(sys.argv[sys.argv.index("--sheet") + 1])
        return
    path = os.path.join(RES, "Data", "specs.json")
    raw = open(path, encoding="utf-8").read()
    specs = json.loads(raw)
    for name, im, size, kind, note in made:
        im.save(os.path.join(RES, "Art", name + ".png"), optimize=True)
        specs[name] = {"kind": kind, "template_size": [float(im.width), float(im.height)], "display_size": [float(size[0]), float(size[1])], "notes": note}
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    print(len(made), "pieces")


if __name__ == "__main__": main()
