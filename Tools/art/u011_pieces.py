"""U011: what stands in the new places, and the names on their roofs.

    python Tools/art/u011_pieces.py            # sizes in Data/specs.json, the roof lettering in Art/signs
    python Tools/art/pixel_props.py coffin bier boxing_ring ...   (this script prints the line)
"""
import json, math, os, sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

SIZES = {
    "coffin": (26, 66, "A closed coffin."), "bier": (40, 78, "A coffin on its bier, lilies on the lid."), "body_drawers": (120, 22, "The morgue's drawers (wall at the top)."),
    "slab": (30, 70, "A slab with somebody under a sheet."), "boxing_ring": (150, 150, "A boxing ring: canvas, ropes, posts."), "punch_bag": (20, 20, "A heavy bag on its chain."),
    "stage": (210, 70, "A stage's boards with footlights along the lower edge."), "theatre_seats": (110, 18, "A row of plush theatre seats, backs at the bottom."),
    "sewing_machine": (48, 28, "A treadle sewing machine on its table."), "mannequin": (20, 18, "A tailor's dummy in a half-made jacket."), "cloth_bolts": (84, 18, "Bolts of cloth on a shelf (wall at the top)."),
    "camera_stand": (24, 30, "A studio camera on its tripod, the lens at the top."), "backdrop": (110, 16, "A painted studio backdrop (wall at the top)."), "book_shelf": (100, 16, "Books, floor to ceiling (wall at the top)."),
    "chemist_shelf": (110, 18, "A chemist's jars and drawers (wall at the top)."), "bunk_cage": (34, 66, "A cot in a chicken-wire cage, the men's hotel's."), "lathe": (90, 30, "An engine lathe."),
    "vat": (54, 54, "A wooden vat, full."), "pump": (24, 24, "A gasoline pump from above."), "doll_shelf": (110, 18, "A shelf of finished dolls (wall at the top)."),
    "crystal_table": (40, 40, "A fortune teller's table: a fringed cloth, a glass ball, cards."), "bird_cages": (96, 20, "Canaries in cages (wall at the top)."), "chess_table": (50, 50, "A cafe table, a game of chess left standing."),
    "school_desk": (34, 26, "A school desk with its bench."), "judge_bench": (130, 34, "The judge's bench, high (wall at the top)."), "cell_bars": (90, 8, "Bars."),
    "bank_counter": (150, 26, "A bank's counter behind its brass grille."), "vault_door": (54, 24, "A vault's round door, standing open a hand's breadth (wall at the top)."), "soup_range": (80, 28, "A kitchen range with three great pots (wall at the top)."),
    "dice_table": (110, 54, "A dice table with its high rail."), "cradle": (26, 34, "A cradle."), "flowers": (34, 26, "A stand of funeral lilies."), "brass_bed": (46, 68, "A brass bed with a satin cover."),
    "hand_press": (60, 44, "A hand printing press with a sheet of something green on it."), "clocks": (110, 14, "A wall of clocks, no two agreeing (wall at the top)."), "bar_low": (120, 22, "A bar made of planks on barrels."),
    "produce_crates": (70, 30, "Cabbages, oranges and onions in open crates."), "gear_bench": (92, 28, "A fitter's bench: gears, files, a vice (wall at the top)."), "card_index": (70, 20, "A wall of card-index drawers (wall at the top)."),
    "lectern": (30, 22, "A lectern with a carafe."), "chaise": (60, 26, "A velvet chaise longue."), "chandelier": (60, 60, "A chandelier's light on the floor below."), "fan_rail": (100, 8, "A brass rail."),
}


