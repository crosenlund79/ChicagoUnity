"""U009: the harbor's pieces (ships, cranes, freight on the dock, warehouse gear), modelled like pixel_props.py's and drawn by it:

    python Tools/art/pixel_props.py freighter coaster tug ...

Ships lie bow up, so a game rotation of 0 heads them up the river.
"""
import random

HULL, HULL_D, RUST, DECK, DECK_D = "5a2a26", "3a1c1c", "7a3a28", "6c5a48", "4a3e34"
BLACK, IRON, IRON_L, WHITE, CREAM = "22242a", "2c2f36", "565c68", "d8d4c6", "c9b98e"
HATCH, HATCH_L, GREEN, MUST, RED = "7c8078", "98998c", "3c5a4a", "c08a34", "a8322a"
SAND, OAK, OAK_L, OAK_D, TARP, ROPE = "b8864e", "8d5834", "b08458", "5a3a22", "4f5e4c", "bfa878"
GLASS, GLOW, ICE, COAL, STEEL = "9db7c4", "ffe2a0", "cfe2ee", "26262c", "8d939c"


def register(piece, crate_at):
    def hull(p, w, h, bow, stern, z, colour, rim):
        """A ship's outline, bow up: straight sides, a pointed bow and a rounded stern, drawn as stacked ovals and a box."""
        def shape(g, z, c, **k):
            a, b = w / 2 - g, h / 2 - g
            with p.at(0, (bow - stern) / 2):
                p.box(2 * a, 2 * b - bow - stern, z, c, over=True, **k)
            with p.at(0, -b + bow): p.disc(a, z, c, ry=bow, over=True, **k)
            with p.at(0, b - stern): p.disc(a, z, c, ry=stern, over=True, **k)
            with p.at(0, (bow - stern) / 2): p.box(2 * a, 2 * b - bow - stern + 2, z, c, over=True, bevel=.01)
        shape(0, z, colour, bevel=3)
        shape(3.5, z + .6, rim, bevel=.8)
        shape(6.5, z - 1, DECK, bevel=.4)

    def planks(p, w, y0, y1, step, z):
        y = y0
        while y < y1:
            p.line(-w / 2, y, w / 2, y, .7, z, DECK_D, over=True, bevel=.2); y += step

    def hatch(p, x, y, w, h, z=16, open=False):
        with p.at(x, y):
            p.box(w + 5, h + 5, z - 1, IRON, over=True, bevel=1)
            if open:
                p.box(w, h, z - 8, "15151a", over=True, bevel=.6)
                for k in range(3): 
                    with p.at(-w / 4 + k * w / 4, (k % 2) * 8 - 4): p.box(13, 12, z - 6, SAND, over=True, bevel=.8)
            else:
                n = max(2, int(h / 8))
                for k in range(n):
                    with p.at(0, -h / 2 + (k + .5) * h / n): p.box(w, h / n - .8, z + (k % 2) * .4, HATCH if k % 2 else HATCH_L, over=True, bevel=.8)

    def house(p, x, y, w, h, z=26, roof=CREAM, windows=True):
        with p.at(x, y):
            p.box(w + 6, h + 6, z - 6, DECK_D, r=3, over=True, bevel=1.2)
            p.box(w, h, z, WHITE, r=2.5, over=True, bevel=1.4)
            p.box(w - 7, h - 7, z + 1, roof, r=2, over=True, bevel=1)
            if windows:
                k = -w / 2 + 6
                while k < w / 2 - 4:
                    with p.at(k, -h / 2 + 1.6): p.box(4, 1.8, z + 1, GLOW, over=True, light=.98, bevel=.2)
                    k += 8

    def funnel(p, x, y, r, z=40, band=RED):
        with p.at(x, y):
            p.disc(r, z, BLACK, over=True, bevel=1.6)
            p.ring(r - .8, 1.8, z + .8, band, over=True, bevel=.6)
            p.disc(r - 3, z - 3, "101014", over=True, bevel=.5)

    def mast(p, x, y, reach, z=34):
        p.line(x, y, x - reach, y - 16, 2.2, z, MUST, over=True, bevel=1)
        p.line(x, y, x + reach, y + 16, 2.2, z, MUST, over=True, bevel=1)
        with p.at(x, y): p.disc(3.6, z + 3, OAK, over=True, bevel=1.4)

    def boat(p, x, y):
        with p.at(x, y):
            p.disc(5.4, 25, WHITE, ry=14, over=True, bevel=1.4); p.disc(3.4, 24.6, OAK, ry=11, over=True, bevel=.6)

    @piece("props/freighter", ground=False)
    def freighter(p):
        hull(p, 164, 854, 96, 52, 14, HULL, HULL_D)
        planks(p, 148, -330, 372, 14, 13.3)
        house(p, 0, -322, 104, 62, 27); house(p, 0, -330, 72, 34, 34, roof="6a4a30")
        with p.at(0, -390): p.ring(9, 2.4, 16, IRON_L, over=True, bevel=.6)
        for i, y in enumerate((-232, -152, -72, 8, 88, 168)): hatch(p, 0, y, 104, 50, 17, open=i in (1, 4))
        for y in (-192, -32, 128): mast(p, 0, y, 42)
        house(p, 0, 288, 112, 116, 27); house(p, 0, 268, 70, 48, 34, roof="6a4a30")
        funnel(p, 0, 318, 17)
        boat(p, -48, 300); boat(p, 48, 300)
        for s in (-1, 1):
            for y in (-250, -90, 50, 210):
                with p.at(s * 69, y): p.disc(3, 16, IRON, over=True, bevel=1)
        with p.at(0, 388): p.ring(8, 2.2, 16, ROPE, over=True, bevel=.8)

    @piece("props/coaster", ground=False)
    def coaster(p):
        hull(p, 120, 464, 72, 40, 13, "28384a", "c9c2ae")
        planks(p, 104, -160, 190, 13, 12.3)
        with p.at(0, -176): p.ring(8, 2.2, 15, ROPE, over=True, bevel=.8)
        hatch(p, 0, -100, 72, 62, 16, open=True); hatch(p, 0, 0, 72, 62, 16)
        mast(p, 0, -50, 30); mast(p, 0, 48, 26)
        house(p, 0, 128, 80, 92, 25); house(p, 0, 106, 52, 32, 32, roof="6a4a30")
        funnel(p, 0, 148, 12, band=WHITE)
        boat(p, -38, 190); boat(p, 38, 190)

    @piece("props/tug", ground=False)
    def tug(p):
        hull(p, 68, 186, 46, 26, 12, BLACK, MUST)
        with p.at(0, -82): p.ring(14, 5, 15, ROPE, over=True, bevel=1.6)
        for s in (-1, 1):
            for y in range(-36, 70, 22):
                with p.at(s * 32.5, y): p.disc(3.6, 15, "17171b", over=True, bevel=1.2)
        house(p, 0, -4, 38, 78, 23, roof="7a3a28", windows=False); house(p, 0, -26, 30, 26, 31, roof="6a4a30")
        funnel(p, 0, 16, 9, z=36, band=MUST)
        with p.at(0, 60): p.disc(5, 16, IRON, over=True, bevel=1.4)
        p.line(0, 48, 0, 78, 2, 15, IRON_L, over=True, bevel=.8)

    @piece("props/lighter", ground=False)
    def lighter(p):
        p.box(108, 346, 12, "4a3a2e", r=10, bevel=3)
        p.box(100, 338, 12.6, "8a6a48", r=7, over=True, bevel=1)
        p.box(84, 300, 6, "1a1a1e", r=3, over=True, bevel=1)
        rng = random.Random(4)
        for k in range(42):
            x, y = rng.uniform(-38, 38), rng.uniform(-144, 100)
            with p.at(x, y): p.disc(rng.uniform(8, 14), 9 + rng.uniform(0, 4) - abs(x) * .06, COAL if k % 4 else "33333a", over=False, bevel=3)
        house(p, 0, 132, 44, 34, 20, roof="6a4a30")
        for s in (-1, 1):
            for y in (-150, 0, 150):
                with p.at(s * 48, y): p.disc(3, 15, IRON, over=True, bevel=1)

    @piece("props/quay_crane", ground=False)
    def quay_crane(p):
        for y in (-30, 30):
            p.line(-50, y, 10, y, 7, 14, IRON, bevel=1.6)
            for x in (-48, 8):
                with p.at(x, y): p.box(12, 11, 10, IRON_L, over=True, bevel=1.4)
        with p.at(-20, 0):
            p.box(50, 46, 26, GREEN, r=3, over=True, bevel=2); p.box(38, 34, 27.5, "2c463a", r=2, over=True, bevel=1)
            with p.at(16, -12): p.box(12, 12, 29, GLASS, over=True, bevel=.8)
            with p.at(-18, 8): p.disc(5, 32, BLACK, over=True, bevel=1.4)
        for y in (-7, 7): p.line(-10, y, 56, y * .3, 3, 34, MUST, over=True, bevel=1)
        for k in range(6):
            x = -4 + k * 10; e = 7 - k * .9
            p.line(x, -e, x + 9, e - .8, 1.5, 34.4, "8a6424", over=True, bevel=.5)
        with p.at(56, 0): p.disc(4.4, 36, IRON_L, over=True, bevel=1.2)

    @piece("props/cargo_net", ground=False)
    def cargo_net(p):
        for x, y in ((-8, -8), (8, -8), (-8, 8), (8, 8)): crate_at(p, x, y, 15, 15, z=14, colour=OAK_L, cross=True)
        for k in (-14, -5, 5, 14):
            p.line(k, -19, k, 19, 1.1, 16, ROPE, over=True, bevel=.4); p.line(-19, k, 19, k, 1.1, 16, ROPE, over=True, bevel=.4)
        p.disc(3.4, 20, IRON_L, over=True, bevel=1)

    @piece("props/cargo_stack")
    def cargo_stack(p):
        for x, y, w, z in ((-18, -10, 20, 16), (4, -11, 20, 22), (21, -8, 13, 12), (-19, 10, 17, 12), (0, 11, 18, 14), (20, 11, 17, 18)):
            crate_at(p, x, y, w, 18, z=z, colour=OAK_L if z % 4 else SAND, cross=True)

    @piece("props/cargo_tarp")
    def cargo_tarp(p):
        tarp(p)

    def tarp(p):
        p.box(58, 40, 15, TARP, r=6, bevel=5)
        p.box(34, 22, 18, "5c6c58", r=5, over=True, bevel=4)
        for x in (-16, 14): p.line(x, -20, x + 2, 20, 1.5, 19, ROPE, over=True, bevel=.6)
        p.line(-29, 3, 29, -2, 1.5, 19, ROPE, over=True, bevel=.6)

    @piece("interiors/tarp_stack")
    def tarp_stack(p):
        tarp(p)

    @piece("props/cable_drum")
    def cable_drum(p):
        p.disc(13, 12, OAK, bevel=1.4); p.ring(10, 1.2, 12.4, OAK_D, over=True, bevel=.4); p.disc(5, 13, OAK_L, over=True, bevel=1); p.disc(2, 11, BLACK, over=True, bevel=.5)

    @piece("props/rope_coil")
    def rope_coil(p):
        p.ring(6.6, 4, 4, ROPE, bevel=1.6); p.ring(3.4, 2.4, 5, "a08a5c", over=True, bevel=1); p.line(6, 3, 9, 8, 1.8, 3, ROPE, bevel=.7)

    @piece("props/mooring_post")
    def mooring_post(p):
        p.disc(5.6, 6, IRON, bevel=1.4); p.disc(3.8, 9, IRON_L, over=True, bevel=2)

    @piece("props/oil_drums")
    def oil_drums(p):
        for x, y, c in ((-11, -6, "46524a"), (3, -7, "6a3a2c"), (12, 4, "46524a"), (-6, 7, "3a444e")):
            with p.at(x, y): p.disc(7, 13, c, over=True, bevel=1.2); p.ring(5.4, .9, 13.4, IRON, over=True, bevel=.3); p.disc(1.3, 13.8, STEEL, over=True, bevel=.4)

    @piece("props/timber_pile")
    def timber_pile(p):
        for k in range(8):
            with p.at((k * 7 % 5) - 2, -17.5 + k * 5): p.box(100, 4.4, 12 + (k % 3), "c89a5c" if k % 2 else "b5884c", over=True, bevel=1)
        for x in (-34, 2, 36): p.line(x, -20, x, 20, 2, 16, OAK_D, over=True, bevel=.6)

    @piece("props/guard_hut")
    def guard_hut(p):
        p.box(44, 38, 24, "5a4632", r=1, bevel=2); p.box(38, 32, 27, "6a3a2c", over=True, bevel=1.4)
        for k in range(-12, 13, 6): p.line(-19, k, 19, k, .8, 27.6, "4a2820", over=True, bevel=.3)
        with p.at(14, -9): p.disc(3.4, 33, BLACK, over=True, bevel=1)

    @piece("props/coal_heap")
    def coal_heap(p):
        rng = random.Random(9)
        p.disc(50, 18, COAL, ry=40, bevel=34)
        for k in range(90):
            x, y = rng.uniform(-46, 46), rng.uniform(-36, 36)
            if (x / 48) ** 2 + (y / 38) ** 2 < 1:
                with p.at(x, y): p.disc(rng.uniform(2.5, 5), 20 - 14 * ((x / 48) ** 2 + (y / 38) ** 2), "34343c" if k % 3 else "18181c", over=True, bevel=1.6)

    @piece("props/chain_post")
    def chain_post(p):
        p.disc(3.4, 8, IRON_L, bevel=1.4); p.disc(1.5, 9, MUST, over=True, bevel=.5)

    @piece("interiors/hoist", ground=False)
    def hoist(p):
        p.line(-28, 0, 28, 0, 5, 30, IRON, bevel=1.2); p.line(-28, 0, 28, 0, 1.6, 31, IRON_L, over=True, bevel=.5)
        with p.at(4, 0): p.box(13, 13, 34, MUST, r=2, over=True, bevel=1.4); p.disc(3, 35.4, IRON, over=True, bevel=1)
        with p.at(4, 13): p.ring(3.4, 1.8, 24, STEEL, over=True, bevel=.6)
        p.line(4, 6, 4, 11, 1.2, 28, STEEL, over=True, bevel=.4)

    @piece("interiors/ice_blocks")
    def ice_blocks(p):
        for k, (x, y, z) in enumerate(((-18, -7, 13), (1, -8, 16), (19, -6, 12), (-18, 9, 12), (2, 9, 13), (20, 9, 15))):
            with p.at(x, y): p.box(17, 14, z, ICE if k % 2 else "b4d0e2", r=1, over=True, bevel=1.6); p.line(-5, -3, 2, -4.5, 1, z + .4, "f2fafe", over=True, bevel=.3)
        p.poly([(-28, -16), (-8, -16), (-12, -5), (-28, -2)], 18, "9a8258", bevel=1.6)

    @piece("interiors/fish_boxes")
    def fish_boxes(p):
        for x in (-16.5, 0, 16.5):
            for y in (-8, 8):
                with p.at(x, y):
                    p.box(15, 14, 9, OAK, over=True, bevel=1); p.box(12, 11, 7, ICE, over=True, bevel=.6)
                    for k in (-3, 0, 3): p.line(-4, k, 4, k + 1, 2, 8.4, "7e93a4" if k else "93a8b4", over=True, bevel=.8)

    @piece("interiors/platform_scale")
    def platform_scale(p):
        p.box(30, 24, 5, IRON, r=1, bevel=1.4); p.box(24, 18, 5.6, IRON_L, over=True, bevel=.6)
        with p.at(0, -11): p.box(16, 4, 14, OAK_D, over=True, bevel=1); p.disc(2.6, 15.5, GLOW, over=True, bevel=.6)

    @piece("interiors/cage_door")
    def cage_door(p):
        p.box(44, 4.5, 14, IRON, bevel=1)
        for k in range(-18, 19, 6): 
            with p.at(k, 0): p.disc(1.7, 16, IRON_L, over=True, bevel=.6)
        with p.at(10, 0): p.box(6, 7, 17, MUST, r=1, over=True, bevel=1)
