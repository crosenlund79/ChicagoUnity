"""U008.5: finishes the pixel baker's raw sheets into the game's pixel-art people, seen straight down (0 degrees).

    python Tools/art/pixel_people.py [--only mercer,cop] [--raw DIR] [--out DIR] [--data FILE]

The raw sheets come from the Editor's Chicago > Art > Bake pixel people (raw), or in batch mode
-executeMethod Chicago.EditorTools.PixelBaker.Bake (Assets/Chicago/Editor/Baker), in Library/ChicagoBake:
p0_ID.png, p0_ID_aim.png, p0_ID_tommy.png, p0_ID_down.png, px_ID.json (materials) and bake.json (the cells).
This writes, one art pixel per texel:

  Assets/Chicago/Resources/Art/px/people/ID.png        16 directions (rows) x 10 poses: 0 standing, 1-8 walking, 9 seated
  Assets/Chicago/Resources/Art/px/people/ID_aim.png    (armed) 16 x 9: the .45 held out, standing and walking
  Assets/Chicago/Resources/Art/px/people/ID_tommy.png  (Mercer) 16 x 9: the Thompson at the hip
  Assets/Chicago/Resources/Art/px/people/ID_down.png   one cell, lying on the ground, the head to the top (the game turns it)
  Assets/Chicago/Resources/Data/px_people.json         art_pixel (map pixels an art pixel), each kind's cell: w, h, and cx, cy
                                                       (the person's position from the cell's top-left, in pixels), and for
                                                       every figure the sheets it has

The pixel art is the visual lab's approved "PeoplePixel0" look (ChicagoVisualLab, Tools/art/paint_people.py, pixels()): each
art pixel is decided from the 3D figure's data, not shrunk from a picture: which material fills most of its 6 x 6 samples
(small things that tell who somebody is count for more), which step of that material's ramp its light falls on, whether
something above throws a shadow on it, and whether it is on the figure's edge, where a dark outline goes round it.
Additions for the game's figures: a very dark hat on a dark coat is lifted as the lab lifted the policeman's cap; fur is never
thinned like a seam; the Bird's sequins sparkle.
"""
import argparse
import colorsys
import glob
import json
import os
import re
import sys

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RAW_DIR = os.path.join(ROOT, "Library", "ChicagoBake")
OUT_DIR = os.path.join(ROOT, "Assets", "Chicago", "Resources", "Art", "px", "people")
DATA = os.path.join(ROOT, "Assets", "Chicago", "Resources", "Data", "px_people.json")
ART_PIXEL = 600 / 540   # map pixels an art pixel (exactly 2 screen pixels at 1080p on foot)
OVER = 6
# the cells, as PixelBaker writes them (bake.json says the same; it wins when it is there)
SHEETS = {
    "main": {"suffix": "", "cols": 10, "rows": 16, "w": 48, "h": 54, "cx": 24, "cy": 27},
    "aim": {"suffix": "_aim", "cols": 9, "rows": 16, "w": 60, "h": 60, "cx": 30, "cy": 30},
    "tommy": {"suffix": "_tommy", "cols": 9, "rows": 16, "w": 60, "h": 60, "cx": 30, "cy": 30},
    "down": {"suffix": "_down", "cols": 1, "rows": 1, "w": 72, "h": 72, "cx": 36, "cy": 36},
}


