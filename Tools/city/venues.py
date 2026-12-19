"""U011: reads Data/venues.txt as the game does (Venues.cs), says what doesn't fit, and draws the rooms as they will stand.

    python Tools/city/venues.py [out.png [id ...]]
"""
import json, math, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DATA = os.path.join(ROOT, "Assets", "Chicago", "Resources", "Data")
ART = os.path.join(ROOT, "Assets", "Chicago", "Resources", "Art")
# what can be walked over or past; the round ones; everything else is a box of its own size (Venues.cs has the same lists)
FLAT = set("chair stool rug portrait photo_wall wall_prints noticeboard coat_rack spittoon curtain tall_clock telephone typewriter wall_map smoke chandelier clocks charter paper_stack radiator radio microphone mailboxes cue_rack hand_truck backdrop chalkboard candles".split())
ROUND = dict(table_club=17, card_table=18, poker_table=28, chess_table=14, crystal_table=17, mannequin=7, punch_bag=8, vat=24, pump=10, side_table=10, palm=8, flowers=10, camera_stand=8, column=11, potbelly=11, barber_chair=11, flag_stand=6, mop_bucket=6, water_cooler=8, lectern=12, armchair=9, sacks=13, drum_kit=15)


def read():
    out = []
    for n, line in enumerate(open(os.path.join(DATA, "venues.txt"), encoding="utf-8"), 1):
        line = line.strip()
        if not line or line[0] == "#": continue
        k, _, rest = line.partition(" ")
        if k == "&":
            a = [p.strip() for p in rest.split("|")]
            w = a[2].split(); size = a[3].split(); W, H = map(int, size[0].split("x"))
            out.append(dict(id=a[0], name=a[1], q=w[0], b=int(w[1]), new=int(w[3]) if len(w) > 3 else None, W=W, H=H, door=int(size[1]), floor=a[4], sound=a[5], icon=a[6], hours=a[7], found=a[8], kind=a[9], f=[], v=[], p=[], s=[], line=n))
        elif k == "f": out[-1]["f"] += [x.split() for x in rest.split(";")]
        elif k == "v": out[-1]["v"].append(rest.split())
        elif k == "p": out[-1]["p"].append([x.split() if i == 0 else x.strip() for i, x in enumerate(rest.split("|"))])
        elif k == "s": out[-1]["s"].append(rest.split(None, 3))
        else: out[-1][k] = rest
    return out


TURN = dict(n=0, e=math.pi / 2, s=math.pi, w=-math.pi / 2)
FACE = dict(n=(0, -1), e=(1, 0), s=(0, 1), w=(-1, 0))


def solids(v, specs):
    for t in v["f"]:
        kind, (x, y), r = t[0], map(float, t[1].split(",")), t[2] if len(t) > 2 else "n"
        w, h = specs["interiors/" + kind]["display_size"]
        if r in "ew": w, h = h, w
        yield kind, x, y, w, h, None if kind in FLAT else ROUND.get(kind)


def clear(v, specs, x, y, r, skip=()):
    """The furniture that a body of this size at x,y touches."""
    hit = []
    for kind, fx, fy, w, h, rad in solids(v, specs):
        if kind in FLAT: continue
        if rad: d = math.hypot(x - fx, y - fy) - rad
        else: d = math.hypot(max(abs(x - fx) - w / 2 + 1, 0), max(abs(y - fy) - h / 2 + 1, 0))
        if d < r: hit.append(kind)
    if x < r or y < r or x > v["W"] - r or y > v["H"] - r: hit.append("wall")
    for w in v["v"]:
        (x0, y0), (x1, y1), at = [map(float, w[0].split(","))][0], [map(float, w[1].split(","))][0], float(w[2])
        if y0 == y1 and min(x0, x1) - r < x < max(x0, x1) + r and abs(y - y0) < r + 3 and not abs(x - at) < 14 - r * .5: hit.append("partition")
        if x0 == x1 and min(y0, y1) - r < y < max(y0, y1) + r and abs(x - x0) < r + 3 and not abs(y - at) < 14 - r * .5: hit.append("partition")
    return hit


