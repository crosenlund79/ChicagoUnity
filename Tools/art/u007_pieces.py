"""U007: the pieces the underground needs - brick and platform floors, ladders, pipes, sluices, grates, turnstiles, the
ticket booth, station boards, a tunnel car, the subway cars, a police barrier and the subway's map pin.

Painted by code in the manner of u006_pieces.py (whose helpers it uses): seen from above, the wall side at the top.

    python Tools/art/u007_pieces.py                 # writes Resources/Art/... and adds the sizes to Data/specs.json
    python Tools/art/u007_pieces.py --sheet out.png # a contact sheet only
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import u006_pieces as base
from u006_pieces import Piece, INK, IRON, STEEL, BRASS, CREAM, OAK, BRICK, RES, FONT

PIECES = []
GREEN, RUST, SOOT = (38, 70, 54), (118, 66, 40), (40, 36, 34)


def piece(name, w, h, note):
    def wrap(f):
        PIECES.append((name, w, h, note, f))
        return f
    return wrap


@piece("interiors/ladder", 18, 30, "U007: iron rungs up a shaft, from above (the wall at the top).")
def _(p):
    p.box(1, 1, 17, 6, (54, 50, 48), r=.4)                        # the shaft's lip
    for x in (3, 15): p.box(x - 1.2, 2, x + 1.2, 29, IRON, r=.6, line=.35)
    for k in range(5): p.box(3, 7 + k * 4.6, 15, 8.4 + k * 4.6, STEEL, r=.3, line=.3)


@piece("interiors/pipes", 120, 14, "U007: two pipes along a wall, flanged and bracketed (the wall at the top).")
def _(p):
    p.box(1, 1.5, 119, 6.5, (112, 92, 70), r=2.4, line=.4)
    p.box(1, 7.5, 119, 12.5, (84, 86, 88), r=2.4, line=.4)
    for x in range(6, 120, 28):
        p.box(x, .5, x + 2.6, 13.5, IRON, r=.4, line=.3)
    for x in (44, 98): p.box(x, 7, x + 1.6, 13, (150, 150, 146), r=.4, line=.25)


@piece("interiors/valve", 16, 16, "U007: a valve wheel on a main.")
def _(p):
    p.ring(2, 2, 14, 14, (150, 40, 30), 1.4)
    for a in range(0, 360, 60):
        x, y = 8 + 5 * np.cos(np.radians(a)), 8 + 5 * np.sin(np.radians(a))
        p.line([(8, 8), (x, y)], (130, 36, 28), .9)
    p.dot(8, 8, 1.6, IRON)


@piece("interiors/sluice", 72, 24, "U007: a sluice gate in its iron frame, the wheel that raises it (the wall at the top).")
def _(p):
    p.box(2, 2, 70, 9, (64, 62, 60), r=.6)
    p.box(8, 6, 64, 20, (70, 60, 50), r=.4, light=.06)
    for x in range(12, 62, 7): p.line([(x, 7), (x, 19)], (46, 40, 36), .5)
    p.box(31, 1, 41, 11, IRON, r=.6)
    p.ring(30, 0, 42, 12, (160, 46, 32), 1.1)
    for x in (4, 68): p.box(x - 2, 2, x + 2, 22, IRON, r=.5)


@piece("interiors/grate", 64, 16, "U007: an iron grate across a culvert, the water going under it.")
def _(p):
    p.box(1, 3, 63, 13, (30, 36, 38), r=.4, line=.3)
    for x in range(4, 62, 5): p.box(x, 2, x + 2, 14, (78, 76, 74), r=.3, line=.25)
    p.box(1, 2, 63, 4, IRON, r=.3)
    p.box(1, 12, 63, 14, IRON, r=.3)


@piece("interiors/cage_lamp", 10, 10, "U007: a working lamp in a wire cage on a tunnel wall.")
def _(p):
    p.glow(5, 5, 4, (255, 214, 140), 180)
    p.oval(2.6, 2.6, 7.4, 7.4, (250, 226, 160), line=.3)
    p.ring(1.4, 1.4, 8.6, 8.6, (44, 40, 36), .5)
    p.line([(1.4, 5), (8.6, 5)], (44, 40, 36), .4); p.line([(5, 1.4), (5, 8.6)], (44, 40, 36), .4)


@piece("interiors/lantern", 12, 12, "U007: a hand lantern set on the ground.")
def _(p):
    p.glow(6, 6, 5, (255, 200, 120), 170)
    p.oval(2.5, 2.5, 9.5, 9.5, (60, 56, 50), line=.35)
    p.oval(4, 4, 8, 8, (255, 220, 150), line=0)
    p.line([(2.5, 6), (9.5, 6)], INK, .5)


@piece("interiors/bedroll", 34, 16, "U007: a sleeper's blankets and an old coat on newspapers.")
def _(p):
    p.box(1, 2, 33, 15, (196, 186, 160), r=.8, light=.04)
    for k in range(5): p.line([(3 + k * 6, 3), (4 + k * 6, 14)], (150, 140, 120), .3, 160)
    p.box(4, 3, 28, 13, (86, 70, 58), r=3)
    p.box(22, 4, 31, 12, (60, 52, 46), r=2)


@piece("interiors/turnstile", 22, 22, "U007: a cast-iron turnstile, its three arms, the token slot on the post.")
def _(p):
    p.oval(7, 7, 15, 15, (58, 56, 54), line=.4)
    for a in (90, 210, 330):
        x, y = 11 + 9.5 * np.cos(np.radians(a)), 11 + 9.5 * np.sin(np.radians(a))
        p.line([(11, 11), (x, y)], (150, 146, 140), 1.3)
        p.dot(x, y, .9, (170, 166, 160))
    p.dot(11, 11, 2.2, BRASS)
    p.flat(10.2, 9.4, 11.8, 10.2, INK)


@piece("interiors/ticket_booth", 66, 40, "U007: the agent's booth: oak, a brass grille over the window, TOKENS on the glass (the public at the bottom).")
def _(p):
    p.box(2, 2, 64, 36, OAK, r=1.2)
    p.box(5, 5, 61, 24, (60, 44, 32), r=.6, light=.05)
    p.box(8, 25, 58, 35, (150, 170, 176), r=.5, light=.2)
    for x in range(10, 58, 4): p.line([(x, 25), (x, 35)], BRASS, .4)
    p.box(24, 32, 42, 38.5, BRASS, r=.5, line=.3)
    p.words("TOKENS", 33, 29.4, 4.6, (240, 222, 170))
    p.dot(14, 14, 2.4, (90, 70, 50)); p.box(40, 10, 56, 18, CREAM, r=.3, line=.25)


def board(text, w=150, h=16, ground=GREEN):
    def f(p):
        p.box(1, 1, w - 1, h - 1, (28, 26, 24), r=.6)
        p.box(2.2, 2.2, w - 2.2, h - 2.2, ground, r=.5, light=.06)
        p.box(3.4, 3.4, w - 3.4, h - 3.4, ground, r=.4, line=.25, light=.02)
        p.words(text, w / 2, h / 2 + .4, h * .52, (232, 222, 192))
    return f


for key, text in (("marlowe", "MARLOWE AVENUE"), ("halloran", "HALLORAN SQUARE"), ("market", "MARKET STREET")):
    piece(f"interiors/sign_{key}", 150, 16, f"U007: the station's enamel name board, {text.title()}.")(board(text))
piece("interiors/sign_trains", 70, 14, "U007: TO TRAINS, an enamel board with a pointing hand.")(board("TO TRAINS  >", 70, 14))
piece("interiors/sign_out", 70, 14, "U007: WAY OUT, an enamel board.")(board("WAY OUT", 70, 14, (110, 34, 30)))
piece("interiors/sign_tunnel", 80, 14, "U007: the tunnel company's board, NO ADMITTANCE.")(board("NO ADMITTANCE", 80, 14, (70, 64, 52)))


@piece("interiors/tunnel_car", 62, 26, "U007: a narrow-gauge freight tunnel car, a little hopper on four wheels, rusted.")
def _(p):
    for x in (10, 50):
        for y in (3, 23): p.box(x - 4, y - 2.4, x + 4, y + 2.4, SOOT, r=.8, line=.3)
    p.box(3, 5, 59, 21, RUST, r=1)
    p.box(6, 8, 56, 18, (74, 44, 30), r=.6, light=.04)
    for x in (19, 31, 43): p.line([(x, 8), (x, 18)], (54, 34, 24), .5)
    p.box(1, 11, 4, 15, IRON, r=.4); p.box(58, 11, 61, 15, IRON, r=.4)


@piece("props/subway_car", 260, 44, "U007: a steel subway car from above, running along x: the clerestory roof, ventilators, the end doors.")
def _(p):
    p.box(2, 3, 258, 41, (40, 64, 54), r=3, light=.1)
    p.box(10, 14, 250, 30, (52, 80, 66), r=2, light=.06)                 # the clerestory
    for x in range(22, 246, 26): p.oval(x - 3.5, 18.5, x + 3.5, 25.5, (70, 74, 72), line=.3)
    for x in (4, 254): p.box(x - 2, 10, x + 2, 34, IRON, r=.4)
    for x in (66, 194):
        for y in (3, 39): p.box(x - 10, y - 1.2, x + 10, y + 1.2, (24, 26, 26), r=.3, line=0)
    p.line([(8, 8.4), (252, 8.4)], (30, 44, 38), .5); p.line([(8, 35.6), (252, 35.6)], (30, 44, 38), .5)


def light_car(p):
    for y in (4.2, 39.8):
        for x in range(14, 250, 16):
            if abs(x - 66) < 12 or abs(x - 194) < 12: continue
            p.box(x - 5, y - 1.3, x + 5, y + 1.3, (255, 226, 160), r=.3, line=0)
    for x in (66, 194):
        for y in (4.2, 39.8): p.box(x - 9, y - 1.3, x + 9, y + 1.3, (255, 214, 140), r=.3, line=0)


@piece("props/roadblock", 70, 16, "U007: a police barrier: a striped board on two sawhorses, a lantern hung on it.")
def _(p):
    for x in (8, 62):
        p.line([(x - 5, 2), (x + 5, 14)], OAK, 1.2); p.line([(x + 5, 2), (x - 5, 14)], OAK, 1.2)
    p.box(2, 5.5, 68, 10.5, CREAM, r=.4)
    for x in range(6, 68, 10): p.poly([(x, 5.6), (x + 5, 5.6), (x + 1, 10.4), (x - 4, 10.4)], (170, 34, 28), line=0)
    p.glow(35, 8, 4, (255, 120, 60), 150); p.dot(35, 8, 1.8, (255, 160, 90))


def subway_marker():
    """The subway's pin: the brass disc of the other places, a train's face on it."""
    pins = [Image.open(os.path.join(RES, "Art/ui", f"marker_{n}.png")).convert("RGBA") for n in ("bar", "union", "hotel", "dance", "pawn")]
    blank = pins[0].copy()
    for pin in pins[1:]:
        a, b = blank.load(), pin.load()
        for y in range(blank.height):
            for x in range(blank.width):
                if sum(b[x, y][:3]) < sum(a[x, y][:3]): a[x, y] = b[x, y]
    k, s = blank.width / 64, 4
    big = Image.new("RGBA", (blank.width * s, blank.height * s)); d = ImageDraw.Draw(big)
    def box(x, y, w, h, c, r=0): d.rounded_rectangle([x * k * s, y * k * s, (x + w) * k * s, (y + h) * k * s], radius=r * k * s, fill=c)
    green, cream, ink = (36, 74, 56, 255), (246, 232, 200, 255), (24, 20, 16, 255)
    box(20, 15, 24, 28, green, 5); box(23, 19, 18, 9, cream, 1.5); box(31.4, 19, 1.2, 9, green)
    for x in (24, 37): box(x, 32, 3, 3, (255, 220, 140, 255), 1.5)
    box(22, 42, 6, 3, ink); box(36, 42, 6, 3, ink)
    blank.alpha_composite(big.resize(blank.size, Image.LANCZOS))
    return blank


def all_pieces():
    for i, (name, w, h, note, f) in enumerate(PIECES):
        p = Piece(name, w, h, note, 700 + i)
        f(p)
        yield name, p.done(.35 if name.startswith("props/subway") else .5), (w, h), "sprite", note
    p = Piece("props/subway_car_lit", 260, 44, "", 98)
    light_car(p)
    yield "props/subway_car_lit", p.done(0), (260, 44), "light", "U007: the subway car's lit windows and doors, alone."
    yield "ui/marker_subway", subway_marker(), (30, 37), "sprite", "U007 place marker: the subway (a train's face)."
    for key, text in (("marlowe", "SUBWAY  MARLOWE AVE"), ("halloran", "SUBWAY  HALLORAN SQ"), ("market", "SUBWAY  MARKET ST")):
        yield f"signs/subway_{key}", base.sign(text, 210, 34, 18), (210, 34), "sprite", f"U007: {text.title()}, painted roof lettering, transparent."


def tile(name, px, world, note, paint):
    rng = np.random.default_rng(len(name))
    im = paint(px, rng)
    return name, im, world, note


def brick(px, rng):
    """Wet brick pavers in a running bond, worn in the middle, the mortar dark."""
    im = Image.new("RGB", (px, px), (46, 34, 30)); d = ImageDraw.Draw(im)
    bw, bh = px // 4, px // 8
    for j in range(8):
        off = (bw // 2) * (j % 2)
        for i in range(-1, 5):
            x, y = i * bw + off, j * bh
            c = np.array((112, 60, 46)) * (.72 + .3 * rng.random()) + rng.integers(-6, 7, 3)
            d.rounded_rectangle([x + 2, y + 2, x + bw - 2, y + bh - 2], 3, fill=tuple(int(v) for v in c))
    a = np.asarray(im, float)
    n = np.asarray(Image.fromarray((rng.random((px // 16, px // 16)) * 255).astype("uint8")).resize((px, px), Image.BICUBIC), float) / 255
    a = a * (.78 + .32 * n[..., None])
    sheen = np.asarray(Image.fromarray((rng.random((px // 32, px // 32)) * 255).astype("uint8")).resize((px, px), Image.BICUBIC), float) / 255
    a = a + (np.clip(sheen - .62, 0, 1) * 90)[..., None] * np.array((.7, .8, .9))
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8")).filter(ImageFilter.GaussianBlur(.6)).convert("RGBA")


def platform(px, rng):
    """Small cream tiles, grimed at the joints, a little darker where the crowds stand."""
    im = Image.new("RGB", (px, px), (88, 84, 74)); d = ImageDraw.Draw(im)
    t = px // 8
    for j in range(8):
        for i in range(8):
            c = np.array((204, 196, 172)) * (.86 + .16 * rng.random())
            d.rectangle([i * t + 1, j * t + 1, i * t + t - 2, j * t + t - 2], fill=tuple(int(v) for v in c))
    a = np.asarray(im, float)
    n = np.asarray(Image.fromarray((rng.random((px // 16, px // 16)) * 255).astype("uint8")).resize((px, px), Image.BICUBIC), float) / 255
    a = a * (.8 + .22 * n[..., None])
    return Image.fromarray(np.clip(a, 0, 255).astype("uint8")).convert("RGBA")


TILES = [tile("interiors/floor_brick", 256, 96.0, "U007: wet brick pavers in a running bond (sewers, tunnels).", brick),
         tile("interiors/floor_platform", 128, 48.0, "U007: small cream platform tiles, grimed at the joints.", platform)]


def main():
    made = list(all_pieces())
    if "--sheet" in sys.argv:
        cell = 380
        rows = (len(made) + len(TILES) + 3) // 4
        sheet = Image.new("RGB", (4 * cell, rows * 190), (104, 80, 58))
        for i, (name, im, *_rest) in enumerate(made + [(n, t, w, s) for n, t, w, s in TILES]):
            x, y = (i % 4) * cell, (i // 4) * 190
            if im.width > cell - 10: im = im.resize((cell - 10, int(im.height * (cell - 10) / im.width)))
            if im.height > 160: im = im.resize((int(im.width * 160 / im.height), 160))
            sheet.paste(im, (x + 5, y + 5), im)
            ImageDraw.Draw(sheet).text((x + 6, y + 172), name, fill="white")
        sheet.save(sys.argv[sys.argv.index("--sheet") + 1])
        return
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for name, im, size, kind, note in made:
        im.save(os.path.join(RES, "Art", name + ".png"), optimize=True)
        specs[name] = {"kind": kind, "template_size": [float(im.width), float(im.height)], "display_size": [float(size[0]), float(size[1])], "notes": note}
    for name, im, world, note in TILES:
        im.save(os.path.join(RES, "Art", name + ".png"), optimize=True)
        specs[name] = {"kind": "tile", "template_size": [float(im.width), float(im.height)], "tile_world_size": world, "notes": note}
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    print(len(made) + len(TILES), "pieces")


if __name__ == "__main__": main()
