"""U004 art comparison: the baked figures as they are, beside a pixel-art treatment of the same frames.

Not a production path - an experiment to judge the look. For Danny, a policeman, a male and a female civilian, in four
places (street, beside a car's paint, under a streetlight, an interior floor), walking and (where a sheet exists) aiming:
left the baked frame as the game draws it, right the same frame reduced to a 1/3 grid, a 20-colour palette and no
anti-aliasing, scaled back up with nearest-neighbour.

    python Tools/art/pixel_experiment.py Docs/art/u004_pixel_experiment.png
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
PEOPLE = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Chicago", "Resources", "Art", "people"))
FIGURES = [("Danny", "mercer"), ("Policeman", "cop"), ("Civilian man", "worker_b"), ("Civilian woman", "lady_a")]
PLACES = {
    "street": lambda w, h: flat(w, h, (46, 47, 52), noise=10),
    "car": lambda w, h: flat(w, h, (90, 26, 30), noise=4),
    "streetlight": lambda w, h: lamp(w, h),
    "interior": lambda w, h: boards(w, h),
}
S = 3  # display scale

def flat(w, h, c, noise=6):
    a = np.full((h, w, 3), c, np.float32) + np.random.default_rng(1).normal(0, noise, (h, w, 1))
    return Image.fromarray(a.clip(0, 255).astype(np.uint8)).convert("RGBA")

def lamp(w, h):
    y, x = np.mgrid[0:h, 0:w]
    d = np.hypot(x - w * .5, y - h * .35) / (w * .7)
    k = np.clip(1 - d, 0, 1) ** 1.6
    a = np.stack([30 + 190 * k, 30 + 150 * k, 34 + 90 * k], -1)
    return Image.fromarray(a.clip(0, 255).astype(np.uint8)).convert("RGBA")

def boards(w, h):
    a = np.zeros((h, w, 3), np.float32)
    for i in range(0, h, 9):
        a[i:i + 9] = (92 + (i * 7) % 18, 62 + (i * 5) % 12, 40)
        a[i] = (60, 40, 28)
    return Image.fromarray(a.astype(np.uint8)).convert("RGBA")

def frame(sheet, cols, rows, col, row):
    im = Image.open(os.path.join(PEOPLE, sheet + ".png")).convert("RGBA")
    w, h = im.size[0] // cols, im.size[1] // rows
    return im.crop((col * w, row * h, col * w + w, row * h + h))

def pixelate(im):
    w, h = im.size
    small = im.resize((w // 3, h // 3), Image.BOX)
    a = np.array(small)
    alpha = np.where(a[..., 3] > 110, 255, 0).astype(np.uint8)
    rgb = Image.fromarray(a[..., :3]).quantize(colors=20, method=Image.MEDIANCUT, dither=Image.NONE).convert("RGB")
    out = Image.fromarray(np.dstack([np.array(rgb), alpha]))
    return out.resize((w, h), Image.NEAREST)

def main(out):
    tiles = []
    for label, sheet in FIGURES:
        poses = [("walk", frame(sheet, 10, 16, 3, 4))]
        if os.path.exists(os.path.join(PEOPLE, sheet + "_aim.png")):
            poses.append(("aim", frame(sheet + "_aim", 9, 16, 0, 4)))
        for pose, im in poses:
            row = []
            for place, bg in PLACES.items():
                for kind, fig in (("baked", im), ("pixel", pixelate(im))):
                    b = bg(*im.size)
                    b.alpha_composite(fig)
                    row.append(b.resize((im.size[0] * S, im.size[1] * S), Image.NEAREST))
            tiles.append((f"{label} - {pose}", row))
    tw = max(t[1][0].size[0] for t in tiles)
    cols = len(tiles[0][1])
    total = 26 + sum(t[1][0].size[1] + 22 for t in tiles)
    sheet = Image.new("RGBA", (tw * cols, total), (24, 22, 20, 255))
    d = ImageDraw.Draw(sheet)
    for c, place in enumerate([p for p in PLACES for _ in (0, 1)]):
        d.text((c * tw + 6, 6), f"{place} / {'baked' if c % 2 == 0 else 'pixel'}", fill=(230, 210, 170))
    y = 26
    for label, row in tiles:
        d.text((6, y + 4), label, fill=(230, 210, 170))
        for c, t in enumerate(row):
            sheet.alpha_composite(t, (c * tw, y + 22))
        y += row[0].size[1] + 22
    sheet.convert("RGB").save(out, optimize=True)
    print("wrote", out, sheet.size)

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "pixel_experiment.png")
