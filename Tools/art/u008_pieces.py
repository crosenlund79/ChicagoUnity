"""U008: the pieces the city's crews and the street's damage need, painted to sit beside the original's own.

The trucks are put together from the dump truck's cab (the same hand drew it) and a new back painted here: the tow
truck's steel deck with its A-frame crane, winch and spare, the Bureau of Streets' flatbed with a ladder, a cable reel and
a tool chest. The touring cabriolet is the roadster lengthened to two benches with its four young people in it, seen
from above. And the damage: a hydrant knocked off its stand, a lamp with its glass gone, glass on the stones, a ladder.

    python Tools/art/u008_pieces.py                 # writes Resources/Art/... and adds the sizes to Data/specs.json
    python Tools/art/u008_pieces.py --sheet out.png # a contact sheet only

Needs Pillow and numpy.
"""
import colorsys, json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from u006_pieces import Piece, INK, RES

ART = os.path.join(RES, "Art")
CARS = os.path.join(ART, "cars")
STEEL, DARK, TYRE = (84, 82, 80), (52, 50, 50), (30, 29, 30)
MUSTARD, RED, OAK = (178, 140, 44), (150, 40, 34), (140, 104, 66)


def load(name): return Image.open(os.path.join(ART, name + ".png")).convert("RGBA")


# ------------------------------------------------------------------ trucks

def recolour(im, box, hue, sat, val=1.0):
    """The cab's green paint turned another colour; the glass, chrome and lamps left alone."""
    a = np.asarray(im).astype(float) / 255
    x0, y0, x1, y1 = box
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b, al = a[y, x]
            if al < .05: continue
            h, s, v = colorsys.rgb_to_hsv(r, g, b)
            if s < .14 or not (.18 < h < .5): continue
            r, g, b = colorsys.hsv_to_rgb(hue, min(1, s * sat), min(1, v * val))
            a[y, x, :3] = (r, g, b)
    return Image.fromarray((a * 255).astype("uint8"))


def unletter(im, box):
    """Paints the roof over where BRENNAN was, from the colour either side of it, row by row."""
    a = np.asarray(im).astype(float)
    x0, y0, x1, y1 = box
    for y in range(y0, y1):
        l, r = a[y, x0 - 1, :3], a[y, x1, :3]
        for x in range(x0, x1):
            k = (x - x0) / max(1, x1 - x0)
            a[y, x, :3] = l * (1 - k) + r * k
    return Image.fromarray(a.astype("uint8"))


def letter(im, text, centre, colour, size=7):
    from PIL import ImageFont
    from u006_pieces import FONT
    big = Image.new("RGBA", (im.width * 4, im.height * 4), (0, 0, 0, 0))
    ImageDraw.Draw(big).text((centre[0] * 4, centre[1] * 4), text, font=ImageFont.truetype(FONT, size * 4), fill=colour + (255,), anchor="mm")
    im.alpha_composite(big.resize(im.size, Image.LANCZOS))
    return im


