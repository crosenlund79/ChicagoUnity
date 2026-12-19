"""U010: the freight trucks that work the harbor and the yard engine, so what carries the cargo looks like it.

The truck is the dump truck's front end (the same hand drew it) with a stake body painted here: planks, stakes, canvas
laced over the load and crates showing at the tail. The same size as the dump truck, so it drives as the trucks did.
The engine is modelled like the other pixel pieces (pixel_props.py) and stands with the painted boxcars.

    python Tools/art/u010_pieces.py                 # the painted truck bodies, and the sizes in Data/specs.json
    python Tools/art/pixel_props.py yard_engine     # the engine
    python Tools/art/hybrid_cars.py freight_truck   # the truck's small hard parts, every size and direction
"""
import json, os, sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

BLACK, IRON, IRON_L, STEEL, COAL, RED, BRASS = "22242a", "2c2f36", "565c68", "8d939c", "26262c", "a8322a", "c9a04a"


def register(piece):
    @piece("props/yard_engine", ground=False)
    def yard_engine(p):
        """A switch engine and its tender from above, nose to the right: 250 by 46."""
        # the tender: a black box of coal, the water hatch behind
        with p.at(-80, 0):
            p.box(80, 40, 16, BLACK, r=2, bevel=2); p.box(48, 30, 14, COAL, r=2, over=True, bevel=2)
        for k, (x, y) in enumerate(((-72, -6), (-60, 5), (-84, 7), (-66, -10), (-88, -5), (-78, 0), (-62, -2), (-92, 4))):
            with p.at(x + 6, y): p.disc(5.2, 17 + k % 3, "33333a" if k % 2 else COAL, over=True, bevel=2.4)
        with p.at(-110, 0): p.disc(6, 18, IRON_L, over=True, bevel=1.2)
        p.line(-40, 0, -30, 0, 6, 10, IRON, bevel=1)
        # the running boards, the rods and wheels showing beneath them
        with p.at(48, 0): p.box(134, 42, 9, IRON, r=2, bevel=1.4)
        for s in (-1, 1):
            for x in (10, 38, 66):
                with p.at(x, s * 20.5): p.box(19, 3.6, 8, "17171b", r=1, over=True, bevel=.8)
            p.line(6, s * 21.6, 84, s * 21.6, 1.6, 11, STEEL, over=True, bevel=.6)
            with p.at(98, s * 17): p.box(22, 9, 13, BLACK, r=1.5, over=True, bevel=1.6)     # the cylinders
        # the boiler: a long dark barrel with its bands, the dome, the bell, the stack
        with p.at(56, 0): p.box(106, 25, 25, "2e323a", r=4, over=True, bevel=10)
        for x in (18, 38, 58, 78): p.line(x, -12, x, 12, 1.3, 26, IRON_L, over=True, bevel=.5)
        with p.at(30, 0): p.disc(7, 31, BLACK, over=True, bevel=3)
        with p.at(50, 0): p.disc(3.2, 31, BRASS, over=True, bevel=1.4)
        with p.at(68, 0): p.disc(6, 30, BLACK, over=True, bevel=3)
        with p.at(92, 0): p.disc(8, 36, BLACK, over=True, bevel=1.4); p.disc(5, 33, "0e0e11", over=True, bevel=.5)
        with p.at(110, 0): p.disc(4, 27, "ffe2a0", over=True, light=.95, bevel=1)               # the headlamp
        # the cab, its roof in the line's red
        with p.at(-12, 0): p.box(38, 42, 30, "6a2620", r=2, over=True, bevel=2.2); p.box(16, 14, 31, IRON, r=1, over=True, bevel=.8)
        with p.at(117, 0): p.box(5, 40, 9, RED, r=1, over=True, bevel=1)                         # the buffer beam
        for x in (-122, 122): p.line(x - 2, 0, x + 2, 0, 5, 9, IRON_L, over=True, bevel=.8)