def walk(v, specs):
    """Where Danny can stand, from the door in."""
    step, r = 6, 9.5
    start = (round(v["door"] / step), round((v["H"] - 12) / step))
    seen, todo = {start}, [start]
    while todo:
        a, b = todo.pop()
        for n in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
            if n in seen or clear(v, specs, n[0] * step, n[1] * step, r): continue
            seen.add(n); todo.append(n)
    return [(a * step, b * step) for a, b in seen]


def check(all_, specs):
    cities = {q: json.load(open(os.path.join(DATA, q + ".json"), encoding="utf-8")) for q in {v["q"] for v in all_}}
    floors = {}
    for v in all_:
        bad = []
        b = cities[v["q"]]["buildings"][v["b"]]; x, y, w, h = b["rect"]
        south = b["front"][1] > 0
        if v["new"] is None:
            ways = [(d["a"][0] + d["b"][0]) / 2 - x for d in b["doorways"] if d["n"][0] == 0]
            v["way"] = ways[0] if ways else None
            if not ways: bad.append("no doorway"); continue
        else: v["way"] = v["new"]
        left = v["way"] - v["door"] if south else v["way"] - v["W"] + v["door"]
        v["left"] = left
        if left < -.5 or left + v["W"] > w + .5: bad.append(f"outside: {left:.0f}..{left + v['W']:.0f} of {w:.0f} (door at {v['way']:.0f}{'S' if south else 'N'})")
        if v["H"] > h + .5: bad.append(f"too deep: {v['H']} of {h:.0f}")
        for o in floors.get((v["q"], v["b"]), []):
            if left < o["left"] + o["W"] + 4 and o["left"] < left + v["W"] + 4: bad.append("on " + o["id"])
        floors.setdefault((v["q"], v["b"]), []).append(v)
        items = list(solids(v, specs))
        for kind, fx, fy, fw, fh, rad in items:
            if fx - fw / 2 < -3 or fy - fh / 2 < -3 or fx + fw / 2 > v["W"] + 3 or fy + fh / 2 > v["H"] + 3: bad.append(f"{kind} {fx:.0f},{fy:.0f} through the wall")
        hard = [i for i in items if i[0] not in FLAT]
        for i, a in enumerate(hard):
            for c in hard[i + 1:]:
                if abs(a[1] - c[1]) < (a[3] + c[3]) / 2 - 5 and abs(a[2] - c[2]) < (a[4] + c[4]) / 2 - 5 and not (a[5] and c[5]): bad.append(f"{a[0]} on {c[0]} ({a[1]:.0f},{a[2]:.0f})")
        if clear(v, specs, v["door"], v["H"] - 14, 11): bad.append(f"door blocked by {clear(v, specs, v['door'], v['H'] - 14, 11)}")
        ground = walk(v, specs)
        v["ground"] = ground
        for p in v["p"]:
            who, look, at, face = p[0][:4]; reach = float(p[0][4]) if len(p[0]) > 4 else 34
            px, py = map(float, at.split(",")); hits = clear(v, specs, px, py, 7)
            if hits: bad.append(f"{who} stands in {hits}")
            sx, sy = px + FACE[face][0] * reach, py + FACE[face][1] * reach
            if not any(math.hypot(gx - sx, gy - sy) < 16 for gx, gy in ground): bad.append(f"{who} can't be reached at {sx:.0f},{sy:.0f}")
        for s in v["s"]:
            sx, sy = map(float, s[1].split(","))
            if not any(math.hypot(gx - sx, gy - sy) < float(s[2]) - 6 for gx, gy in ground): bad.append(f"{s[0]} can't be reached")
        if len(ground) * 36 < v["W"] * v["H"] * .14: bad.append(f"hardly any floor ({len(ground) * 36 / v['W'] / v['H']:.0%})")
        if bad: print(v["id"] + ": " + "; ".join(bad))
    n = {}
    for v in all_: n[v["q"]] = n.get(v["q"], 0) + 1
    # nobody is in two rooms at once
    hours = {}
    for v in all_:
        for p in v["p"]:
            a, b = map(float, (p[1] if len(p) > 1 and p[1] else v["hours"]).split("-")); mine = {k / 4 % 24 for k in range(int(a * 4), int(b * 4))}
            for where, other in hours.setdefault(p[0][0].split("@")[0], []):
                if mine & other: print(f"{p[0][0]}: in {v['id']} and {where} at once")
            hours[p[0][0].split("@")[0]].append((v["id"], mine))
    print(len(all_), "places", n)


