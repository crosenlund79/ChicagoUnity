"""U004: more faces in the crowd from the baked figures we have.

The character baker (the Godot project's tools/character_baker) cannot run on this machine (Godot is cloud-only), so new
variants are made from the existing baked sheets: cloth is re-tinted toward a new colour with its light and shade kept;
skin, white shirts, shadows and the transparent background are left alone. Every sheet of a figure is recoloured the
same way (its standing sheet, _down and _aim when it has them), so a variant looks the same lying down or aiming.

    python Tools/art/recolour_people.py            # writes Assets/Chicago/Resources/Art/people/<variant>*.png
    python Tools/art/recolour_people.py --sheet out.png   # also a contact sheet of every variant's first frame

Variants are listed in VARIANTS below: name -> (base figure, cloth colour as RGB 0-255, strength 0-1).
"""
import colorsys, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
PEOPLE = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Chicago", "Resources", "Art", "people"))

VARIANTS = {
    # crowd variety (by_look lists in appearances.json)
    "worker_a_navy": ("worker_a", (52, 64, 96), .8),
    "worker_b_brown": ("worker_b", (104, 78, 56), .75),
    "worker_c_olive": ("worker_c", (86, 92, 60), .75),
    "gent_a_brown": ("gent_a", (96, 72, 52), .8),
    "gent_b_grey": ("gent_b", (112, 112, 116), .7),
    "gent_c_navy": ("gent_c", (44, 54, 84), .8),
    "lady_a_wine": ("lady_a", (122, 42, 52), .8),
    "lady_b_teal": ("lady_b", (44, 96, 98), .75),
    "lady_c_plum": ("lady_c", (92, 58, 98), .75),
    "evening_a_emerald": ("evening_a", (36, 76, 60), .65),
    "evening_b_gold": ("evening_b", (150, 120, 60), .7),
    "clerk_b_brown": ("clerk_b", (100, 80, 60), .7),
    "hood_b_pinstripe": ("hood_b", (58, 52, 70), .7),
    # the named people who shared a figure with somebody
    "irv": ("clerk_a", (110, 92, 64), .75),          # Irv Feldman: a tobacco-brown suit
    "leon": ("clerk_a", (70, 80, 86), .75),          # Leon the dispatcher: railway grey-blue
    "pratt": ("clerk_a", (62, 72, 58), .7),          # Pratt: an olive clerk
    "moe": ("gent_c", (120, 108, 86), .75),          # Moe Brandt: a camel coat
    "frankie": ("hood_a", (36, 40, 60), .8),         # Frankie Dunn: midnight blue
    "red": ("worker_a", (122, 56, 40), .8),          # Red Gallagher: a rust-red mackinaw
    "pete": ("gent_a", (78, 96, 70), .75),           # Lucky Pete: a loud green check
}

def masks(a):
    rgb = a[..., :3] / 255.0
    alpha = a[..., 3]
    mx, mn = rgb.max(-1), rgb.min(-1)
    v = mx
    s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    # hue in [0,1)
    d = np.maximum(mx - mn, 1e-6)
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) / 6.0
    skin = (h > .01) & (h < .12) & (s > .18) & (s < .70) & (v > .38)
    shirt = (v > .78) & (s < .16)
    cloth = (alpha > 8) & ~skin & ~shirt & (v > .06)
    return cloth, v

def recolour(a, colour, strength):
    a = a.astype(np.float32)
    cloth, v = masks(a)
    lum = (a[..., 0] * .299 + a[..., 1] * .587 + a[..., 2] * .114) / 255.0
    target = np.array(colour, np.float32) / 255.0
    tl = target @ np.array([.299, .587, .114], np.float32)
    # the cloth's own shading, carried on the new colour (its brightness kept within reason)
    k = np.clip(lum / max(tl, 1e-3) * .55 + .45 * (lum / max(tl, 1e-3)) ** .8, 0, 3)[..., None]
    tinted = np.clip(target[None, None, :] * k * 255.0, 0, 255)
    out = a.copy()
    m = cloth[..., None]
    out[..., :3] = np.where(m, a[..., :3] * (1 - strength) + tinted * strength, a[..., :3])
    return out.clip(0, 255).astype(np.uint8)

def main():
    made = []
    for name, (base, colour, strength) in VARIANTS.items():
        for suffix in ("", "_down", "_aim"):
            src = os.path.join(PEOPLE, base + suffix + ".png")
            if not os.path.exists(src):
                continue
            a = np.array(Image.open(src).convert("RGBA"))
            Image.fromarray(recolour(a, colour, strength)).save(os.path.join(PEOPLE, name + suffix + ".png"), optimize=True)
        made.append((name, base))
    print(f"{len(made)} variants written to {PEOPLE}")
    if "--sheet" in sys.argv:
        out = sys.argv[sys.argv.index("--sheet") + 1]
        tiles = []
        for name, base in made:
            for n in (base, name):
                im = Image.open(os.path.join(PEOPLE, n + ".png")).convert("RGBA")
                w, h = im.size[0] // 10, im.size[1] // 16
                tiles.append(im.crop((0, h * 4, w, h * 5)).resize((w * 2, h * 2), Image.NEAREST))
        cols = 8
        w, h = tiles[0].size
        sheet = Image.new("RGBA", (w * cols, h * ((len(tiles) + cols - 1) // cols)), (70, 66, 60, 255))
        for i, t in enumerate(tiles):
            sheet.alpha_composite(t, ((i % cols) * w, (i // cols) * h))
        sheet.save(out)
        print("contact sheet", out)

if __name__ == "__main__":
    main()