def body(paint):
    import numpy as np
    from PIL import Image
    from u006_pieces import Piece
    from u008_pieces import TYRE, letter, load, recolour
    p = Piece("deck", 67, 44, "", 1010 + paint)
    oak, dark = ((146, 110, 70), (98, 72, 46)) if paint == 0 else ((120, 98, 74), (80, 64, 48))
    canvas = (126, 126, 98) if paint == 0 else (150, 140, 114)
    for y in (.4, 37.6): p.box(17, y, 35, y + 6, TYRE, r=1.6, light=.05)
    p.box(1, 4.6, 66, 39.4, oak, r=.8)
    for y in np.arange(8, 38, 3.2): p.line([(1.6, y), (65, y)], dark, .35)
    # the tail: crates between the stakes, under no cover
    for x, y, w, h, c in ((3.5, 7, 10.5, 9.5, (176, 132, 80)), (4.5, 17.4, 9.5, 9, (160, 116, 68)), (3.5, 27.4, 10.5, 9.4, (184, 142, 92))):
        p.box(x, y, x + w, y + h, c, r=.4)
        p.line([(x + .8, y + .8), (x + w - .8, y + h - .8)], (110, 78, 46), .7)
        p.line([(x + .8, y + h - .8), (x + w - .8, y + .8)], (110, 78, 46), .7)
    # the canvas over the rest, on its hoops, laced down the sides
    p.box(16.5, 5.6, 63.5, 38.4, canvas, r=2.4, light=.3)
    for x in (26, 35.5, 45, 54.5):
        p.line([(x, 6.4), (x, 37.6)], tuple(int(c * .78) for c in canvas), 1.0)
        p.line([(x + 1, 6.6), (x + 1, 37.4)], tuple(min(255, int(c * 1.16)) for c in canvas), .6)
    for x in np.arange(19, 63, 4.4):
        for y in (6.6, 37.4): p.dot(x, y, .5, (62, 54, 40))
    for x in (3, 16, 29, 42, 55, 64):   # the stakes
        for y in (4.2, 38.0): p.box(x - .9, y, x + .9, y + 1.8, dark, r=.2)
    p.dot(1.4, 6.8, 1.05, (200, 40, 30)); p.dot(1.4, 37.2, 1.05, (200, 40, 30))
    back = p.done(shadow=.42).resize((168, 110), Image.LANCZOS)
    cab = load("cars/dump_truck").crop((166, 0, 280, 110))
    # BRENNAN painted over from the roof above and below it
    px = np.asarray(cab).astype(float); top, low = px[44:47, 4:44].mean(0), px[63:66, 4:44].mean(0)
    for y in range(48, 62): px[y, 4:44] = top + (low - top) * (y - 47) / 15
    cab = Image.fromarray(px.astype("uint8"))
    cab = recolour(cab, (0, 0, 114, 110), *((.015, 1.15, 1.35) if paint == 0 else (.6, .75, 1.35)))
    # the lettering is the line's own: the second truck belongs to nobody in particular
    if paint == 0: cab = letter(cab, "UNION", (23, 55), (232, 214, 170), 7)
    im = Image.new("RGBA", (280, 110), (0, 0, 0, 0))
    im.alpha_composite(back, (0, 0)); im.alpha_composite(cab, (166, 0))
    return im


def main():
    from u006_pieces import RES
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for k, name in enumerate(("cars/freight_truck", "cars/freight_truck_b")):
        body(k).save(os.path.join(RES, "Art", name + ".png"), optimize=True)
        specs[name] = {"kind": "sprite", "template_size": [280.0, 110.0], "display_size": [112.0, 44.0], "notes": "U010: a harbor freight truck from above, nose right: a stake body under canvas, crates at the tail."}
    specs["props/yard_engine"] = {"kind": "sprite", "template_size": [500.0, 92.0], "display_size": [250.0, 46.0], "notes": "U010: the yard's switch engine and tender from above, nose right."}
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    path = os.path.join(RES, "Data", "vehicles.json")
    cars = json.loads(open(path, encoding="utf-8").read())
    t = json.loads(json.dumps(cars["dump_truck"]))
    t["id"] = "freight_truck"; t["paints"] = ["cars/freight_truck", "cars/freight_truck_b"]; t["params"]["display_name"] = "Freight Truck"
    cars["freight_truck"] = t
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(cars, separators=(",", ":")))


if __name__ == "__main__": main()