def register(piece):
    BRASS, OAK, OAK_D, OAK_L, BLACK, RED, CREAM, STEEL = "d9ac4a", "7a4a2a", "4c2c18", "9a6238", "1b1c22", "8e1f28", "efe6d0", "8d939c"
    P = lambda name, **k: piece("interiors/" + name, **k)

    def box(p, x, y, w, h, z, c, turn=0, **k):
        with p.at(x, y, turn): p.box(w, h, z, c, over=True, **k)

    def disc(p, x, y, r, z, c, **k):
        with p.at(x, y): p.disc(r, z, c, over=True, **k)

    def casket(p, s=1.0):
        p.poly([(-7 * s, -31 * s), (7 * s, -31 * s), (12 * s, -14 * s), (8 * s, 31 * s), (-8 * s, 31 * s), (-12 * s, -14 * s)], 14, "5a2f1a", bevel=2, over=True)
        p.poly([(-4 * s, -27 * s), (4 * s, -27 * s), (8 * s, -13 * s), (5 * s, 27 * s), (-5 * s, 27 * s), (-8 * s, -13 * s)], 16, "7a4426", bevel=1.4, over=True)
        box(p, 0, -13 * s, 2, 12 * s, 17, BRASS, bevel=.5); box(p, 0, -15 * s, 7 * s, 2, 17, BRASS, bevel=.5)
        for y in (-4, 16):
            for x in (-1, 1): box(p, x * 10.4 * s, y * s, 1.6, 6, 15, BRASS, bevel=.5)

    @P("coffin")
    def coffin(p): casket(p)

    @P("bier")
    def bier(p):
        p.box(34, 72, 6, "2a2230", r=3, bevel=2); casket(p, .96)
        for x, y in ((-3, 8), (3, 12), (0, 4), (-4, 14), (4, 6), (0, 15)): disc(p, x, y, 2.6, 19, CREAM, bevel=1); disc(p, x, y, .9, 20, "e0b64a", bevel=.3)
        for x, y in ((-14, -30), (14, -30)): disc(p, x, y, 2.2, 22, "ffe2a0", bevel=.5, light=.95)

    @P("body_drawers")
    def body_drawers(p):
        p.box(117, 19, 20, "5c646c", bevel=1.6, metal=.4)
        for k in range(5):
            box(p, -46 + 23 * k, 1, 20, 14, 21, "8b949c", bevel=1, metal=.5); box(p, -46 + 23 * k, 5, 8, 2, 23, "2a2d33", bevel=.4); box(p, -46 + 23 * k, -2.5, 6, 3, 22, CREAM, bevel=.2)

    @P("slab")
    def slab(p):
        p.box(27, 66, 10, "8b949c", r=2, bevel=1.6, metal=.5); box(p, 0, 0, 21, 60, 12, "e8e6de", r=5, bevel=3)
        disc(p, 0, -22, 5.5, 15, "f2f0ea", bevel=3); box(p, 0, 2, 13, 32, 14.5, "f2f0ea", r=6, bevel=4); box(p, 0, 24, 8, 8, 14.5, "dcdad0", r=3, bevel=2); box(p, 5, 30, 4, 3, 16, "e0c060", bevel=.3)

    @P("boxing_ring")
    def boxing_ring(p):
        p.box(146, 146, 8, "3c2a20", r=2, bevel=2); box(p, 0, 0, 136, 136, 9, "c9bfa4", bevel=.6)
        for k in range(-4, 5): p.line(k * 15, -66, k * 15, 66, .9, 9.2, "b7ac90", over=True, bevel=.1)
        disc(p, 12, -18, 5, 9.3, "a98a78", bevel=.1); disc(p, -24, 20, 3.4, 9.3, "a07868", bevel=.1)
        for s in (-1, 1):
            p.line(-66, 66 * s, 66, 66 * s, 2, 24, RED, over=True, bevel=.7); p.line(66 * s, -66, 66 * s, 66, 2, 24, RED, over=True, bevel=.7)
            p.line(-62, 62 * s, 62, 62 * s, 1.5, 20, CREAM, over=True, bevel=.5); p.line(62 * s, -62, 62 * s, 62, 1.5, 20, CREAM, over=True, bevel=.5)
        for x in (-1, 1):
            for y in (-1, 1): disc(p, 66 * x, 66 * y, 5, 28, "2f4fa0" if x == y else RED, bevel=2)

    @P("punch_bag")
    def punch_bag(p): p.disc(7.6, 26, "6a3a22", bevel=3.4); disc(p, 0, 0, 2, 30, STEEL, bevel=.8); box(p, 3.4, 4, 5, 3, 27, "8a5634", bevel=.5)

    @P("stage")
    def stage(p):
        p.box(206, 64, 9, "8a5a34", r=1, bevel=1.4)
        for k in range(-5, 6): p.line(-101, k * 5.8, 101, k * 5.8, .9, 9.3, "6e4426", over=True, bevel=.1)
        box(p, 0, 31, 206, 4, 11, "3c2418", bevel=.8)
        for k in range(12): disc(p, -93 + k * 16.9, 30, 2.3, 13, "ffe2a0", bevel=.6, light=.95)

    @P("theatre_seats")
    def theatre_seats(p):
        for k in range(6): box(p, -43 + k * 17.2, -1.6, 14, 10, 8, "a3242e", r=2, bevel=1.8); box(p, -43 + k * 17.2, 5.4, 14.6, 3.6, 13, "6d161e", r=1.2, bevel=1.2)

    @P("sewing_machine")
    def sewing_machine(p):
        p.box(45, 23, 12, OAK, r=1, bevel=1.4); box(p, 4, -2, 22, 5, 18, BLACK, r=1.5, bevel=1.4); box(p, -8, -2, 4, 9, 20, BLACK, r=1, bevel=1.2); disc(p, 17, -2, 4, 19, STEEL, bevel=1, metal=.6)
        box(p, -11, 6, 17, 8, 13, "3d5a78", turn=8, bevel=.5); p.line(0, -2, 10, -2, 1, 20, BRASS, over=True, bevel=.2)

    @P("mannequin")
    def mannequin(p): p.disc(7.6, 18, "4a5468", ry=5.4, bevel=2.6); disc(p, 0, 0, 2.6, 24, OAK_L, bevel=1.2); p.line(0, 1, 0, 5.4, 1, 20, CREAM, over=True, bevel=.2); p.line(-6, 2, -2, 4, .9, 20, CREAM, over=True, bevel=.2)

    @P("cloth_bolts")
    def cloth_bolts(p):
        p.box(81, 15, 10, OAK_D, bevel=1.2)
        for k, c in enumerate(("3d5a78", "6a2c30", "57604a", "2e3038", "8a7a5c", "48485a", "7a5230", "39403c")): box(p, -35 + k * 10, .5, 8.4, 11.6, 15 + k % 3, c, r=2.4, bevel=2.2)

    @P("camera_stand")
    def camera_stand(p):
        for a in (90, 210, 330): p.line(0, 2, 10 * math.cos(math.radians(a)), 2 + 10 * math.sin(math.radians(a)), 2, 8, OAK, over=True, bevel=.7)
        box(p, 0, 1, 12, 13, 22, OAK_L, r=1, bevel=1.3); box(p, 0, -6, 9, 5, 23, BLACK, bevel=.8); disc(p, 0, -10.4, 3.2, 24, BRASS, bevel=1, metal=.6); box(p, 0, 8.6, 13, 6, 22, "20222a", r=2, bevel=2)

    @P("backdrop")
    def backdrop(p):
        p.box(107, 12, 20, "7c8ea0", bevel=1); box(p, -30, 1, 40, 8, 21, "93a48c", r=3, bevel=.6); box(p, 24, 1, 44, 7, 21, "a8b4bc", r=3, bevel=.6)
        for x in (-50, 50): disc(p, x, 0, 3, 24, BRASS, bevel=1)
        box(p, 6, -1, 5, 9, 22, "d8d2c0", bevel=.4)

    @P("book_shelf")
    def book_shelf(p):
        p.box(97, 13, 18, OAK_D, bevel=1.2)
        for k in range(30): box(p, -45 + k * 3.1, 1 + (k * 7 % 3) * .5, 2.7, 8.6 - (k * 5 % 4) * .7, 19 + k % 3, ("6a2c30", "2f4a3a", "8a6a34", "33405a", "7a4a2a", "b0a488")[(k * 7 + k // 5) % 6], bevel=.5)

    @P("chemist_shelf")
    def chemist_shelf(p):
        p.box(107, 15, 18, OAK, bevel=1.3)
        for k in range(13): disc(p, -49 + k * 8.2, -2, 2.9, 23, ("9db7c4", "3f7a5a", "b0622c", "efe6d0", "3a5a9a")[k * 3 % 5], bevel=1.4)
        for k in range(11): box(p, -48 + k * 9.6, 5, 8, 4, 19, OAK_L, bevel=.6); disc(p, -48 + k * 9.6, 5.6, .9, 20, BRASS, bevel=.3)

    @P("bunk_cage")
    def bunk_cage(p):
        p.box(31, 62, 3, "3a342c", bevel=.6); box(p, 0, 2, 20, 50, 7, "6c6a5c", r=1.5, bevel=1.6); box(p, 0, -18, 16, 9, 10, "b8b2a0", r=3, bevel=2); box(p, 0, 12, 20, 28, 8.6, "4c5448", r=1.5, bevel=1)
        for k in range(8): p.line(-15, -29 + k * 8.3, 15, -29 + k * 8.3, .8, 26, "8d939c", over=True, bevel=.2, power=.6)
        for s in (-1, 1): p.line(15 * s, -30, 15 * s, 30, 1.6, 27, OAK_L, over=True, bevel=.5)
        for s in (-1, 1): p.line(-15, 30 * s, 15, 30 * s, 1.6, 27, OAK_L, over=True, bevel=.5)

    @P("lathe")
    def lathe(p):
        p.box(87, 18, 10, "3a4a44", r=1, bevel=1.4, metal=.3); box(p, -32, 0, 20, 22, 20, "4a5e56", r=2, bevel=2, metal=.3); p.line(-22, 0, 30, 0, 5, 18, "c4ccd4", over=True, bevel=1.6, metal=.8)
        box(p, 34, 0, 12, 16, 17, "4a5e56", r=1.5, bevel=1.6, metal=.3); box(p, 4, 4, 14, 15, 19, STEEL, r=1, bevel=1.2, metal=.6); disc(p, -32, 11, 4, 22, STEEL, bevel=1, metal=.6); disc(p, 11, 10, 3.4, 21, STEEL, bevel=1, metal=.6)
        for x, y in ((18, -9), (24, 8), (-8, 8)): p.line(x, y, x + 4, y - 2, 1.2, 11, "d8dce0", over=True, bevel=.3, metal=.8)

    @P("vat")
    def vat(p):
        p.disc(25, 18, OAK, bevel=2); p.ring(24.4, 1.8, 19, STEEL, over=True, bevel=.5, metal=.6); p.disc(21.4, 12, "4a5a3a", over=True, bevel=1); disc(p, -6, -5, 7, 12.6, "66784c", bevel=1.4); disc(p, 7, 7, 4, 12.6, "5c6c44", bevel=1.2)

    @P("pump")
    def pump(p): p.box(19, 16, 24, RED, r=3, bevel=2.4); disc(p, 0, 0, 5.6, 32, "e8eef0", bevel=2.6); p.line(8, 2, 10, 9, 2, 14, BLACK, over=True, bevel=.6)

    @P("doll_shelf")
    def doll_shelf(p):
        p.box(107, 15, 16, OAK_L, bevel=1.2)
        for k in range(11):
            x = -48 + k * 9.6
            box(p, x, 2.6, 6.4, 7, 20, ("b8586a", "5a7aa8", "c8a84a", "6a9a78")[k % 4], r=2, bevel=1.4); disc(p, x, -2.4, 3, 23, "f0d8c0", bevel=1.4); disc(p, x, -4, 2.8, 24, ("4a2c18", "c89a48", "2a2024")[k % 3], ry=1.8, bevel=.8)
            for s in (-1, 1): disc(p, x + s, -1.8, .6, 25, BLACK, bevel=.1, power=2)

    @P("crystal_table")
    def crystal_table(p):
        p.disc(18.4, 11, "5a2a6a", bevel=2.2)
        for k in range(16): disc(p, 17 * math.cos(k * math.pi / 8), 17 * math.sin(k * math.pi / 8), 1.6, 12, BRASS, bevel=.5)
        disc(p, 0, 0, 6, 12.6, "3a1a4a", bevel=1); disc(p, 0, 0, 4.8, 18, "bfe0ea", bevel=3.4, light=.9)
        for k in range(3): box(p, -8 + k * 5, 10, 4, 5.4, 12.6, CREAM, turn=-12 + 12 * k, bevel=.2)

    @P("bird_cages")
    def bird_cages(p):
        p.box(93, 16, 8, OAK_D, bevel=1)
        for k in range(5):
            x = -37 + k * 18.5
            box(p, x, 0, 14, 13, 12, "c8b078", r=3, bevel=.8); disc(p, x - 2, 1, 2.4, 16, "f0c83a", bevel=1.2); disc(p, x + 3, -2, 2, 16, ("f0c83a", "7aa84a", "e88a3a")[k % 3], bevel=1)
            for s in range(-2, 3): p.line(x + s * 3, -6.4, x + s * 3, 6.4, .7, 22, BRASS, over=True, bevel=.2, power=.7)
            p.ring(7, .9, 21, BRASS) if k < 0 else None

    @P("chess_table")
    def chess_table(p):
        for s in (-1, 1): box(p, 18.6 * s, 0, 8, 9, 6, "8c3a2c", r=2, bevel=1.4); box(p, 22 * s, 0, 2.4, 10, 10, "5c2418", bevel=.8)
        p.disc(14, 11, "d8d2c4", bevel=1.6, over=True)
        for i in range(6):
            for j in range(6): box(p, -7.5 + i * 3, -7.5 + j * 3, 3, 3, 11.8, "3a2a20" if (i + j) % 2 else "e0cc9c", bevel=.05)
        for x, y, c in ((-6, -6, BLACK), (-3, -6, BLACK), (3, -3, BLACK), (6, 6, CREAM), (0, 6, CREAM), (-3, 3, CREAM), (6, 0, BLACK)): disc(p, x, y, 1.1, 15, c, bevel=.5, power=1.6)

    @P("school_desk")
    def school_desk(p): box(p, 0, 8, 28, 7, 7, OAK, r=1, bevel=1); box(p, 0, -4, 30, 14, 12, OAK_L, r=1, bevel=1.2); box(p, -4, -3, 9, 7, 12.6, CREAM, turn=6, bevel=.2); disc(p, 11, -8, 1.6, 13, "20284a", bevel=.5)

    @P("judge_bench")
    def judge_bench(p):
        p.box(126, 30, 18, OAK_D, r=1, bevel=2); box(p, 0, 4, 116, 16, 22, OAK, r=1, bevel=1.6)
        for k in (-40, -14, 14, 40): box(p, k, 12.6, 20, 4, 19, "5c3620", bevel=.8)
        box(p, -12, 2, 16, 10, 23, CREAM, turn=-5, bevel=.2); p.line(16, 3, 24, 0, 2.4, 25, "6a3a1e", over=True, bevel=.8); box(p, 15, 3.4, 4, 7, 26, "6a3a1e", turn=-20, bevel=1); disc(p, 40, 3, 3, 25, "9db7c4", bevel=1.4)

    @P("cell_bars")
    def cell_bars(p):
        p.line(-43, 0, 43, 0, 2.4, 10, "3a3e46", bevel=.8, metal=.4)
        for k in range(15): disc(p, -42 + k * 6, 0, 1.8, 30, "6a707a", bevel=.8, metal=.6)

    @P("bank_counter")
    def bank_counter(p):
        p.box(147, 20, 16, "5a3420", r=1, bevel=1.6); box(p, 0, 4, 143, 9, 18, "d8d4c8", bevel=.8)
        p.line(-71, -2, 71, -2, 1.8, 26, BRASS, over=True, bevel=.6, metal=.6)
        for k in range(29): disc(p, -70 + k * 5, -2, 1, 27, BRASS, bevel=.4, metal=.6)
        for x in (-48, 0, 48): box(p, x, 3, 14, 5, 19, "3a2418", bevel=.4)

    @P("vault_door")
    def vault_door(p):
        p.box(51, 12, 24, "4a5058", r=1, bevel=1.4, metal=.5); box(p, 3, 4, 34, 10, 26, "a4acb4", turn=-9, r=2, bevel=2, metal=.7); disc(p, 3, 6, 5, 30, BRASS, bevel=1.2, metal=.7)
        for a in range(4): p.line(3, 6, 3 + 8 * math.cos(a * math.pi / 2 + .4), 6 + 8 * math.sin(a * math.pi / 2 + .4) * .6, 1.6, 31, BRASS, over=True, bevel=.5, metal=.7)

    @P("soup_range")
    def soup_range(p):
        p.box(77, 24, 14, "24262c", r=1.5, bevel=1.6, metal=.4)
        for k, c in ((-25, "a8622c"), (0, "8a6a34"), (25, "b0522c")): disc(p, k, 1, 10.4, 24, "9aa2aa", bevel=1.6, metal=.6); disc(p, k, 1, 8, 20, c, bevel=1)
        p.line(26, 0, 35, -7, 1.6, 27, OAK_L, over=True, bevel=.5)

    @P("dice_table")
    def dice_table(p):
        p.box(107, 51, 16, OAK_D, r=16, bevel=2.4); box(p, 0, 0, 96, 40, 11, "1f6b48", r=12, bevel=1)
        for y in (-12, 12): p.line(-36, y, 36, y, 1, 11.4, CREAM, over=True, bevel=.1)
        for x in (-12, 12): p.line(x, -12, x, 12, 1, 11.4, CREAM, over=True, bevel=.1)
        for x, y in ((30, 3), (35, -4)): box(p, x, y, 4, 4, 14, "c8322a", turn=20, bevel=.6)
        for k in range(6): disc(p, -34 + (k % 3) * 4, -4 + (k // 3) * 5, 1.9, 13, (RED, "2f4fa0", CREAM)[k % 3], bevel=.5)

    @P("cradle")
    def cradle(p): p.box(21, 29, 9, OAK_L, r=3, bevel=1.6); box(p, 0, 2, 16, 20, 11, "a8c0c8", r=3, bevel=2); box(p, 0, -9, 13, 7, 11, CREAM, r=3, bevel=2); disc(p, 0, -8, 3.4, 13, "e8b898", bevel=1.6)

    @P("flowers")
    def flowers(p):
        for x, y, r in ((-8, 2, 7), (7, 3, 8), (0, -4, 8)): disc(p, x, y, r, 10, "35603c", bevel=3)
        for x, y in ((-10, 0), (-5, 5), (-3, -6), (2, 1), (5, -7), (9, 4), (12, -1), (-12, 5), (4, 8)): disc(p, x, y, 2.7, 16, CREAM, bevel=1.2); disc(p, x, y, .9, 17, "e0b64a", bevel=.3)

    @P("brass_bed")
    def brass_bed(p):
        p.box(41, 62, 8, "5a2030", r=2, bevel=1.4); box(p, 0, 8, 38, 44, 11, "a83a52", r=3, bevel=2.4); box(p, -9, -20, 16, 11, 13, CREAM, r=3, bevel=2.4); box(p, 9, -20, 16, 11, 13, CREAM, r=3, bevel=2.4); box(p, 0, -9, 38, 6, 12.5, "e6c0c8", bevel=1)
        for y in (-31, 31): p.line(-21, y, 21, y, 2.2, 20, BRASS, over=True, bevel=.8, metal=.6); disc(p, -21, y, 2.4, 23, BRASS, bevel=1, metal=.6); disc(p, 21, y, 2.4, 23, BRASS, bevel=1, metal=.6)

    @P("hand_press")
    def hand_press(p):
        p.box(56, 34, 12, "2e3238", r=2, bevel=1.8, metal=.4); box(p, -8, 0, 32, 26, 16, STEEL, r=1, bevel=1.2, metal=.6); box(p, -8, 1, 24, 17, 17, "8aa878", bevel=.2)
        for i in range(3):
            for j in range(2): box(p, -15 + i * 7.4, -3 + j * 8, 6, 5, 17.4, "5c7a50", bevel=.1)
        disc(p, 19, 0, 8, 22, "4a5058", bevel=1.6, metal=.5); p.line(19, 0, 24, 17, 2.4, 26, OAK_L, over=True, bevel=.8)

    @P("clocks")
    def clocks(p):
        p.box(107, 11, 10, OAK_D, bevel=1)
        for k in range(8):
            x, r = -47 + k * 13.4, 4.4 + (k * 3 % 3) * .5
            disc(p, x, 0, r, 14, (OAK_L, BRASS, RED)[k % 3], bevel=.8); disc(p, x, 0, r - 1.2, 14.6, CREAM, bevel=.2); a = k * 1.9
            p.line(x, 0, x + 2.6 * math.cos(a), 2.6 * math.sin(a), .9, 15, BLACK, over=True, bevel=.1, power=2)

    @P("bar_low")
    def bar_low(p):
        for x in (-46, 0, 46): disc(p, x, 0, 9.6, 10, OAK, bevel=2)
        box(p, 0, 0, 117, 15, 14, OAK_L, bevel=1); p.line(-58, 0, 58, 0, .8, 14.3, OAK_D, over=True, bevel=.1)
        for x in (-38, -14, 9, 33): disc(p, x, 2, 2, 17, "9db7c4", bevel=.8)
        disc(p, 20, -2, 2.4, 20, "3f7a5a", bevel=1)

    @P("produce_crates")
    def produce_crates(p):
        for k, (c, d) in enumerate((("7aa84a", "94c060"), ("e08a2c", "f0a848"), ("b8a070", "d8c498"))):
            x = -22.4 + k * 22.4
            box(p, x, 0, 21, 26, 8, OAK_L, bevel=1); box(p, x, 0, 17, 22, 7, OAK_D, bevel=.4)
            for i in range(3):
                for j in range(4): disc(p, x - 5.6 + i * 5.6, -7.6 + j * 5.2, 2.9, 11, c if (i + j) % 2 else d, bevel=1.4)

    @P("gear_bench")
    def gear_bench(p):
        p.box(89, 23, 12, OAK, bevel=1.4)
        for x, y, r in ((-32, -2, 7), (-19, 4, 4.6), (20, -3, 5.6)):
            for a in range(10): disc(p, x + r * math.cos(a * .628), y + r * math.sin(a * .628), 1.4, 14, STEEL, bevel=.4, metal=.6)
            disc(p, x, y, r, 14, STEEL, bevel=1, metal=.6); disc(p, x, y, r * .35, 15, BLACK, bevel=.4)
        box(p, 36, 3, 10, 10, 18, "3a4a5a", r=1, bevel=1.4, metal=.4)
        for k in range(3): p.line(-4, -6 + k * 5, 8, -5 + k * 5, 1.5, 13.4, "c4ccd4", over=True, bevel=.4, metal=.7)

    @P("card_index")
    def card_index(p):
        p.box(67, 17, 20, OAK, bevel=1.4)
        for k in range(8): box(p, -29 + k * 8.3, 3, 7, 8, 21, OAK_L, bevel=.7); box(p, -29 + k * 8.3, 3, 4, 2, 22, CREAM, bevel=.1); disc(p, -29 + k * 8.3, 5.6, .9, 22.5, BRASS, bevel=.3)

    @P("lectern")
    def lectern(p): p.box(24, 17, 18, OAK_D, r=1, bevel=1.6); box(p, -2, 0, 14, 10, 20, CREAM, bevel=.3); disc(p, 8.6, -3, 2.4, 22, "9db7c4", bevel=1)

    @P("chaise")
    def chaise(p): p.box(56, 22, 8, "4a1a3a", r=8, bevel=2); box(p, 4, 1, 44, 14, 10, "7a2c5c", r=5, bevel=2.4); box(p, -21, 0, 11, 19, 15, "5c2046", r=5, bevel=2.6); disc(p, -14, 2, 4.6, 14, "d8b04a", bevel=2)

    @P("chandelier", ground=False, outline=False)
    def chandelier(p):
        for k in range(8): disc(p, 22 * math.cos(k * math.pi / 4), 22 * math.sin(k * math.pi / 4), 2.4, 40, "ffe2a0", bevel=.6, light=.97)
        p.ring(22, 1.4, 38, BRASS, bevel=.5, metal=.6); p.ring(10, 1.2, 39, BRASS, bevel=.5, metal=.6); disc(p, 0, 0, 3.4, 42, BRASS, bevel=1.4, metal=.6)

    @P("fan_rail")
    def fan_rail(p): p.line(-47, 0, 47, 0, 2, 14, BRASS, bevel=.8, metal=.6); [disc(p, x, 0, 2.8, 16, BRASS, bevel=1, metal=.6) for x in (-47, 0, 47)]


def main():
    from u006_pieces import RES
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for name, (w, h, note) in SIZES.items():
        specs["interiors/" + name] = {"kind": "sprite", "template_size": [w * 2.0, h * 2.0], "display_size": [float(w), float(h)], "notes": "U011: " + note}
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    print("python Tools/art/pixel_props.py " + " ".join(SIZES))


if __name__ == "__main__": main()