def draw(all_, specs, out):
    from PIL import Image, ImageDraw
    tiles = []
    for v in all_:
        tile = Image.open(os.path.join(ART, "interiors", f"floor_{v['floor']}.png")).convert("RGB").resize((128, 128))
        im = Image.new("RGB", (v["W"], v["H"] + 14), (20, 16, 14))
        for x in range(0, v["W"], 128):
            for y in range(0, v["H"], 128): im.paste(tile, (x, y))
        im.paste((20, 16, 14), (0, v["H"], v["W"], v["H"] + 14)); d = ImageDraw.Draw(im)
        for gx, gy in v.get("ground", []) if "--ground" in sys.argv else []: d.point((gx, gy), fill=(90, 255, 120))
        order = sorted(v["f"], key=lambda t: {"rug": 0, "chair": 1, "stool": 1}.get(t[0], 3 if t[0] in ("typewriter", "telephone", "paper_stack", "smoke", "chandelier") else 2))
        for t in order:
            if t[0] == "smoke": continue
            path = os.path.join(ART, "px", "interiors", t[0] + ".png")
            a = Image.open(path if os.path.exists(path) else os.path.join(ART, "interiors", t[0] + ".png")).convert("RGBA")
            w, h = specs["interiors/" + t[0]]["display_size"]
            a = a.resize((max(1, round(w)), max(1, round(h))), 0).rotate({"n": 0, "e": -90, "s": 180, "w": 90}[t[2] if len(t) > 2 else "n"], expand=True)
            x, y = map(float, t[1].split(",")); im.paste(a, (round(x - a.width / 2), round(y - a.height / 2)), a)
        for w in v["v"]: d.line([tuple(map(float, w[0].split(","))), tuple(map(float, w[1].split(",")))], fill=(60, 45, 35), width=6)
        for p in v["p"]:
            x, y = map(float, p[0][2].split(",")); fx, fy = FACE[p[0][3]]; d.ellipse((x - 8, y - 8, x + 8, y + 8), fill=(80, 140, 230), outline="white"); d.line((x, y, x + fx * 11, y + fy * 11), fill="white", width=2)
        for s in v["s"]: x, y = map(float, s[1].split(",")); d.ellipse((x - 4, y - 4, x + 4, y + 4), outline=(255, 230, 90), width=2)
        d.rectangle((v["door"] - 14, v["H"] - 2, v["door"] + 14, v["H"] + 3), fill=(230, 190, 90)); d.text((3, v["H"] + 2), v["id"], fill="white"); tiles.append(im)
    W, x, y, h = 1500, 0, 0, 0
    place = []
    for im in tiles:
        if x + im.width > W: x, y, h = 0, y + h + 6, 0
        place.append((im, x, y)); x += im.width + 6; h = max(h, im.height)
    sheet = Image.new("RGB", (W, y + h), (60, 60, 70))
    for im, x, y in place: sheet.paste(im, (x, y))
    sheet.save(out)


if __name__ == "__main__":
    specs = json.load(open(os.path.join(DATA, "specs.json"), encoding="utf-8")); every = read(); check(every, specs)
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if args: draw([v for v in every if len(args) == 1 or v["id"] in args[1:] or v["q"] in args[1:]], specs, args[0])
