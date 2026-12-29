"""U015: what stands on a lot between one house and the next, and a few things in back rooms.

    python Tools/art/u015_pieces.py            # sizes in Data/specs.json; boarded fronts, bare brickwork, open joists
    python Tools/art/pixel_props.py rubble ... (this script prints the line)
    python Tools/art/u015_pieces.py copies     # afterwards: the old look's copies of the pieces
"""
import json, math, os, random, sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

SIZES = {
    "props/rubble": (112, 82, "A house's worth of broken brick, plaster and lath."), "props/rubble_small": (58, 46, "A smaller heap of the same."),
    "props/brick_stack": (46, 32, "New brick, stacked and strapped."), "props/sand_pile": (62, 52, "Building sand, a shovel in it."),
    "props/cement_mixer": (56, 42, "A petrol cement mixer, its drum at the left."), "props/cement_form": (80, 48, "A footing: plank forms, wet concrete."),
    "props/cement_form_body": (80, 48, "The same footing, and what the concrete hasn't covered yet."), "props/scaffold": (124, 24, "Scaffold poles and planks along a wall (wall at the top)."),
    "props/steel_beams": (104, 28, "I-beams on blocks."), "props/wheelbarrow": (38, 20, "A wheelbarrow, half full."), "props/brazier": (20, 20, "A watchman's brazier."),
    "props/shroud": (64, 26, "Something long, rolled in a tarpaulin and tied."), "interiors/ropes": (26, 16, "Turns of rope, over whoever is in the chair."),
    "interiors/finger": (20, 16, "On the floorboards."), "interiors/cutter_table": (40, 28, "A small table: bolt cutters, a towel, a receipt book."),
}
BRICK, BRICK_D, BRICK_L, PLASTER, OAK, OAK_D, OAK_L = "8a4434", "5c2c24", "a65a44", "b4aa98", "8d5834", "5a3a22", "b08458"
WET, WET_L, IRON, IRON_L, SAND, STEEL, ROPE, TARP, RUST = "7c7c7a", "8e8e8a", "2c2f36", "565c68", "c0995c", "8d939c", "bfa878", "4f5e4c", "7a3a28"