def rgb_of(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def ramp(hexa, metal=0.0):
    """Five steps from shadow to light. Shadows lean to blue and gain colour, lights lean to amber: the two lights of the city's nights."""
    h, s, v = colorsys.rgb_to_hsv(*rgb_of(hexa))
    v = max(v, 0.13)                                   # black cloth still needs room for a shadow
    steps = []
    for k in ((0.44, 0.56, 0.82, 1.0, 1.2) if metal < 0.5 else (0.40, 0.60, 0.90, 1.25, 1.6)):
        cold, warm = max(0.0, 1 - k) * 0.42, max(0.0, k - 1) * 0.5
        r, g, b = colorsys.hsv_to_rgb(h, min(1, s * (1.0 + cold * 0.35)), min(1, v * k + (0.02 if k < 1 else 0.03)))
        r, g, b = r * (1 - cold * 0.55), g * (1 - cold * 0.28), b * (1 - cold * 0.05) + cold * 0.05
        r, g = r + warm * 0.10, g + warm * 0.06
        steps.append([min(1, x) * 255 for x in (r, g, b)])
    return np.array(steps, np.float32)


# the policeman's cap is as dark as his coat: in the round its gloss tells them apart, in five flat steps only its colour can
LIFTED = {"111529": "40434f"}
# The same trouble on other figures: a hat this dark on a coat this dark, their ramps this close, is lifted the way the cap
# was (less colour, value x 1.94, at least 0.30; its shades by the same factor). False: leave them all as they are.
LIFT_DARK_HATS = True
DARK_HAT, DARK_COAT, CLOSE = 0.20, 0.30, 30.0
LIFT_SAT, LIFT_VALUE, LIFT_FLOOR = 0.32, 1.94, 0.30
# the Bird's sequins: about one cloth pixel in SPARKLE catches the light
SPARKLE, SPARKLE_RGB = 23, np.array([226, 222, 178], np.float32)


def value(hexa):
    return max(rgb_of(hexa))


def to_hex(rgb):
    return "".join(f"{round(min(1.0, max(0.0, c)) * 255):02x}" for c in rgb)


def lifted_hex(hexa, factor):
    h, s, v = colorsys.rgb_to_hsv(*rgb_of(hexa))
    return to_hex(colorsys.hsv_to_rgb(h, s * LIFT_SAT, min(1.0, v * factor)))


def ramps_of(info):
    """Each material's ramp, and the lifts made (as 'from->to')."""
    base = {k: v["hex"].lower() for k, v in info.items()}
    lifts = {}
    for k, h in base.items():
        if h in LIFTED:
            lifts[k] = LIFTED[h]
    if LIFT_DARK_HATS and not lifts:
        hats = [k for k, v in info.items() if v.get("part") == "hat" and v["metal"] < 0.5]
        coats = [base[k] for k, v in info.items() if v.get("part") == "coat"]
        hat = min(hats, key=lambda k: value(base[k]), default=None)
        if hat is not None and coats:
            h, coat = base[hat], coats[0]
            close = float(np.linalg.norm(ramp(h) - ramp(coat), axis=1).mean())
            if value(h) < DARK_HAT and value(coat) < DARK_COAT and close < CLOSE:
                v = max(value(h), 1e-3)
                factor = max(LIFT_VALUE, LIFT_FLOOR / v)
                for k, m in info.items():
                    if m.get("part") in ("hat", "hatshade") and m["metal"] < 0.5:
                        lifts[k] = lifted_hex(base[k], factor)
    ramps = {int(k): ramp(lifts.get(k, base[k]), v["metal"]) for k, v in info.items()}
    return ramps, sorted({f"{base[k]}->{t}" for k, t in lifts.items()})


def weight(v, share):
    """Small, telling things win an art pixel with fewer samples than cloth does; seams and creases never do (fur is no seam)."""
    light = max(rgb_of(v["hex"]))
    if v["metal"] > 0.5:
        return 1.9
    if share < 0.03 and light > 0.55:
        return 1.9
    if share < 0.012 and v["rough"] >= 0.89 and v.get("part") != "fur":
        return 0.35
    return 1.3 if light > 0.75 and share < 0.2 else 1.0


def vote(number, light, height, weights):
    """Blocks of OVER x OVER samples to one: the winning material, its mean light, the mean height."""
    h, w = number.shape
    H, W = h // OVER, w // OVER
    n = number.reshape(H, OVER, W, OVER).transpose(0, 2, 1, 3).reshape(H, W, -1)
    l = light.reshape(H, OVER, W, OVER).transpose(0, 2, 1, 3).reshape(H, W, -1)
    z = height.reshape(H, OVER, W, OVER).transpose(0, 2, 1, 3).reshape(H, W, -1)
    best, score = np.zeros((H, W), np.int32), np.zeros((H, W), np.float32)
    for m in np.unique(n):
        if m == 0:
            continue
        s = (n == m).sum(-1) * weights.get(int(m), 1.0)
        best, score = np.where(s > score, m, best), np.maximum(s, score)
    solid = (n > 0).sum(-1) >= OVER * OVER * 0.42
    best = np.where(solid, best, 0)
    mine = n == best[..., None]
    count = np.maximum(mine.sum(-1), 1)
    return best, (l * mine).sum(-1) / count, (z * mine).sum(-1) / count


def shift(a, dx, dy, fill=0):
    out = np.full_like(a, fill)
    h, w = a.shape
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


def pixels(raw, info, ramps, cell):
    """One raw sheet to pixel art; returns the sheet and how many cells the figure touches the edge of (clipped)."""
    CW, CH, rows, cols = cell["w"], cell["h"], cell["rows"], cell["cols"]
    if raw.size != (cols * CW * OVER, rows * CH * OVER):
        raise ValueError(f"raw sheet is {raw.size[0]} x {raw.size[1]}, expected {cols * CW * OVER} x {rows * CH * OVER}")
    a = np.asarray(raw)   # uint8; each cell is widened on its own, to keep the memory down
    number = np.where(a[..., 3] > 127, a[..., 0], 0)
    counts = np.bincount(number.ravel(), minlength=256)
    total = max(1, int(counts[1:].sum()))
    weights = {int(k): weight(v, counts[int(k)] / total) for k, v in info.items()}
    sequins = [int(k) for k, v in info.items() if v.get("pattern") == "sequin"]
    out = np.zeros((rows * CH, cols * CW, 4), np.uint8)
    clipped = 0
    ys, xs = np.mgrid[0:CH, 0:CW]
    for r in range(rows):
        for c in range(cols):
            box = np.s_[r * CH * OVER:(r + 1) * CH * OVER, c * CW * OVER:(c + 1) * CW * OVER]
            px = a[box].astype(np.int32)
            m, l, z = vote(number[box].astype(np.int32), px[..., 1] / 255.0, px[..., 2] / 255.0 * 2, weights)
            on = m > 0
            if on[0].any() or on[-1].any() or on[:, 0].any() or on[:, -1].any():
                clipped += 1
            # light falls from the upper left: four plain steps, no dither
            step = np.digitize(l, (0.40, 0.60, 0.84)) + 1
            # whatever stands well above its upper-left neighbour throws a one pixel shadow on the lower right
            for dx, dy in ((1, 1), (0, 1)):
                above = shift(z, dx, dy)
                step = np.where(on & (above - z > 0.12) & (shift(m, dx, dy) > 0), np.maximum(step - (2 if dx else 1), 1), step)
            # raised edges: lit towards the light, a step darker away from it (a brim is flat, this is what makes it round)
            lit = on & (z - shift(z, 1, 1) > 0.12) & (z > 0.9) & (step >= 2)
            away = on & (z - shift(z, -1, -1) > 0.12) & (z > 1.2) & ~lit
            step = np.where(lit, np.minimum(step + 1, 4), np.where(away, np.maximum(step - 1, 1), step))
            # lone pixels of cloth join their neighbours' step
            same = sum(((shift(step, dx, dy) == step) & (shift(m, dx, dy) == m)).astype(int) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            middle = np.median(np.stack([shift(step, dx, dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]), 0).astype(int)
            alone = on & (same == 0) & (shift(m, 1, 0) == m) & (shift(m, -1, 0) == m)
            step = np.where(alone, np.clip(middle, 1, 4), step)
            rgb = np.zeros((CH, CW, 3), np.float32)
            for k, table in ramps.items():
                hit = m == k
                if hit.any():
                    rgb[hit] = table[np.clip(step[hit], 0, 4)]
            if sequins:
                # a few sequins catch the light: scattered, never two side by side, not in the deepest shadow
                gx, gy = (xs + c * CW).astype(np.uint32), (ys + r * CH).astype(np.uint32)
                spot = ((gx * np.uint32(73856093)) ^ (gy * np.uint32(19349663))) % np.uint32(SPARKLE) == 0
                spot &= np.isin(m, sequins) & (step >= 2)
                spot &= ~(shift(spot.astype(np.int8), 1, 0) > 0) & ~(shift(spot.astype(np.int8), 0, 1) > 0)
                rgb[spot] = SPARKLE_RGB
            # the outline: outside the figure, its neighbour's darkest step pushed towards night blue; thinner to the light
            outline = np.zeros((CH, CW), bool)
            colour = np.zeros((CH, CW, 3), np.float32)
            for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1)):
                near = shift(m, dx, dy)
                edge = ~on & (near > 0) & ~outline
                for k, table in ramps.items():
                    hit = edge & (near == k)
                    if hit.any():
                        colour[hit] = table[0] * 0.42 + np.array([9, 9, 17])
                outline |= edge
            cell_px = np.zeros((CH, CW, 4), np.uint8)
            cell_px[..., :3] = np.where(on[..., None], rgb, colour).clip(0, 255)
            cell_px[..., 3] = np.where(on | outline, 255, 0)
            out[r * CH:(r + 1) * CH, c * CW:(c + 1) * CW] = cell_px
    return Image.fromarray(out, "RGBA"), clipped


def low_priority():
    """Below everything else on the machine (it is shared): Windows' idle class, elsewhere nice."""
    try:
        if os.name == "nt":
            import ctypes
            k = ctypes.windll.kernel32
            k.SetPriorityClass(k.GetCurrentProcess(), 0x40)   # IDLE_PRIORITY_CLASS
        else:
            os.nice(19)
    except Exception:
        pass


def num(x):
    return int(x) if float(x).is_integer() else float(x)


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--only", help="comma-separated figure IDs")
    ap.add_argument("--raw", default=RAW_DIR)
    ap.add_argument("--out", default=OUT_DIR)
    ap.add_argument("--data", default=DATA)
    args = ap.parse_args()
    low_priority()
    sheets = {k: dict(v) for k, v in SHEETS.items()}
    manifest = os.path.join(args.raw, "bake.json")
    if os.path.exists(manifest):
        with open(manifest, encoding="utf8") as f:
            baked = json.load(f)
        if baked.get("over", OVER) != OVER:
            sys.exit(f"bake.json says {baked['over']} samples an art pixel; this finisher works with {OVER}")
        for k, v in baked.get("sheets", {}).items():
            sheets.setdefault(k, {}).update(v)
    only = set(args.only.split(",")) if args.only else None
    ids = sorted(os.path.basename(p)[3:-5] for p in glob.glob(os.path.join(args.raw, "px_*.json")))
    if only:
        missing = only - set(ids)
        if missing:
            print("no raw bake for", ", ".join(sorted(missing)))
        ids = [i for i in ids if i in only]
    if not ids:
        sys.exit(f"nothing to finish in {args.raw}: bake first (Chicago > Art > Bake pixel people (raw))")
    os.makedirs(args.out, exist_ok=True)
    failed = []
    for who in ids:
        try:
            with open(os.path.join(args.raw, f"px_{who}.json"), encoding="utf8") as f:
                info = json.load(f)
            ramps, lifts = ramps_of(info)
            notes = []
            for kind, cell in sheets.items():
                src = os.path.join(args.raw, f"p0_{who}{cell['suffix']}.png")
                dst = os.path.join(args.out, f"{who}{cell['suffix']}.png")
                if not os.path.exists(src):
                    if kind != "main" and os.path.exists(dst):
                        os.remove(dst)   # the figure no longer has it
                    continue
                sheet, clipped = pixels(Image.open(src).convert("RGBA"), info, ramps, cell)
                sheet.save(dst, optimize=True)
                flat = np.asarray(sheet).reshape(-1, 4)
                note = f"{kind} {sheet.size[0]}x{sheet.size[1]} {len(np.unique(flat[flat[:, 3] > 0], axis=0))} colours"
                if clipped:
                    note += f" CLIPPED in {clipped} cells"
                notes.append(note)
            print(f"{who:18} " + "; ".join(notes) + (f"; lifted {', '.join(lifts)}" if lifts else ""), flush=True)
        except Exception as e:   # one figure failing doesn't stop the rest
            failed.append(who)
            print(f"{who:18} FAILED: {e}", flush=True)
    # the cells and, for every finished figure in the output, the sheets it has
    suffixes = [c["suffix"] for c in sheets.values() if c["suffix"]]
    names = {os.path.basename(p)[:-4] for p in glob.glob(os.path.join(args.out, "*.png"))}
    figures = {}
    for who in sorted(n for n in names if not any(n.endswith(s) and n[:-len(s)] in names for s in suffixes)):
        figures[who] = [k for k, c in sheets.items() if f"{who}{c['suffix']}" in names]
    data = {"art_pixel": round(ART_PIXEL, 7)}
    for kind, cell in sheets.items():
        data[kind] = {"w": cell["w"], "h": cell["h"], "cx": num(cell["cx"]), "cy": num(cell["cy"]), "cols": cell["cols"], "rows": cell["rows"]}
    data["figures"] = figures
    os.makedirs(os.path.dirname(args.data), exist_ok=True)
    text = json.dumps(data, indent=1)
    # one line for each list and each cell
    text = re.sub(r"\[\s+([^\[\]{}]*?)\s+\]", lambda m: "[" + " ".join(m.group(1).split()) + "]", text)
    text = re.sub(r"\{\s+([^\[\]{}]*?)\s+\}", lambda m: "{" + " ".join(m.group(1).split()) + "}", text)
    with open(args.data, "w", encoding="utf8", newline="\n") as f:
        f.write(text + "\n")
    print(f"{len(ids) - len(failed)} finished, {len(figures)} figures listed in {args.data}" + (f"; FAILED: {', '.join(failed)}" if failed else ""))
    if failed:
        sys.exit(1)


if __name__ == "__main__":
    main()
