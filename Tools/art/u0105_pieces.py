"""U010.5: telephones, and the instruments of the bands that play in the speakeasies.

The figures stand or sit behind their instruments, nose to the right as every figure faces: the horns and the bass are
drawn to lie in front of the player, the drums about his stool.

    python Tools/art/u0105_pieces.py                # the sizes in Data/specs.json
    python Tools/art/pixel_props.py phone_booth wall_phone upright_bass drum_kit trumpet saxophone clarinet curtain
"""
import json, math, os, sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

SIZES = {
    "props/phone_booth": (28, 28, "U010.5: a wooden telephone booth from above, its glazed door at the bottom."),
    "interiors/wall_phone": (18, 14, "U010.5: an oak wall telephone with its bells and mouthpiece (wall at the top)."),
    "interiors/upright_bass": (52, 24, "U010.5: an upright bass from above, its neck leaning back to the left to the player's shoulder."),
    "interiors/drum_kit": (44, 48, "U010.5: a trap set: bass drum, snare, tom, a cymbal and a hi-hat; the drummer sits at the left."),
    "interiors/trumpet": (22, 10, "U010.5: a trumpet, its bell to the right."),
    "interiors/saxophone": (20, 14, "U010.5: a tenor saxophone, its bell to the right."),
    "interiors/clarinet": (20, 6, "U010.5: a clarinet, its bell to the right."),
    "interiors/curtain": (64, 12, "U010.5: a heavy red curtain on a rail (wall at the top)."),
}


def register(piece):
    BRASS, OAK, OAK_D, BLACK, RED = "d9ac4a", "7a4a2a", "4c2c18", "1b1c22", "8e1f28"

    @piece("props/phone_booth")
    def phone_booth(p):
        p.box(25, 25, 30, OAK_D, r=1.5, bevel=2)
        p.box(20, 20, 33, OAK, r=1, over=True, bevel=1.6)
        p.box(13, 13, 35, "9a6238", r=1, over=True, bevel=1.2)
        with p.at(0, 0): p.disc(3.1, 37, BRASS, over=True, bevel=1.2)
        with p.at(0, 12.4): p.box(15, 2.6, 31, "ffe2a0", over=True, light=.9, bevel=.4)      # the light behind the glass of its door
        for x in (-12.2, 12.2):
            with p.at(x, 0): p.box(1.8, 13, 31, "9db7c4", over=True, bevel=.4)

    @piece("interiors/wall_phone")
    def wall_phone(p):
        with p.at(0, -2.2): p.box(13, 7.4, 14, OAK, r=1, bevel=1.4)
        for x in (-3, 3):
            with p.at(x, -4): p.disc(1.9, 16, BRASS, over=True, bevel=.9, metal=.6)
        p.line(0, 0, 0, 3.6, 1.8, 16, BLACK, over=True, bevel=.6)
        with p.at(0, 4.6): p.disc(2, 17, BLACK, over=True, bevel=.8)
        p.line(-7.4, -2.6, -7.4, 2.6, 2.2, 15, BLACK, over=True, bevel=.7)

    @piece("interiors/upright_bass")
    def upright_bass(p):
        wood, dark = "9a4a22", "5c2912"
        with p.at(14, 0): p.disc(10.6, 14, wood, bevel=2.6)
        with p.at(1, 0): p.disc(8.2, 14, wood, bevel=2.4)
        with p.at(7.6, 0): p.box(8, 12, 14, wood, r=2, over=True, bevel=1.6)
        p.line(-24, 0, 6, 0, 2.8, 18, dark, over=True, bevel=.9)
        for s in (-1, 1): p.line(8.4, s * 4.4, 12, s * 5.4, 1.1, 15, BLACK, over=True, bevel=.2, power=1.5)
        p.line(13.4, -3.2, 13.4, 3.2, 1.4, 17, "e6c48a", over=True, bevel=.4)
        p.line(-22, -.4, 13, -.4, .8, 19, "d8d4c4", over=True, bevel=.1, power=1.4)
        with p.at(-23.6, 0): p.disc(2.2, 19, dark, over=True, bevel=.9)

    @piece("interiors/drum_kit")
    def drum_kit(p):
        with p.at(10, 0): p.box(13, 25, 15, "a8322a", r=4, bevel=2.4)
        for x in (4.4, 15.6): p.line(x, -11.6, x, 11.6, 1.4, 16, "c8ccd4", over=True, bevel=.4)
        for x, y, r, rim in ((-4, 13, 6.6, "c8ccd4"), (1, -8.6, 5.6, "a8322a")):
            with p.at(x, y): p.disc(r, 18, rim, over=True, bevel=1); p.disc(r - 1.3, 18.6, "efe6d0", over=True, bevel=.4)
        for x, y, r in ((9, -17, 6.6), (-12, -18, 4.6), (11, 17.4, 5.8)):
            with p.at(x, y): p.disc(r, 24, "d9ac4a", over=True, bevel=1.4, metal=.7); p.disc(1.2, 26, "8a6a24", over=True, bevel=.5)

    @piece("interiors/trumpet", ground=False)
    def trumpet(p):
        p.line(-9, 0, 5, 0, 2.2, 12, BRASS, bevel=.8)
        p.line(-4, 2.6, 3, 2.6, 1.6, 12, "b88a32", bevel=.6)
        p.poly([(4, -1.4), (9.6, -4), (9.6, 4), (4, 1.4)], 13, "ecc566", over=True, bevel=1)
        for x in (-2.6, -.4, 1.8):
            with p.at(x, 1): p.disc(1.1, 14, "f4e2a8", over=True, bevel=.4)

    @piece("interiors/saxophone", ground=False)
    def saxophone(p):
        p.line(-8.6, -2.6, 4, 2.4, 3.2, 12, BRASS, bevel=1.1)
        p.line(4, 2.6, 6.4, -1, 4.2, 12, BRASS, bevel=1.2)
        with p.at(6.4, -2): p.disc(3.6, 14, "ecc566", over=True, bevel=1); p.disc(1.9, 14.2, "7a5a1e", over=True, bevel=.4)
        for k in range(3):
            with p.at(-4.6 + k * 2.8, -1 + k * 1.1): p.disc(.9, 14, "f4e2a8", over=True, bevel=.3)

    @piece("interiors/clarinet", ground=False)
    def clarinet(p):
        p.line(-8.6, 0, 6.6, 0, 1.9, 12, BLACK, bevel=.7)
        with p.at(7.4, 0): p.disc(2.1, 13, "2c2d36", over=True, bevel=.8)
        for x in (-3, 0, 3): p.line(x, -.4, x + .9, -.4, .9, 13, "c8ccd4", over=True, bevel=.2, power=1.4)

    @piece("interiors/curtain")
    def curtain(p):
        p.line(-30, -3.4, 30, -3.4, 2, 20, BRASS, bevel=.8)
        for k in range(12):
            with p.at(-27.4 + k * 5, .4 + (k % 2) * .9): p.disc(3.2, 17, RED if k % 2 else "a82832", ry=3.6, over=True, bevel=2)


def main():
    from u006_pieces import RES
    path = os.path.join(RES, "Data", "specs.json")
    specs = json.loads(open(path, encoding="utf-8").read())
    for name, (w, h, note) in SIZES.items():
        specs[name] = {"kind": "sprite", "template_size": [w * 2.0, h * 2.0], "display_size": [float(w), float(h)], "notes": note}
    with open(path, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))


if __name__ == "__main__": main()