def deck(kind, seed):
    """The back of a truck from above, nose (the cab) to the right: 49 by 44 on the map."""
    p = Piece("deck", 49, 44, "", seed)
    for y in (.4, 37.6):   # the rear wheels, twinned
        p.box(13, y, 29, y + 6, TYRE, r=1.6, light=.05)
        for x in range(14, 29, 2): p.line([(x, y + .8), (x, y + 5.2)], (58, 56, 56), .35)
    p.box(4, 15, 49.5, 29, DARK, r=.6, light=.05)   # chassis rails under it all
    if kind == "tow":
        p.box(1, 5, 49, 39, (72, 70, 68), r=1.2)
        for y in np.arange(7, 38, 2.2):   # tread plate
            for x in np.arange(3 + (y * 3 % 2), 45, 2.6): p.line([(x, y), (x + .9, y + .7)], (96, 94, 90), .3, 200)
        p.box(0, 6.5, 2.6, 37.5, (40, 40, 44), r=.6)
        p.box(30, 5.6, 38, 10, RED, r=.5)   # tool box
        p.line([(32, 7.8), (36, 7.8)], (210, 180, 90), .45)
        p.oval(15, 14.5, 29, 29.5, TYRE, light=.05)   # the spare
        p.oval(19.5, 19, 24.5, 25, (150, 146, 140))
        p.box(38, 9, 43.5, 35, (98, 96, 92), r=1.2)   # winch drum
        for y in np.arange(11, 34, 1.4): p.line([(38.6, y), (42.9, y + .5)], (40, 38, 38), .35)
        for side in (9.5, 34.5):   # the A-frame: two poles from beside the winch to the tip over the tail
            p.line([(41, side), (3.2, 22)], INK, 3.0)
            p.line([(41, side), (3.2, 22)], MUSTARD, 2.0)
        p.line([(24, 15.8), (24, 28.2)], INK, 2.2)
        p.line([(24, 15.8), (24, 28.2)], MUSTARD, 1.3)
        for x in np.arange(5, 38, 1.6): p.ring(x - .6, 21.4, x + .6, 22.6, (46, 44, 44), .3)   # chain along it
        p.dot(3.2, 22, 2.3, INK)
        p.dot(3.2, 22, 1.5, (110, 106, 100))
        p.ring(.2, 20, 3, 24, (60, 58, 58), .6)   # the hook
    else:
        p.box(1, 5, 49, 39, OAK, r=1.0)
        for y in np.arange(8.5, 38, 3.4): p.line([(1.6, y), (45.4, y)], (96, 70, 44), .35)   # planks
        for x in (1.5, 45.5): p.line([(x, 5.6), (x, 38.4)], (80, 60, 40), .6)
        p.box(0, 6.5, 2.4, 37.5, (40, 40, 44), r=.6)
        for y in (7.4, 14.4):   # the ladder along the near side
            p.line([(2.4, y), (44.5, y)], INK, 1.6)
            p.line([(2.4, y), (44.5, y)], (182, 144, 92), 1.0)
        for x in np.arange(4, 44, 3.2): p.line([(x, 7.4), (x, 14.4)], (162, 124, 78), .7)
        p.oval(27, 21, 41, 35.5, (88, 62, 40))   # cable reel
        for r in (5.6, 4.2, 2.8): p.ring(34 - r, 28.2 - r, 34 + r, 28.2 + r, (30, 28, 28), .45)
        p.dot(34, 28.2, 1.2, (150, 146, 140))
        p.box(4, 24, 15.5, 36.5, (76, 86, 76), r=.6)   # tool chest
        p.line([(4.4, 30.2), (15.1, 30.2)], (48, 54, 48), .4)
        p.dot(9.8, 30.2, .8, (196, 160, 70))
        p.box(16.5, 18, 25, 22, (226, 216, 196), r=.4)   # a sawhorse barrier, folded
        for x in (18, 21, 24): p.line([(x - 1, 21.6), (x, 18.4)], (164, 40, 34), .8)
        p.dot(20.6, 31.5, 1.5, (210, 60, 40))   # a red lantern
        p.glow(20.6, 31.5, 2.6, (255, 110, 60), 90)
    p.dot(1.4, 6.8, 1.05, (200, 40, 30))
    p.dot(1.4, 37.2, 1.05, (200, 40, 30))
    return p.done(shadow=.42).resize((122, 110), Image.LANCZOS)


def truck(kind, paint):
    dump = load("cars/dump_truck")
    cab = dump.crop((166, 0, 280, 110))
    if paint == "livery": cab = letter(recolour(unletter(cab, (6, 49, 42, 61)), (0, 0, 114, 110), .985, 1.0, 1.0), "LIVERY", (23, 55), (226, 206, 160), 6)
    if paint == "streets": cab = letter(recolour(unletter(cab, (6, 49, 42, 61)), (0, 0, 114, 110), .58, .4, 1.25), "STREETS", (23, 55), (232, 226, 210), 5)
    im = Image.new("RGBA", (236, 110), (0, 0, 0, 0))
    im.alpha_composite(deck(kind, 8008 if kind == "tow" else 8009), (0, 0))
    im.alpha_composite(cab, (122, 0))
    return im


# ------------------------------------------------------------------ the touring car