def register(piece):
    def heap(p, rx, ry, seed, n):
        rng = random.Random(seed)
        p.disc(rx, 12, "5a4a42", ry=ry, bevel=ry * .8)
        for k in range(n):
            a, d = rng.uniform(0, math.tau), math.sqrt(rng.random())
            x, y, z = rx * .92 * d * math.cos(a), ry * .92 * d * math.sin(a), 15 - 11 * d * d
            with p.at(x, y, rng.uniform(0, 180)):
                c = rng.choice([BRICK, BRICK, BRICK_D, BRICK_L, PLASTER, "6e625a"])
                p.box(rng.uniform(4, 7), rng.uniform(2.6, 4), z + 2, c, over=True, bevel=.7)
        for k in range(max(2, n // 16)):
            x, y, a = rng.uniform(-rx * .6, rx * .6), rng.uniform(-ry * .6, ry * .6), rng.uniform(0, math.pi)
            l = rng.uniform(rx * .25, rx * .5)
            p.line(x - l * math.cos(a), y - l * math.sin(a) * .6, x + l * math.cos(a), y + l * math.sin(a) * .6, 2.4, 19, rng.choice([OAK, OAK_D, OAK_L]), over=True, bevel=.7)

    @piece("props/rubble")
    def rubble(p): heap(p, 53, 38, 3, 110)

    @piece("props/rubble_small")
    def rubble_small(p): heap(p, 26, 20, 8, 40)

    @piece("props/brick_stack")
    def brick_stack(p):
        p.box(43, 28, 14, BRICK_D, bevel=1)
        for i in range(5):
            for j in range(4):
                with p.at(-16.8 + i * 8.4, -10 + j * 6.7): p.box(7.6, 5.8, 15 + (i * 3 + j) % 3 * .5, BRICK if (i + j) % 3 else BRICK_L, over=True, bevel=.8)
        for x in (-11, 11): p.line(x, -14, x, 14, 1.2, 17, IRON, over=True, bevel=.3)

    @piece("props/sand_pile")
    def sand_pile(p):
        p.disc(29, 13, SAND, ry=23, bevel=20)
        p.disc(12, 14, "cfa96c", ry=9, over=True, bevel=8)
        p.line(-4, -4, 19, -15, 1.7, 20, OAK, over=True, bevel=.6)
        with p.at(-7, -2, -25): p.box(9, 7, 17, STEEL, r=2, over=True, bevel=1, metal=.5)

    @piece("props/cement_mixer")
    def cement_mixer(p):
        p.box(48, 5, 6, IRON, bevel=1); p.line(-16, -17, -16, 17, 3, 7, IRON, bevel=.8); p.line(16, -13, 16, 13, 3, 7, IRON, bevel=.8)
        for y in (-17, 17):
            with p.at(-16, y): p.box(12, 4, 9, IRON_L, r=1, over=True, bevel=1)
        with p.at(-10, 0):
            p.disc(15.5, 22, "7a7468", ry=14, over=True, bevel=6, metal=.25); p.ring(14, 1.6, 20, IRON, over=True, bevel=.5)
            p.disc(8.5, 25, IRON, ry=8, over=True, bevel=1.4); p.disc(6.6, 20, WET, ry=6, over=True, bevel=1)
        with p.at(16, 0): p.box(17, 15, 16, "3f5a44", r=1, over=True, bevel=1.6); p.box(9, 9, 18, "2e4434", over=True, bevel=1)
        p.line(22, -5, 27, -9, 2, 14, RUST, over=True, bevel=.6)

    def form(p):
        p.box(77, 45, 7, OAK, bevel=1.2); p.box(68, 36, 4, WET, over=True, bevel=1)
        for x, y, r in ((-20, -8, 8), (12, 6, 10), (24, -9, 6)):
            with p.at(x, y): p.disc(r, 4.3, WET_L, ry=r * .6, over=True, bevel=.3)
        for x in (-38, 38):
            for y in (-15, 15):
                with p.at(x, y): p.box(3, 5, 9, OAK_L, over=True, bevel=.8)

    @piece("props/cement_form")
    def cement_form(p): form(p)

    @piece("props/cement_form_body")
    def cement_form_body(p):
        form(p)
        # a man on his back, a hand's breadth under: only the high places show
        c = "8a8985"
        with p.at(-22, 0): p.disc(5.6, 6.4, c, over=True, bevel=2.4)
        with p.at(-7, 0): p.box(21, 14, 6, c, r=5, over=True, bevel=3)
        p.line(-13, 8, 2, 12, 4, 5.6, c, over=True, bevel=1.6)
        p.line(4, -3.6, 25, -5.4, 5, 5.8, c, over=True, bevel=2); p.line(4, 3.6, 23, 6.4, 5, 5.8, c, over=True, bevel=2)
        with p.at(28, -6, -12): p.box(5, 7, 8, "2a2220", r=2, over=True, bevel=1.4)
        with p.at(4, 13): p.disc(2.3, 7, "b98d72", over=True, bevel=1)

    @piece("props/scaffold")
    def scaffold(p):
        for y, z in ((-5, 24), (1, 24.4), (7, 24)): p.line(-58, y, 58, y + .6, 5, z, OAK_L if y == 1 else "a0764a", over=True, bevel=.7)
        for x in (-56, -19, 19, 56): p.line(x, -10, x, 10, 1.8, 26, IRON_L, over=True, bevel=.6, metal=.4)
        with p.at(30, 1): p.box(9, 8, 28, IRON, r=2, over=True, bevel=1.2); p.box(6, 5, 27, WET, over=True, bevel=.6)

    @piece("props/steel_beams")
    def steel_beams(p):
        for x in (-34, 34): p.line(x, -12, x, 12, 5, 4, OAK_D, bevel=1)
        for y in (-8, 0, 8): p.line(-49 + y * .3, y, 49 + y * .3, y, 6, 9, RUST, over=True, bevel=.8); p.line(-49 + y * .3, y, 49 + y * .3, y, 1.6, 11, "9a4c34", over=True, bevel=.5)

    @piece("props/wheelbarrow")
    def wheelbarrow(p):
        for y in (-5, 5): p.line(-17, y, 8, y * .8, 1.8, 6, OAK, bevel=.6)
        with p.at(3, 0): p.box(20, 15, 11, IRON_L, r=3, over=True, bevel=1.6, metal=.3); p.box(14, 10, 12, WET, r=3, over=True, bevel=2)
        with p.at(16, 0): p.box(6, 3, 7, IRON, r=1, over=True, bevel=.8)

    @piece("props/brazier")
    def brazier(p):
        p.disc(8.4, 12, IRON, bevel=1.4); p.disc(6.6, 10, "5a2014", over=True, bevel=.8)
        for k in range(9):
            a = k * 2.4
            with p.at(4.2 * math.cos(a) * (k % 3) / 2, 4.2 * math.sin(a) * (k % 3) / 2): p.disc(1.7, 12, "ff9a40" if k % 2 else "e0561c", over=True, bevel=.6, light=.95)

    @piece("props/shroud")
    def shroud(p):
        p.box(58, 17, 10, TARP, r=8, bevel=6)
        with p.at(-19, 0): p.disc(8, 13, "566653", ry=7.4, over=True, bevel=5)
        with p.at(4, 0): p.box(26, 13, 13, "566653", r=6, over=True, bevel=5)
        for x in (-10, 6, 20): p.line(x, -9, x + 1, 9, 1.5, 14.5, ROPE, over=True, bevel=.6)

    @piece("interiors/ropes", ground=False)
    def ropes(p):
        for y in (-4, 0, 4): p.line(-10, y - .8, 10, y + .8, 1.8, 30 + y * .1, ROPE, bevel=.7)

    @piece("interiors/finger")
    def finger(p):
        p.disc(6.4, .6, "4c0f12", ry=4.6, bevel=.2)
        with p.at(6, 4): p.disc(1.6, .6, "4c0f12", bevel=.1)
        p.line(-2.4, -.6, 2.6, .8, 2.4, 2.2, "c79a7e", over=True, bevel=1); p.line(-2.8, -.7, -2.2, -.5, 2.4, 2.3, "7a1a1c", over=True, bevel=.6)

    @piece("interiors/cutter_table")
    def cutter_table(p):
        p.box(37, 25, 14, OAK_D, r=1, bevel=1.4)
        p.line(-12, 6, 2, -1, 1.8, 16, "8e1f28", over=True, bevel=.6); p.line(-13, 1, 2, -2, 1.8, 16, "8e1f28", over=True, bevel=.6); p.line(2, -1.5, 9, -5, 3, 16.6, STEEL, over=True, bevel=.8, metal=.6)
        with p.at(10, 6): p.box(11, 8, 15, "d8d2c4", r=1, over=True, bevel=.6); p.disc(2.4, 15.3, "7a1a1c", over=True, bevel=.1)
        with p.at(-9, -7): p.box(9, 6, 15.4, "2c4636", over=True, bevel=.5)


# -------------------------------------------------------------- whole fronts, 256 x 192: upper floors above, the street's below

FRONTS = {   # windows and doors, as they are painted
    "greystone": [(26, 22, 56, 76), (78, 22, 108, 76), (149, 22, 180, 76), (202, 22, 231, 76), (26, 115, 56, 168), (78, 115, 108, 168), (202, 115, 231, 168), (150, 121, 182, 182)],
    "brick_red": [(24, 21, 60, 77), (111, 21, 147, 77), (198, 21, 233, 77), (26, 116, 62, 169), (196, 116, 231, 169), (111, 122, 148, 182)],
    "warehouse": [(21, 19, 115, 73), (149, 19, 244, 73), (150, 117, 244, 154), (18, 109, 116, 186), (175, 155, 207, 189)],
    "townhouse": [(30, 24, 59, 78), (95, 24, 124, 78), (159, 24, 187, 78), (222, 24, 251, 78), (30, 114, 93, 168), (196, 114, 227, 168), (130, 117, 164, 182)],
    "rear": [],
}


def fronts():
    from PIL import Image, ImageDraw, ImageEnhance
    from u006_pieces import RES
    art = os.path.join(RES, "Art")
    rng = random.Random(15)

    def planks(d, x0, y0, x1, y1):
        d.rectangle((x0, y0, x1 - 1, y1 - 1), fill=(18, 16, 18, 255))
        y = y0 + 2
        while y < y1 - 3:
            h, tilt, t = rng.randint(7, 10), rng.randint(-2, 2), rng.randint(-14, 14)
            c = (112 + t, 84 + t, 56 + t, 255)
            d.polygon([(x0 - 3, y), (x1 + 2, y + tilt), (x1 + 2, y + tilt + h), (x0 - 3, y + h)], fill=c, outline=(44, 30, 20, 255))
            for x in (x0 + 1, x1 - 3): d.rectangle((x, y + h // 2, x + 1, y + h // 2 + 1), fill=(30, 24, 22, 255))
            y += h + rng.randint(1, 4)

    for name, holes in FRONTS.items():
        im = Image.open(f"{art}/facades/{name}.png").convert("RGBA")
        lit = f"{art}/facades/{name}_lit.png"
        if not holes and os.path.exists(lit):   # the back: board what can light up, which is most of it
            a = Image.open(lit).convert("RGBA").split()[3]
            px, seen = a.load(), set()
            for y in range(0, a.height, 3):
                for x in range(0, a.width, 3):
                    if px[x, y] > 200 and not any(x0 - 4 <= x <= x1 + 4 and y0 - 4 <= y <= y1 + 4 for x0, y0, x1, y1 in seen):
                        x1 = x
                        while x1 + 1 < a.width and px[x1 + 1, y] > 150: x1 += 1
                        y1 = y
                        while y1 + 1 < a.height and px[x, y1 + 1] > 150: y1 += 1
                        if x1 - x > 8 and y1 - y > 8: seen.add((x, y, x1, y1))
            holes = list(seen)
        im = ImageEnhance.Color(ImageEnhance.Brightness(im).enhance(.78)).enhance(.7)
        d = ImageDraw.Draw(im, "RGBA")
        for h in holes: planks(d, *h)
        for _ in range(26):   # soot and streaks
            x, y = rng.randint(0, 250), rng.choice([rng.randint(4, 60), rng.randint(98, 150)])
            d.rectangle((x, y, x + rng.randint(1, 3), y + rng.randint(10, 30)), fill=(20, 18, 20, 38))
        if name != "rear": d.rectangle((66, 126, 77, 141), fill=(206, 198, 176, 255)); [d.line((68, y, 75, y), fill=(60, 50, 46, 255)) for y in (129, 132, 135, 138)]
        im.save(f"{art}/facades/{name}_boarded.png", optimize=True)

    # new brick with nothing in the openings yet
    im = Image.new("RGBA", (256, 192), (70, 46, 40, 255)); d = ImageDraw.Draw(im)
    for r in range(32):
        for c in range(-1, 17):
            x, t = c * 16 + (8 if r % 2 else 0), rng.randint(-12, 12)
            d.rectangle((x, r * 6, x + 14, r * 6 + 4), fill=(148 + t, 78 + t // 2, 60 + t // 2, 255))
    for top in (0, 96):
        for x in (24, 108, 196):
            d.rectangle((x - 4, top + 16, x + 40, top + 22), fill=(150, 146, 136, 255)); d.rectangle((x, top + 22, x + 36, top + 78), fill=(20, 18, 24, 255))
            d.line((x + 18, top + 22, x + 18, top + 78), fill=(112, 84, 56, 255), width=2); d.rectangle((x - 2, top + 78, x + 38, top + 82), fill=(150, 146, 136, 255))
    im.save(f"{art}/facades/unfinished.png", optimize=True)

    im = Image.new("RGB", (256, 256), (26, 22, 24)); d = ImageDraw.Draw(im)   # open joists, some boards down
    for y in range(0, 256, 16): d.rectangle((0, y, 255, y + 4), fill=(150, 112, 70)); d.line((0, y, 255, y), fill=(188, 146, 96)); d.line((0, y + 5, 255, y + 5), fill=(12, 10, 12))
    for x in (20, 30, 40, 150, 160, 206): d.rectangle((x, 0, x + 8, 255), fill=(140 + x % 17, 104 + x % 13, 66)); d.line((x + 9, 0, x + 9, 255), fill=(40, 28, 20))
    im.save(f"{art}/roofs/joists.png", optimize=True)


def main():
    from u006_pieces import RES
    from PIL import Image
    if sys.argv[1:] == ["copies"]:
        for k in SIZES:
            im = Image.open(f"{RES}/Art/px/{k}.png"); im.resize((im.width * 2, im.height * 2), 0).save(f"{RES}/Art/{k}.png", optimize=True)
        return
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for name, (w, h, note) in SIZES.items():
        specs[name] = {"kind": "sprite", "template_size": [w * 2.0, h * 2.0], "display_size": [float(w), float(h)], "notes": "U015: " + note}
    for name in [f + "_boarded" for f in FRONTS] + ["unfinished"]: specs["facades/" + name] = {"kind": "facade", "template_size": [256.0, 192.0], "notes": "U015: a house closed up, or not finished."}
    specs["roofs/joists"] = {"kind": "tile", "template_size": [256.0, 256.0], "tile_world_size": 256.0, "notes": "U015: a floor of a new building before its boards."}
    fronts()
    signs = {"pruitt_arms": "THE PRUITT ARMS", "halloran_billiards": "BILLIARDS", "foundry_garage": "GARAGE", "canal_cold": "COLD STORAGE", "oak_apartments": "APARTMENTS", "pruitt_motors": "PRUITT ST MOTORS"}
    import u006_pieces as u
    for k, t in signs.items():
        w = int(min(190, 20 + len(t) * 14)); im = u.sign(t, w, 30, min(20, (w - 14) / len(t) / .66)); im.save(f"{RES}/Art/signs/{k}.png", optimize=True)
        specs["signs/" + k] = dict(kind="sprite", template_size=[float(im.width), float(im.height)], display_size=[float(w), 30.0], notes="U015: painted roof lettering of a new building.")
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    print(" ".join(SIZES))


if __name__ == "__main__": main()