def touring(paint):
    """The roadster with a second bench: its cockpit's columns laid twice, then four people put in the seats."""
    src = load(paint)
    parts = [src.crop((0, 0, 46, 80)), src.crop((46, 0, 92, 80)), src.crop((58, 0, 94, 80)), src.crop((94, 0, 176, 80))]
    im = Image.new("RGBA", (sum(p.width for p in parts), 80), (0, 0, 0, 0))
    x = 0
    for p in parts: im.alpha_composite(p, (x, 0)); x += p.width
    S = 6   # people drawn six times as large and brought down, for soft edges
    big = Image.new("RGBA", (im.width * S, im.height * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    def o(x0, y0, x1, y1, fill, ink=2.2):
        d.ellipse([(x0 - ink / 2) * S, (y0 - ink / 2) * S, (x1 + ink / 2) * S, (y1 + ink / 2) * S], fill=INK + (255,))
        d.ellipse([x0 * S, y0 * S, x1 * S, y1 * S], fill=fill + (255,))
    # the benches: rear at x 58-73, front at 92-107; the car's left (the driver's side) is up
    people = [  # (seat x, y, jacket, head, hat)
        (65, 30.5, (150, 146, 136), "cap", (128, 104, 72)),       # rear left: a young man in a tweed cap, a grey jacket
        (65, 49.5, (226, 150, 170), "cloche", (60, 140, 110)),    # rear right: a girl in a green cloche, rose frock
        (99, 30.5, (176, 156, 116), "boater", (238, 222, 170)),   # the driver: a straw boater, a tan jacket
        (99, 49.5, (166, 204, 226), "cloche", (196, 50, 56)),     # beside him: a red cloche, pale blue frock
    ]
    for x, y, jacket, hat, colour in people:
        o(x - 6.5, y - 9.2, x + 6.0, y + 9.2, jacket)              # shoulders
        if hat == "cloche":
            d.ellipse([(x + 3.2) * S, (y - 2.4) * S, (x + 7.2) * S, (y + 2.4) * S], fill=INK + (255,))
            d.ellipse([(x + 3.6) * S, (y - 2.0) * S, (x + 6.8) * S, (y + 2.0) * S], fill=(238, 200, 164, 255))   # her face, under the brim
            o(x - 5.4, y - 5.6, x + 5.0, y + 5.6, colour)
            d.ellipse([(x - 2.6) * S, (y - 3.6) * S, (x + 1.0) * S, (y - .8) * S], fill=tuple(min(255, int(c * 1.35)) for c in colour) + (255,))
        elif hat == "boater":
            o(x - 6.0, y - 6.0, x + 6.0, y + 6.0, colour)
            d.ellipse([(x - 3.4) * S, (y - 3.4) * S, (x + 3.4) * S, (y + 3.4) * S], outline=(44, 40, 52, 255), width=int(1.1 * S))
        else:
            d.ellipse([(x + 2.0) * S, (y - 3.8) * S, (x + 7.4) * S, (y + 3.8) * S], fill=INK + (255,))
            d.ellipse([(x + 2.6) * S, (y - 3.2) * S, (x + 6.8) * S, (y + 3.2) * S], fill=tuple(int(c * .82) for c in colour) + (255,))   # the peak
            o(x - 5.0, y - 5.2, x + 4.4, y + 5.2, colour)
    # the driver's hands on the wheel
    d.ellipse([107 * S, 25.5 * S, 112 * S, 35.5 * S], outline=INK + (255,), width=int(1.6 * S))
    small = big.resize(im.size, Image.LANCZOS)
    im.alpha_composite(small)
    return im


# ------------------------------------------------------------------ damage

def hydrant_broken():
    p = Piece("props/hydrant_broken", 15, 15, "", 8010)
    for k in range(5):   # bits of the barrel round the stand
        a = k * 1.3 + .4
        x, y = 7.5 + np.cos(a) * 5.2, 7.5 + np.sin(a) * 5.0
        p.poly([(x - 1.1, y - .6), (x + .9, y - 1), (x + 1.2, y + .7), (x - .6, y + 1.1)], (150, 34, 30), line=.35)
    p.oval(3.6, 3.6, 11.4, 11.4, (140, 36, 32))   # the flange left on the pipe
    p.oval(5.4, 5.4, 9.6, 9.6, (24, 22, 26), light=0)
    for k in range(6):
        a = k * 1.047
        p.dot(7.5 + np.cos(a) * 3.1, 7.5 + np.sin(a) * 3.1, .4, (196, 170, 90))
    return p.done(shadow=.35)


def lamp_broken():
    """The lamp's lantern from above with its glass gone: the frame, a few jagged panes, the mantle cold."""
    p = Piece("props/lamp_head_broken", 22, 22, "", 8011)
    oct_ = [(11 + 9.4 * np.cos(a), 11 + 9.4 * np.sin(a)) for a in np.arange(8) * np.pi / 4 + np.pi / 8]
    p.poly(oct_, (214, 200, 160))
    inner = [(11 + 7.2 * np.cos(a), 11 + 7.2 * np.sin(a)) for a in np.arange(8) * np.pi / 4 + np.pi / 8]
    p.poly(inner, (36, 34, 36), line=.3)
    for k in (0, 3, 5):   # what is left of the panes, jagged
        a0, a1 = k * np.pi / 4 + np.pi / 8, (k + 1) * np.pi / 4 + np.pi / 8
        pts = [(11 + 7.1 * np.cos(a0), 11 + 7.1 * np.sin(a0)), (11 + 7.1 * np.cos(a1), 11 + 7.1 * np.sin(a1)),
               (11 + 4.4 * np.cos((a0 + a1) / 2 + .15), 11 + 4.4 * np.sin((a0 + a1) / 2 + .15)), (11 + 5.8 * np.cos(a0 + .1), 11 + 5.8 * np.sin(a0 + .1))]
        p.poly(pts, (110, 124, 128), line=.25, light=.3)
    p.oval(9, 9, 13, 13, (74, 72, 70))   # the mantle, dark
    return p.done(shadow=.3)


def glass():
    p = Piece("decals/glass", 18, 18, "", 8012)
    rng = np.random.default_rng(8012)
    for k in range(16):
        x, y = 9 + rng.normal() * 3.4, 9 + rng.normal() * 3.4
        s = .4 + rng.random() * 1.0
        p.poly([(x - s, y - s * .4), (x + s * .8, y - s), (x + s * .3, y + s * .9)], (176, 196, 204), line=0, light=.5)
    return p.done(shadow=0)


def ladder():
    p = Piece("props/works_ladder", 34, 9, "", 8013)
    for y in (1.4, 7.6):
        p.line([(1, y), (33, y)], INK, 1.8)
        p.line([(1, y), (33, y)], (184, 146, 94), 1.1)
    for x in np.arange(3, 33, 3.4): p.line([(x, 1.4), (x, 7.6)], (164, 126, 80), .8)
    return p.done(shadow=.45)


def fireman():
    """Engine Company 12's men: the docker in the navy jumper and watch cap, his blue turned to the black of a fire coat and helmet."""
    from recolour_people import PEOPLE
    out = []
    for suffix in ("", "_down"):
        src = os.path.join(PEOPLE, "worker_b" + suffix + ".png")
        if not os.path.exists(src): continue
        a = np.array(Image.open(src).convert("RGBA")).astype(np.float32)
        rgb = a[..., :3] / 255
        mx, mn = rgb.max(-1), rgb.min(-1)
        s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
        blue = (rgb[..., 2] >= rgb[..., 0]) & (s > .12) & (a[..., 3] > 8)
        grey = rgb.mean(-1, keepdims=True)
        dark = (grey * .75 + rgb * .25) * .5 * 255
        a[..., :3] = np.where(blue[..., None], dark, a[..., :3])
        out.append(("people/fireman" + suffix, Image.fromarray(a.clip(0, 255).astype(np.uint8))))
    return out


def main():
    made = [
        ("cars/tow_truck", truck("tow", "brennan"), (94.4, 44), "sprite", "U008: Brennan's tow truck: the dump truck's cab (BRENNAN on its roof), a steel deck behind with an A-frame crane, a winch, a spare; nose right, front tyres left out (cars/wheel)."),
        ("cars/tow_truck_b", truck("tow", "livery"), (94.4, 44), "sprite", "U008: the Terrace Motor Livery's tow truck: the same truck in the Livery's maroon, LIVERY on the roof."),
        ("cars/works_truck", truck("works", "streets"), (94.4, 44), "sprite", "U008: the Bureau of Streets' truck: a slate cab with STREETS on the roof, a plank flatbed with a ladder, a cable reel, a tool chest, a folded barrier and a red lantern."),
        ("cars/cabriolet", touring("cars/coupe"), (95.5, 36), "sprite", "U008: a touring cabriolet (the roadster with a second bench), top down, four young people in it: a tweed cap and a green cloche behind, a boater driving and a red cloche beside him."),
        ("cars/cabriolet_b", touring("cars/coupe_b"), (95.5, 36), "sprite", "U008: the touring cabriolet in the roadster's second paint, the same four in it."),
        ("props/hydrant_broken", hydrant_broken(), (15, 15), "sprite", "U008: a hydrant knocked off its stand: the flange on the pipe, the dark hole, bits of red barrel round it."),
        ("props/lamp_head_broken", lamp_broken(), (22, 22), "sprite", "U008: a street lamp's lantern with its glass broken: the frame, a few jagged panes, the mantle dark."),
        ("decals/glass", glass(), (18, 18), "sprite", "U008: broken glass on the stones under a lamp."),
        ("props/works_ladder", ladder(), (34, 9), "sprite", "U008: the repair gang's ladder against a lamp post, from above."),
    ] + [(n, im, (im.width / 2.0 * 0 + 0, 0), "person", "") for n, im in fireman()]
    if "--sheet" in sys.argv:
        cell = 300
        rows = (len(made) + 2) // 3
        sheet = Image.new("RGB", (3 * cell, rows * 150), (96, 92, 88))
        for i, (name, im, *_r) in enumerate(made):
            x, y = (i % 3) * cell, (i // 3) * 150
            k = min((cell - 10) / im.width, 120 / im.height, 3)
            im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
            sheet.paste(im, (x + 5, y + 5), im)
            ImageDraw.Draw(sheet).text((x + 6, y + 134), name, fill="white")
        sheet.save(sys.argv[sys.argv.index("--sheet") + 1])
        return
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for name, im, size, kind, note in made:
        im.save(os.path.join(ART, name + ".png"), optimize=True)
        if kind == "person": continue   # the people's sizes come from their base figure
        specs[name] = {"kind": kind, "template_size": [float(im.width), float(im.height)], "display_size": [float(size[0]), float(size[1])], "notes": note}
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    print(len(made), "pieces")


if __name__ == "__main__": main()
