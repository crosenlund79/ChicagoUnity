"""U006: the buildings with floors in them, set out here and written to Resources/Data/storeys.json.

Places are given from a building's north-west corner, on the original's layout (before Widening moves the streets).
A floor is one room record with a level (0 the street's, 1 the second floor, -1 the basement). A flight of stairs stands
in the same place on both floors it joins, so walking on it changes nothing but which floor is shown.

    python Tools/map/storeys.py                  # checks everything, writes the data
    python Tools/map/storeys.py --draw folder    # also draws every floor, with the real furniture

The checks: every spot, door and flight can be walked to; nobody's round goes through a wall; no furniture in a doorway.
Needs Pillow and numpy.
"""
import copy, json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Chicago", "Resources"))
DATA = os.path.join(RES, "Data")
N, S, E, W = (0, -1), (0, 1), (1, 0), (-1, 0)
PI = math.pi
WALL = 8.0


def load(name): return json.load(open(os.path.join(DATA, name + ".json"), encoding="utf-8"))


SOURCE = {n: load(n) for n in ("riverside", "halloran", "market")}
SPECS = load("specs")


def colour(h): return [round(int(h[i:i + 2], 16) / 255, 3) for i in (0, 2, 4)] + [1.0]


class Floor:
    def __init__(self, house, id, name, level, floor="floor_boards", room=None, sound="", home=False):
        self.house, self.id, self.level = house, id, level
        x, y, w, h = house.rect
        self.r = dict(id=id, name=name, marker="", floor="interiors/" + floor, building=house.index, level=level, building_rect=[x, y, w, h],
                      room=self.rect(*(room or (0, 0, w, h))), is_home=home, sound=sound, doors=[], partitions=[], furniture=[], lamps=[], people=[], spots=[],
                      voids=[], flights=[], quiet=[], links=[], windows=[])
        house.floors.append(self)

    def at(self, x, y): return [round(self.house.rect[0] + x, 3), round(self.house.rect[1] + y, 3)]
    def rect(self, x, y, w, h): return self.at(x, y) + [w, h]
    def along(self, side, v): return round(v + self.house.rect[0 if side[1] else 1], 3)

    def door(self, side, at, width=28, inner=False): self.r["doors"].append(dict(side=list(side), at=self.along(side, at), width=width, inner=inner)); return self
    def window(self, side, at, width=26): self.r["windows"].append(dict(side=list(side), at=self.along(side, at), width=width)); return self

    def wall(self, ax, ay, bx, by, *doors):
        """A partition; doors are (place along it, width). One record holds one gap, so a wall with several is several records."""
        flat = ay == by
        # a wall is eight wide and stops inside the house
        (ax, bx), (ay, by) = ([min(max(v, 4), self.house.rect[i + 2] - 4) for v in q] for i, q in enumerate(((ax, bx), (ay, by))))
        gaps = sorted(doors)
        cuts = [ax if flat else ay] + [(gaps[i][0] + gaps[i + 1][0]) / 2 for i in range(len(gaps) - 1)] + [bx if flat else by]
        for i in range(len(cuts) - 1):
            a, b = ((cuts[i], ay), (cuts[i + 1], ay)) if flat else ((ax, cuts[i]), (ax, cuts[i + 1]))
            p = dict(a=self.at(*a), b=self.at(*b))
            if gaps: p["door_at"], p["door_width"] = self.along((0, 1) if flat else (1, 0), gaps[i][0]), gaps[i][1]
            self.r["partitions"].append(p)
        return self

    def put(self, kind, x, y, rot=0.0, box=None, radius=None, z=0, scale=1.0):
        f = dict(kind="interiors/" + kind, pos=self.at(x, y), rot=round(rot, 4))
        if box: f["box"] = list(box) if abs(math.sin(rot)) < .9 else [box[1], box[0]]   # given as it lies on the plan; kept as the piece itself is
        if radius: f["radius"] = radius
        if z: f["z"] = z
        if scale != 1: f["scale"] = scale
        assert f["kind"] in SPECS, kind
        self.r["furniture"].append(f)
        return self

    def lamp(self, x, y, hex, energy, radius): self.r["lamps"].append(dict(pos=self.at(x, y), color=colour(hex), energy=energy, radius=radius)); return self
    def person(self, id, name, look, x, y, facing): self.r["people"].append(dict(id=id, name=name, look="characters/" + look, pos=self.at(x, y), facing=round(facing, 4))); return self
    def spot(self, id, prompt, x, y, radius): self.r["spots"].append(dict(id=id, prompt=prompt, pos=self.at(x, y), radius=radius)); return self
    def void(self, x, y, w, h): self.r["voids"].append(self.rect(x, y, w, h)); return self

    def quiet(self, id, name, x, y, side, lines, sounds=(), lit=True, width=26):
        """The door of a flat nobody is asked into: a knock, and what one hears."""
        self.r["quiet"].append(dict(id="door/" + id, name=name, pos=self.at(x, y), side=list(side), width=width, lit=lit, lines=list(lines), sounds=list(sounds)))
        return self

    def link(self, id, kind, art, x, y, side, prompt, text):
        """A way on through a wall (a tunnel, a sewer): U007 gives it somewhere to go (Tools/map/below.py)."""
        self.r["links"].append(dict(id="link/" + id, kind=kind, pos=self.at(x, y), side=list(side), prompt=prompt, text=text, to=None))
        return self.put(art, x, y, {N: 0, E: PI / 2, S: PI, W: -PI / 2}[side])

    def gate(self, x, y, side, width):
        """U007: a fare line: who comes through it toward side owes a token."""
        self.r.setdefault("gates", []).append(dict(pos=self.at(x, y), side=list(side), width=width))
        return self

    def flight(self, x, y, w, h, rise, lower, upper, style):
        self.r["flights"].append(dict(rect=self.rect(x, y, w, h), rise=list(rise), lower=lower, upper=upper, style=style))
        return self


class House:
    def __init__(self, district, index, rect, style="wood"):
        self.district, self.index, self.rect, self.style = district, index, list(rect), style
        self.floors, self.nodes, self.ways, self.folk = [], {}, [], []

    def stairs(self, lanes, y, h, first, *pairs):
        """Flights stacked in two lanes, turn and turn about: each landing is where the next one begins.
        first: which way the one from the street's floor rises."""
        back = (0, -first[1])
        for lower, upper in pairs:
            level = next(f.level for f in self.floors if f.id == lower)
            even = level % 2 == 0
            for f in self.floors:
                if f.id in (lower, upper): f.flight(lanes[0 if even else 1], y, 38, h, first if even else back, lower, upper, self.style)
            # the foot and the head, for people on their rounds
            foot, head = (y + h, y) if (first if even else back)[1] < 0 else (y, y + h)
            x = lanes[0 if even else 1] + 19
            out = 12 if foot > head else -12
            self.node(f"foot{level}", level, x, foot + out); self.node(f"head{level}", level + 1, x, head - out)
            self.way(f"foot{level}", f"head{level}")

    def node(self, name, level, x, y): self.nodes[name] = [level, x, y]
    def way(self, *names):
        for a, b in zip(names, names[1:]): self.ways.append([a, b])

    def person(self, id, name, look, prompt, *modes, pace=58):
        """modes: (from, until, [(node, seconds, what he does)]), hours of the clock; the first that fits is what they are at."""
        self.folk.append(dict(id=id, name=name, look="characters/" + look, prompt=prompt, pace=pace,
                              modes=[dict(hours=[a * 60, b * 60], stops=[dict(node=s[0], wait=s[1], does=s[2] if len(s) > 2 else "") for s in stops]) for a, b, stops in modes]))


def source(district, id): return copy.deepcopy(next(r for r in SOURCE[district]["interiors"] if r["id"] == id))


# ====================================================================== Marlowe Flats

def marlowe():
    b19, b20 = (copy.deepcopy(SOURCE["riverside"]["buildings"][i]) for i in (19, 20))
    # the party wall moves east: the wide house is Danny's now and the narrow one next door is 4457 (they change sizes)
    split = 2969.0
    h = House("riverside", 19, [2455.0, 168.0, 514.0, 271.0])
    b19["rect"][2], b20["rect"][0], b20["rect"][2] = 514.0, split, 200.0
    for b, old, new in ((b19, 2655.0, split), (b20, 2655.0, split)):
        for f in b["faces"]:
            for k in "ab":
                if f[k][0] == old: f[k][0] = new
    b19["faces"][0]["escapes"] = [.12, .52]
    stay = [i for i in b20["items"] if i["pos"][0] >= split + 40]
    b19["items"] += [i for i in b20["items"] if i["pos"][0] < split - 30 and i["tex"] != "roof/stair_hut"]
    b19["items"].append(dict(tex="signs/marlowe_flats", lit="", pos=[2712.0, 407.0], size=[170.0, 34.0], rot=0.0, lift=0.0))
    b20["items"] = stay + [dict(tex="roof/stair_hut", lit="", pos=[3030.0, 356.0], size=[50.0, 50.0], rot=0.0, lift=18.0), dict(tex="roof/chimney", lit="", pos=[3004.0, 300.0], size=[27.0, 27.0], rot=0.0, lift=14.0)]
    b19["doorways"].append(dict(a=[2554.0, 168.0], b=[2582.0, 168.0], n=[0.0, -1.0], lit=False))
    for k in "ab": b20["doorways"][0][k][0] += 157.0
    r20 = copy.deepcopy(next(r for r in SOURCE["riverside"]["rooms"] if r["index"] == 20))
    p = r20["plan"]
    r20["entrance"][0] += 157.0
    p["building_rect"], p["room"] = [split, 168.0, 200.0, 271.0], [split, 309.0, 200.0, 130.0]
    p["doors"][0]["at"] += 157.0
    for k in ("furniture", "lamps", "spots"):
        for e in p[k]: e["pos"][0] += 157.0
    for f in p["furniture"]:
        if f["kind"].endswith("staircase"): f["pos"][0] = 3131.0
    for s in p["spots"]:
        if s["id"].startswith("read/"): s["pos"][0] = 2995.0

    A, B, Y, L = 10, 52, 72, 110
    hall = Floor(h, "home_hall", "Marlowe Flats", 0, "floor_tile", sound="house")
    hall.r["marker"] = "ui/marker_home"
    hall.door(S, 23).door(N, 113)
    hall.void(136, 0, 164, 150).void(300, 0, 214, 150).void(136, 202, 378, 69)
    hall.wall(136, 0, 136, 150).wall(136, 202, 136, 271).wall(136, 150, 514, 150, (180, 28)).wall(136, 202, 514, 202)
    hall.put("mailboxes", 122, 237, PI / 2).put("bench", 82, 256, PI, (62, 12)).put("radiator", 60, 15).put("mop_bucket", 20, 26, radius=6).put("steamer_trunk", 24, 56, 0, (30, 18))
    hall.put("noticeboard", 250, 161).put("rug", 66, 214, 0, z=-1, scale=.9).put("photo_wall", 408, 160, z=0).put("bench", 490, 176, PI / 2, (12, 34), scale=.55)
    hall.lamp(62, 222, "ffd9a0", .95, 130).lamp(113, 60, "ffc890", .6, 90).lamp(230, 176, "ffcf96", .7, 105).lamp(400, 176, "ffcf96", .6, 105)
    hall.window(S, 78).window(S, 112)
    hall.spot("marlowe_mail", "Look at the mailboxes", 104, 237, 20).spot("marlowe_notice", "Read the notices", 250, 180, 18)
    hall.quiet("1b", "1B", 344, 150, N, ["Bedsprings, and an old man's cough. \"Who is it? I paid on the first!\"", "Nobody comes. A clock strikes inside, a quarter of an hour slow."], ["zone/radio_playing_2"])
    hall.quiet("1c", "1C", 462, 150, N, ["A baby that was nearly asleep. You hear its mother tell you so through the door.", "\"Shh, shh, shh.\" A chair rocks on a bare floor. She isn't going to answer."], ["house/murmur"])
    hall.quiet("1d", "1D", 196, 202, S, ["\"Not today.\" He's said it before you've knocked twice.", "Cards being shuffled, very quietly, until you go away."], ["gaming/shuffle", "house/footsteps"])
    hall.quiet("1e", "1E", 322, 202, S, ["Empty since New Year. The name's been scraped off the bell, and there's a notice with a seal on it."], lit=False)
    hall.quiet("1f", "1F", 440, 202, S, ["Frying onions, and a woman singing in Polish. She can't hear you over either.", "\"He's at the yards! Come Sunday!\""], ["zone/radio_playing_4", "places/cup"])

    sup = Floor(h, "marlowe_super", "The superintendent's flat", 0, room=(136, 0, 164, 150), sound="house")
    sup.door(S, 180, inner=True)
    sup.put("bed", 272, 46, 0, (32, 58)).put("stove", 162, 24, 0, (26, 24)).put("sideboard", 204, 20, 0, (54, 16)).put("flat_table", 214, 68, radius=15).put("chair", 190, 68, PI / 2)
    sup.put("workbench", 246, 127, PI, (88, 22)).put("radio", 160, 60, -PI / 2, (12, 16)).put("mop_bucket", 154, 92, radius=6)
    sup.lamp(214, 64, "ffc98e", .9, 130).lamp(250, 116, "ffd9a0", .55, 80).window(N, 236)
    sup.spot("hruska_bench", "Look over the workbench", 232, 104, 18)

    second = Floor(h, "marlowe_second", "Marlowe Flats, second floor", 1, sound="house")
    second.void(136, 0, 178, 150).void(314, 0, 200, 271).void(136, 202, 178, 69)
    second.wall(136, 0, 136, 150).wall(136, 202, 136, 271).wall(136, 150, 314, 150, (200, 28)).wall(136, 202, 314, 202).wall(314, 150, 314, 202, (176, 28))
    second.put("radiator", 60, 258, PI).put("chair", 28, 240, -PI / 2).put("armchair", 112, 244, radius=9).put("side_table", 88, 246, radius=9, scale=.8).put("rug", 66, 222, z=-1, scale=.9)
    second.put("palm", 22, 26, radius=7).put("wall_prints", 238, 160).put("steamer_trunk", 60, 20, 0, (30, 18))
    second.lamp(66, 226, "ffcf96", .65, 110).lamp(113, 44, "ffc890", .7, 100).lamp(224, 176, "ffcf96", .75, 110)
    second.window(S, 40).window(S, 92).window(N, 113)
    second.quiet("2c", "2C", 176, 202, S, ["\"Just a minute!\" A hairpin drops. The minute goes on.", "Quick steps, a drawer, a tap running. She's dressing for work."], ["house/footsteps"])
    second.quiet("2d", "2D", 262, 202, S, ["Two brothers who drive a coal wagon. They're asleep by nine, and you'd wake them at your own risk.", "Snoring, in two keys."], lit=False)

    home = source("riverside", "home")
    f = Floor(h, "home", "Your Flat", 1, room=(314, 51, 200, 220), sound="flat", home=True)
    dx = 314.0
    for k in ("furniture", "lamps", "spots"):
        for e in home[k]: e["pos"][0] += dx
        f.r[k] = home[k]
    for e in home["partitions"]:
        e["a"][0] += dx; e["b"][0] += dx; e["door_at"] += dx
    f.r["partitions"] = home["partitions"]
    # the street door was in the south wall: there is a window now, and the chair and the radio stand under it
    for e in f.r["furniture"]:
        if e["kind"].endswith("/radio"): e["pos"] = f.at(314 + 22, 256)
        if e["kind"].endswith("/armchair"): e["pos"] = f.at(314 + 24, 230)
        if e["kind"].endswith("/coat_rack"): e["pos"] = f.at(314 + 20, 206 - 2)
    f.door(W, 176, inner=True).window(S, 384).window(S, 452).window(N, 440)

    two = Floor(h, "marlowe_2b", "Mrs. Kowalczyk's flat", 1, room=(136, 0, 178, 150), sound="house")
    two.door(S, 200, inner=True)
    two.put("stove", 160, 24, 0, (26, 24)).put("cabinet", 190, 22, 0, (28, 22)).put("flat_table", 234, 72, radius=15).put("chair", 210, 72, PI / 2).put("chair", 258, 72, -PI / 2)
    two.put("bed", 290, 46, 0, (32, 58)).put("sideboard", 276, 130, PI, (54, 16)).put("portrait", 236, 17).put("radio", 154, 120, -PI / 2, (12, 16)).put("rug", 234, 108, z=-1)
    two.lamp(234, 68, "ffc98e", .95, 135).lamp(164, 50, "ffb070", .5, 70).window(N, 212).window(N, 262)

    third = Floor(h, "marlowe_third", "Marlowe Flats, third floor", 2, sound="house")
    third.void(136, 0, 178, 150).void(314, 0, 200, 150).void(136, 202, 378, 69)
    third.wall(136, 0, 136, 150).wall(136, 202, 136, 271).wall(136, 150, 514, 150, (200, 28)).wall(136, 202, 514, 202)
    third.put("steamer_trunk", 28, 164, 0, (30, 18)).put("crate_stack", 28, 130, 0, (28, 28)).put("mop_bucket", 24, 88, radius=6).put("bench", 60, 256, PI, (62, 12)).put("radiator", 60, 15).put("palm", 120, 252, radius=7)
    third.put("wall_prints", 356, 160).put("chair", 492, 176, -PI / 2)
    third.lamp(62, 226, "ffcf96", .7, 115).lamp(113, 44, "ffc890", .5, 85).lamp(230, 176, "ffcf96", .65, 105).lamp(420, 176, "ffcf96", .45, 95)
    third.window(S, 36).window(S, 96).window(N, 40)
    third.quiet("3b", "3B", 372, 150, N, ["\"- and don't you tell me it was overtime, Patrick Daley!\" A plate goes. You think better of knocking again.", "Silence, the kind that has just stopped for you."], ["house/murmur", "places/cup"])
    third.quiet("3c", "3C", 466, 150, N, ["Forty cents' worth of piano lesson, and the same four bars. Nobody hears the door.", "\"We have a piano teacher already, thank you!\""], ["zone/radio_playing_1"])
    third.quiet("3d", "3D", 190, 202, S, ["\"One moment, I'm just back from the office.\" You hear him put his collar on again. He doesn't open.", "A pen scratching. It stops when you knock."], ["house/footsteps"])
    third.quiet("3e", "3E", 318, 202, S, ["A dog, all bark. A voice telling it there's nobody there."], ["zone/dog_barking_2"])
    third.quiet("3f", "3F", 442, 202, S, ["Night nurse. Her card's in the frame: DO NOT RING BEFORE FOUR."], lit=False)

    lupo = Floor(h, "marlowe_3a", "Vincent Lupo's flat", 2, room=(136, 0, 178, 150), sound="house")
    lupo.door(S, 200, inner=True)
    lupo.put("piano", 176, 28, 0, (52, 34)).put("stool", 176, 56).put("bed", 290, 46, 0, (32, 58)).put("couch", 250, 128, PI, (50, 16)).put("photo_wall", 226, 16).put("rug", 222, 84, z=-1)
    lupo.put("wardrobe", 156, 112, -PI / 2, (24, 44)).put("side_table", 296, 124, radius=10).put("chair", 246, 60, -PI / 2)
    lupo.lamp(186, 50, "ffd9a0", .8, 110).lamp(252, 110, "ffbd80", .7, 100).window(N, 250)
    lupo.spot("lupo_photos", "Look at the photographs", 226, 36, 18)

    cellar = Floor(h, "marlowe_cellar", "Marlowe Flats, the basement", -1, "floor_concrete", room=(0, 28, 330, 243), sound="boiler")
    cellar.wall(214, 28, 214, 271, (120, 36))
    cellar.put("boiler", 284, 68, 0, (52, 50)).put("coal_pile", 290, 244, PI, (56, 38)).put("workbench", 262, 160, PI / 2, (22, 88), scale=1.0)
    cellar.put("wash_tubs", 44, 256, PI, (56, 20)).put("laundry_line", 130, 214, z=1).put("laundry_line", 110, 238, PI, z=1, scale=.8).put("potbelly", 192, 250, radius=11)
    cellar.put("crate_stack", 28, 96, 0, (28, 28)).put("sacks", 28, 128, radius=12).put("steamer_trunk", 28, 162, 0, (30, 18))
    cellar.put("shelf_hardware", 164, 46, 0, (88, 16), scale=.8).put("crate_stack", 190, 170, 0, (28, 28)).put("barrels", 182, 96, 0, (44, 26), scale=.9)
    cellar.link("marlowe_steam", "maintenance", "iron_door", 236, 44, N, "Go through the iron door", "STEAM MAIN - CITY PROPERTY. Somebody cut the padlock and hung it back on the bar to look shut. Warm air comes through, and a long way off, water.")
    cellar.lamp(110, 60, "ffc27a", .6, 95).lamp(120, 206, "ffd0a0", .75, 115).lamp(284, 100, "ff9a50", .95, 110).lamp(262, 210, "ffc27a", .45, 80)
    cellar.spot("marlowe_boiler", "Look at the boiler", 276, 106, 18)

    h.stairs((A, B), Y, L, N, ("home_hall", "marlowe_second"), ("marlowe_second", "marlowe_third"), ("marlowe_cellar", "home_hall"))

    n = h.node
    n("@street", 0, 23, 274); n("door", 0, 23, 252); n("lobby", 0, 66, 224); n("mail", 0, 100, 237); n("turn0", 0, 113, 176); n("back", 0, 113, 24); n("@yard", 0, 113, -6)
    n("hall0a", 0, 180, 176); n("hall0b", 0, 392, 176); n("hall0c", 0, 462, 176); n("1a_door", 0, 180, 136); n("1a_table", 0, 190, 92); n("1a_bench", 0, 222, 104); n("@1f", 0, 440, 214); n("1f", 0, 440, 186)
    h.way("@street", "door", "lobby", "mail"); h.way("lobby", "turn0", "back", "@yard"); h.way("turn0", "hall0a", "hall0b", "1f", "hall0c"); h.way("1f", "@1f"); h.way("hall0a", "1a_door", "1a_table", "1a_bench")
    h.way("door", "foot0"); h.way("lobby", "foot0"); h.way("head-1", "lobby")
    n("land1", 1, 113, 44); n("turn1", 1, 113, 176); n("front1", 1, 66, 208); n("window1", 1, 44, 232); n("hall1a", 1, 176, 176); n("hall1b", 1, 200, 176); n("hall1c", 1, 286, 176); n("@2c", 1, 176, 214)
    n("2b_door", 1, 200, 136); n("2b_stove", 1, 166, 50); n("2b_table", 1, 210, 92); n("2b_mid", 1, 196, 104)
    h.way("head0", "land1", "turn1", "front1", "window1"); h.way("land1", "foot1"); h.way("head0", "foot1"); h.way("turn1", "hall1a", "hall1b", "hall1c"); h.way("hall1a", "@2c"); h.way("hall1b", "2b_door", "2b_mid", "2b_stove"); h.way("2b_mid", "2b_table")
    n("front2", 2, 92, 220); n("turn2", 2, 113, 176); n("hall2a", 2, 190, 176); n("hall2b", 2, 200, 176); n("hall2c", 2, 372, 176); n("hall2d", 2, 470, 176); n("@3d", 2, 190, 214); n("@3b", 2, 372, 138)
    n("3a_door", 2, 200, 136); n("3a_mid", 2, 206, 104); n("3a_piano", 2, 176, 62); n("3a_couch", 2, 250, 106)
    h.way("head1", "front2", "turn2", "hall2a", "hall2b", "hall2c", "hall2d"); h.way("hall2a", "@3d"); h.way("hall2c", "@3b"); h.way("hall2b", "3a_door", "3a_mid", "3a_piano"); h.way("3a_mid", "3a_couch")
    n("cellar", -1, 116, 64); n("cellar_mid", -1, 113, 120); n("cellar_wash", -1, 110, 222); n("tubs", -1, 46, 234); n("boiler_door", -1, 214, 120); n("boiler", -1, 244, 106); n("coal", -1, 244, 224)
    h.way("foot-1", "cellar", "cellar_mid", "cellar_wash", "tubs"); h.way("cellar_mid", "boiler_door"); n("boiler_in", -1, 238, 124); h.way("boiler_door", "boiler_in", "boiler"); h.way("boiler_in", "coal")

    h.person("hruska", "Frank Hruska", "worker", "Talk to the superintendent",
             (7, 23, [("1a_table", 34, "drink"), ("hall0b", 16, "sweep"), ("lobby", 14, "sweep"), ("boiler", 30, "work"), ("coal", 9, "work"), ("boiler", 14, "work"), ("1a_bench", 30, "work"), ("back", 10, "sweep")]),
             (23, 31, [("1a_table", 90, "drink"), ("boiler", 24, "work"), ("1a_table", 120, "slump")]))
    h.person("kowalczyk", "Mrs. Kowalczyk", "lady", "Talk to your neighbor",
             (6, 23, [("2b_stove", 30, "work"), ("2b_table", 34, "drink"), ("hall1c", 12), ("2b_stove", 22, "work"), ("tubs", 36, "work"), ("cellar_wash", 10, "work"), ("mail", 10)]),
             (23, 30, [("2b_table", 80, "drink"), ("hall1b", 12), ("2b_table", 60, "slump")]), pace=46)
    h.person("lupo", "Vincent Lupo", "patron_man", "Talk to Vincent Lupo",
             (25.5, 44.2, [("3a_piano", 60, "play"), ("3a_couch", 40, "slump"), ("hall2b", 8), ("3a_piano", 50, "play")]),
             (20.2, 25.5, [("@street", 240)]), (0, 48, [("3a_piano", 50, "play"), ("3a_couch", 36, "drink")]))
    h.person("quinn", "Dolores Quinn", "lady", "Talk to the girl from 2C",
             (21.75, 30, [("@street", 240)]), (0, 48, [("@2c", 46), ("window1", 22), ("@2c", 34), ("mail", 12), ("land1", 8)]), pace=74)
    h.person("finch", "Abel Finch", "clerk", "Talk to the man in the hall",
             (8, 18, [("@street", 240)]), (0, 48, [("@3d", 44), ("hall2c", 5), ("hall2a", 5), ("hall2d", 14), ("@3d", 30), ("front2", 24), ("window1", 26)]), pace=44)
    h.person("daley", "Pat Daley", "worker", "Talk to the man coming home",
             (19, 24.4, [("@street", 240)]), (24.4, 30, [("@street", 10), ("lobby", 12, "slump"), ("turn2", 10, "slump"), ("@3b", 200)]), (0, 48, [("@3b", 240)]), pace=40)
    return h, {"19": b19, "20": b20}, [r20], [], []


# ====================================================================== the Evening Ledger

def ledger():
    b = copy.deepcopy(SOURCE["halloran"]["buildings"][33])
    h = House("halloran", 33, b["rect"], "iron")
    b.update(name="The Evening Ledger", label="The Evening Ledger", facade="deco", tint=[1.0, .98, .96, 1.0])
    for f in b["faces"]:
        if f["tex"] == "facades/tenement": f["tex"], f["lit"] = "facades/deco", "facades/deco_lit"
    b["doorways"][0]["lit"] = True
    b["doorways"].append(dict(a=[-2519.0, 1967.0], b=[-2519.0, 1927.0], n=[-1.0, 0.0], lit=True))
    b["items"].append(dict(tex="signs/ledger", lit="", pos=[-2369.0, 1663.0], size=[225.0, 38.0], rot=0.0, lift=0.0))
    b["items"] = [i for i in b["items"] if not (i["tex"] == "roof/chimney" and i["pos"][1] < 1700) and not (i["tex"] == "roof/stair_hut")]
    b["items"].append(dict(tex="roof/stair_hut", lit="", pos=[-2262.0, 1740.0], size=[50.0, 50.0], rot=0.0, lift=18.0))
    A, B, Y, L = 252, 210, 72, 110

    g = Floor(h, "ledger_lobby", "The Evening Ledger", 0, "floor_marble", sound="press")
    g.r["marker"] = "ui/marker_press"
    g.door(N, 150, 36).door(W, 316, 40)
    g.wall(164, 88, 164, 190).wall(0, 190, 300, 190, (187, 34))
    g.put("clerk_counter", 82, 112, 0, (146, 22)).put("switchboard", 84, 178, PI, (40, 14)).put("filing_cabinet", 140, 176, PI, (20, 16)).put("records_shelf", 18, 154, -PI / 2, (14, 60))
    g.put("bench", 20, 52, -PI / 2, (14, 62)).put("noticeboard", 78, 16).put("tall_clock", 118, 15, 0, (16, 12)).put("palm", 276, 24, radius=8).put("bench", 224, 18, 0, (62, 12)).put("rug", 150, 44, z=-1)
    g.put("telephone", 34, 110).put("paper_stack", 128, 110, .2)
    g.put("printing_press", 112, 268, 0, (168, 60)).put("paper_rolls", 36, 217, 0, (54, 36)).put("type_table", 256, 224, 0, (66, 26)).put("type_table", 262, 286, PI / 2, (26, 66))
    g.put("paper_bundles", 100, 350, 0, (38, 26)).put("paper_bundles", 146, 352, .1, (38, 26)).put("hand_truck", 66, 350, .4).put("workbench", 232, 352, PI, (88, 22)).put("potbelly", 282, 330, radius=11)
    g.lamp(96, 50, "fff0cf", 1.05, 150).lamp(84, 118, "ffd9a0", .75, 95).lamp(236, 44, "fff0cf", .8, 110).lamp(187, 140, "ffd9a0", .5, 75)
    g.lamp(60, 262, "e8f0ff", .95, 135).lamp(170, 262, "e8f0ff", .95, 135).lamp(110, 336, "ffd9a0", .7, 110).lamp(256, 300, "ffe6c0", .7, 95)
    g.window(N, 48, 30).window(N, 226, 30).window(W, 60).window(W, 240).window(S, 60).window(S, 180)
    g.person("pell", "Agnes Pell", "lady", 84, 138, -PI / 2).spot("pell", "Talk to the receptionist", 84, 84, 24)
    g.person("brandt", "Otto Brandt", "foreman", 120, 222, PI / 2).spot("brandt", "Talk to the press foreman", 134, 212, 20)
    g.person("hanley", "Bull Hanley", "worker", 46, 320, PI).spot("hanley", "Talk to the man on deliveries", 34, 330, 20)
    g.person("ledger_stereo", "Joe Wozniak", "worker", 228, 268, PI).spot("ledger_stereo", "Talk to the pressman", 214, 258, 18)
    g.spot("ledger_front", "Read the front pages", 78, 38, 20)

    r = Floor(h, "ledger_newsroom", "The Evening Ledger, the newsroom", 1, sound="typing")
    r.wall(206, 0, 206, 26)
    for i, (x, y) in enumerate(((48, 64), (122, 64), (48, 134), (122, 134), (48, 212))):
        r.put("desk", x, y, 0, (68, 30)).put("typewriter", x + (4 if i % 2 else -2), y + 5, z=1).put("chair", x, y + 26, -PI / 2)
        r.put("paper_stack" if i % 2 else "telephone", x + (24 if i % 2 else -25), y - 4, i * .3, z=1)
    r.put("long_table", 116, 290, 0, (116, 40)).put("telephone", 74, 284, z=1).put("telephone", 160, 296, z=1).put("typewriter", 116, 298, z=1).put("chair", 116, 318, -PI / 2)
    r.put("chalkboard", 122, 16).put("wall_map", 48, 15).put("water_cooler", 178, 20, radius=8).put("coat_rack", 188, 46, radius=6)
    for x in (24, 48, 72): r.put("filing_cabinet", x, 352, PI, (20, 16))
    r.put("desk", 252, 300, 0, (68, 30)).put("typewriter", 250, 305, z=1).put("chair", 252, 326, -PI / 2).put("tall_clock", 214, 355, PI, (16, 12)).put("radio", 284, 354, PI, (16, 12)).put("bench", 284, 240, PI / 2, (14, 50), scale=.8)
    r.put("records_shelf", 250, 16, 0, (64, 14)).put("records_shelf", 284, 46, PI / 2, (14, 40), scale=.62).put("filing_cabinet", 218, 17, 0, (20, 16)).put("desk", 150, 352, PI, (60, 24), scale=.85)
    r.lamp(48, 50, "ffe2b0", .8, 95).lamp(122, 50, "ffe2b0", .8, 95).lamp(48, 130, "ffe2b0", .8, 95).lamp(122, 130, "ffe2b0", .8, 95).lamp(48, 208, "ffe2b0", .55, 85).lamp(116, 286, "fff0cf", 1.05, 130).lamp(252, 296, "ffe2b0", .7, 90).lamp(250, 44, "ffd9a0", .65, 80).lamp(230, 212, "ffd9a0", .6, 90)
    for x in (60, 120): r.window(N, x, 34)
    for y in (90, 170, 250): r.window(W, y, 34)
    for x in (110, 190): r.window(S, x, 34)
    r.person("nora", "Nora Keane", "lady", 48, 90, -PI / 2).spot("nora", "Talk to the reporter", 72, 106, 18)
    r.person("ledger_typist", "Ida Dunphy", "lady", 122, 90, -PI / 2).spot("ledger_typist", "Talk to the typist", 146, 106, 16)
    r.person("pruett", "Hal Pruett", "patron_man", 122, 160, -PI / 2).spot("pruett", "Talk to the racing man", 146, 174, 18)
    r.person("marsh", "Sid Marsh", "clerk", 48, 160, -PI / 2).spot("marsh", "Talk to the rewrite man", 72, 178, 16)
    r.person("mccrae", "Walter McCrae", "patron_man", 116, 320, -PI / 2).spot("mccrae", "Talk to the night city editor", 144, 324, 20)
    r.person("abernathy", "Ezra Abernathy", "clerk", 246, 42, PI / 2).spot("abernathy", "Talk to the records man", 238, 56, 18)
    r.spot("ledger_board", "Read the assignments", 124, 32, 14)

    t = Floor(h, "ledger_third", "The Evening Ledger, the editor's floor", 2, "floor_carpet", sound="office")
    t.void(0, 0, 100, 80)
    t.wall(100, 0, 100, 80).wall(0, 80, 164, 80).wall(164, 80, 164, 369, (140, 30), (290, 30)).wall(0, 204, 164, 204).wall(210, 190, 300, 190).wall(210, 190, 210, 369, (250, 30))
    t.put("desk", 138, 46, PI, (68, 30)).put("typewriter", 136, 41, PI, z=1).put("chair", 138, 20, PI / 2).put("filing_cabinet", 214, 18, 0, (20, 16)).put("telephone", 164, 48, z=1)
    t.put("armchair", 272, 24, radius=9).put("palm", 286, 52, radius=8).put("armchair", 272, 104, radius=9).put("side_table", 272, 134, radius=11).put("armchair", 272, 164, radius=9).put("wall_prints", 244, 15, scale=.8)
    t.put("long_table", 84, 142, 0, (92, 32), scale=.8)
    for x in (54, 84, 114): t.put("chair", x, 110, PI / 2).put("chair", x, 174, -PI / 2)
    t.put("tall_clock", 20, 95, 0, (16, 12)).put("chalkboard", 136, 91)
    t.put("desk", 84, 302, 0, (84, 38), scale=1.2).put("telephone", 56, 298, z=1).put("paper_stack", 104, 304, .3, z=1).put("chair", 84, 334, -PI / 2).put("rug", 84, 258, z=-1, scale=1.4).put("portrait", 84, 216)
    t.put("records_shelf", 18, 252, -PI / 2, (14, 60)).put("couch", 130, 224, 0, (50, 16)).put("flag_stand", 24, 350, radius=8).put("safe", 146, 350, PI, (18, 18)).put("palm", 20, 218, radius=8).put("chair", 60, 262, 0).put("chair", 108, 262, PI)
    t.put("desk", 252, 300, 0, (68, 30)).put("typewriter", 254, 305, z=1).put("chair", 252, 326, -PI / 2).put("records_shelf", 254, 201, 0, (64, 14)).put("rug", 252, 254, z=-1).put("coat_rack", 286, 354, radius=6).put("couch", 250, 356, PI, (50, 14), scale=.9)
    t.lamp(138, 34, "ffd9a0", .75, 95).lamp(246, 44, "ffd9a0", .7, 100).lamp(187, 150, "ffcf96", .55, 85).lamp(187, 280, "ffcf96", .55, 85).lamp(84, 138, "fff0cf", .95, 125).lamp(84, 296, "ffdca6", 1.0, 125).lamp(252, 290, "ffd9a0", .75, 100).lamp(272, 134, "ffbd80", .5, 70)
    for y in (140, 260, 320): t.window(W, y, 34)
    for x in (60, 110, 252): t.window(S, x, 34)
    t.window(N, 262, 34)
    t.person("vance", "Eleanor Vance", "lady", 138, 20, PI / 2).spot("vance", "Talk to the editor's secretary", 188, 44, 22)
    t.person("thorne", "Augustus Thorne", "alderman", 84, 334, -PI / 2).spot("thorne", "Talk to the editor", 84, 270, 24)
    t.person("webb", "Cornelius Webb", "patron_man", 252, 326, -PI / 2).spot("webb", "Talk to the leader writer", 252, 274, 20)
    t.person("whitcomb", "Royce Whitcomb", "clerk", 54, 174, -PI / 2).spot("whitcomb", "Talk to the business manager", 72, 186, 18)
    t.person("lorne", "Ada Lorne", "patron_woman", 114, 110, PI / 2).spot("lorne", "Talk to the society editor", 132, 102, 16)
    t.quiet("ledger_publisher", "The publisher's office", 52, 80, N, ["OWNER - PRIVATE. Mr. Ashcombe's in Palm Beach. Mr. Ashcombe has been in Palm Beach since the crash.", "Locked, and dusted once a week all the same."], lit=False)

    c = Floor(h, "ledger_cellar", "The Evening Ledger, the paper store", -1, "floor_concrete", room=(0, 28, 300, 341), sound="press_below")
    for x, y, q in ((42, 66, 0), (104, 64, 0), (42, 118, 0), (104, 116, 0), (52, 190, .1), (116, 186, 0)): c.put("paper_rolls", x, y, q, (54, 36))
    c.put("crate_stack", 271, 100, 0, (28, 28)).put("crate_stack", 272, 138, 0, (28, 28)).put("barrels", 262, 222, 0, (46, 28)).put("workbench", 220, 350, PI, (88, 22)).put("boiler", 60, 322, PI, (52, 50)).put("coal_pile", 128, 342, PI, (56, 36)).put("hand_truck", 170, 222, .3).put("freight_crates", 262, 300, PI / 2, (40, 56))
    c.link("ledger_freight", "freight", "iron_door", 19, 246, W, "Go through the iron door", "FREIGHT TUNNEL - KEEP LOCKED. It isn't. The rails come right up to the sill and run on into the dark, forty feet under the street. A cold draught, and it smells of river.")
    c.lamp(187, 90, "ffc27a", .6, 100).lamp(80, 92, "ffc27a", .6, 110).lamp(190, 230, "ffd0a0", .75, 115).lamp(60, 280, "ff9a50", .8, 90).lamp(210, 320, "ffc27a", .55, 90)

    h.stairs((A, B), Y, L, S, ("ledger_lobby", "ledger_newsroom"), ("ledger_newsroom", "ledger_third"), ("ledger_cellar", "ledger_lobby"))
    n = h.node
    n("@street", 0, 150, -4); n("door", 0, 150, 24); n("lobby", 0, 184, 44); n("pass0", 0, 187, 100); n("press_door", 0, 187, 190); n("press_a", 0, 190, 214); n("press_ab", 0, 208, 226); n("press_b", 0, 208, 314); n("press_c", 0, 140, 318); n("load", 0, 60, 318); n("@load", 0, -6, 316)
    h.way("@street", "door", "lobby", "pass0", "press_door", "press_a", "press_ab", "press_b", "press_c", "load", "@load"); h.way("lobby", "foot0"); h.way("lobby", "head-1")
    n("land1", 1, 240, 212); n("slot_e", 1, 190, 250); n("slot", 1, 190, 296); n("aisle1", 1, 184, 176); n("aisle2", 1, 184, 98); n("copy_a", 1, 88, 98); n("copy_b", 1, 88, 178); n("files", 1, 90, 332)
    h.way("head0", "land1", "slot_e", "slot"); h.way("land1", "foot1"); h.way("head0", "foot1"); h.way("slot_e", "aisle1", "aisle2", "copy_a"); h.way("aisle1", "copy_b"); n("slot_s", 1, 188, 330); h.way("slot", "slot_s", "files")
    n("land2", 2, 190, 60); n("corr2a", 2, 188, 140); n("corr2b", 2, 187, 290); n("ed_door", 2, 150, 290); n("ed", 2, 136, 264); n("meet", 2, 150, 140); n("webb_door", 2, 187, 250); n("webb_in", 2, 228, 262)
    h.way("head1", "land2", "corr2a", "webb_door", "corr2b", "ed_door", "ed"); h.way("corr2a", "meet"); h.way("webb_door", "webb_in")
    n("cell_a", -1, 190, 206); n("cell_b", -1, 150, 246); n("cell_c", -1, 84, 152); h.way("foot-1", "cell_a", "cell_b"); n("cell_d", -1, 160, 152); h.way("cell_a", "cell_d", "cell_c")
    h.person("skip", "Skip", "boy", "Stop the copy boy",
             (0, 48, [("copy_a", 5), ("slot", 6), ("ed", 8), ("slot", 5), ("copy_b", 6), ("slot", 4), ("press_a", 9), ("slot", 7), ("webb_in", 6), ("files", 8)]), pace=92)
    h.person("wojcik", "Stan Wojcik", "worker", "Talk to the paper handler",
             (0, 48, [("press_a", 18, "work"), ("cell_c", 16, "work"), ("press_c", 16, "work"), ("load", 14, "work"), ("cell_b", 12, "work")]), pace=50)
    h.person("ledger_stringer", "a stringer", "patron_man", "Talk to the man with the notebook",
             (19, 27, [("@street", 50), ("aisle2", 16), ("slot", 14, "talk"), ("@street", 70)]), (0, 48, [("@street", 240)]), pace=66)
    props = [dict(kind="props/canopy_ledger", pos=[-2369.0, 1617.0], rot=0.0, height=30.0)]
    return h, {"33": b}, [], [33], props


# ====================================================================== the Hotel Bohemia

def bohemia():
    b = copy.deepcopy(SOURCE["market"]["buildings"][23])
    h = House("market", 23, b["rect"], "carpet")
    A, B, Y, L = 10, 52, 72, 110
    old, up = source("market", "bohemia"), source("market", "bohemia_upstairs")
    who = {p["id"]: p for p in old["people"]}
    ask = {s["id"]: s["prompt"] for s in old["spots"] + up["spots"]}

    g = Floor(h, "bohemia", old["name"], 0, "floor_carpet", sound="bohemia")
    g.r["marker"] = old["marker"]
    g.door(N, 70)
    def person(f, id, x, y, facing): f.person(id, who[id]["name"], who[id]["look"].split("/")[1], x, y, facing)
    def spot(f, id, x, y, radius): f.spot(id, ask[id], x, y, radius)
    g.wall(158, 0, 158, 248, (98, 36)).wall(206, 156, 340, 156).wall(206, 156, 206, 248, (200, 32))
    g.put("rug", 124, 104, PI / 2, z=-1).put("desk", 112, 198, 0, (68, 24)).put("telephone", 136, 198, z=1).put("bench", 120, 20, 0, (62, 12)).put("coat_rack", 20, 22, radius=6).put("palm", 144, 50, radius=8).put("mailboxes", 112, 238, PI)
    g.put("couch", 206, 22, 0, (50, 14), scale=1.1).put("side_table", 246, 22, radius=10).put("piano", 300, 34, 0, (40, 30)).put("rug", 236, 72, z=-1, scale=1.25).put("table_club", 262, 118, radius=17)
    g.put("chair", 240, 118, PI / 2).put("chair", 284, 118, -PI / 2).put("armchair", 318, 84, -PI / 2, radius=9).put("radio", 326, 138, 0, (14, 12)).put("palm", 178, 228, radius=8).put("smoke", 264, 112, z=11)
    g.put("desk", 282, 202, 0, (64, 26)).put("safe", 320, 172, 0, (18, 18)).put("filing_cabinet", 222, 236, 0, (18, 14)).put("portrait", 282, 238)
    g.lamp(110, 60, "ffc78c", .95, 150).lamp(112, 190, "ffd9a0", .7, 85).lamp(240, 84, "ff8f78", .95, 165).lamp(282, 196, "ffd999", .75, 95).lamp(182, 200, "ffa070", .45, 70)
    g.window(N, 20).window(N, 130).window(N, 230).window(W, 40)
    person(g, "gus", 112, 222, -PI / 2); person(g, "odette", 282, 226, -PI / 2); person(g, "lottie", 206, 24, PI / 2); person(g, "mae", 262, 36, 0); person(g, "clara", 240, 118, 0); person(g, "malloy", 284, 118, PI)
    spot(g, "gus", 122, 168, 24); spot(g, "odette", 282, 176, 20); spot(g, "lottie", 206, 50, 18); spot(g, "mae", 258, 60, 16); spot(g, "clara", 232, 94, 18); spot(g, "malloy", 292, 94, 18)

    s = Floor(h, "bohemia_upstairs", "Hotel Bohemia, second floor", 1, "floor_carpet", sound="bohemia_up")
    s.void(136, 0, 204, 100).void(136, 148, 102, 100)
    s.wall(136, 0, 136, 100).wall(136, 100, 340, 100).wall(136, 148, 136, 248).wall(136, 148, 340, 148, (268, 28)).wall(238, 148, 238, 248)
    s.put("palm", 22, 26, radius=7).put("bench", 60, 20, 0, (56, 12), scale=.85).put("wall_prints", 236, 109).put("rug", 66, 214, z=-1, scale=.9).put("armchair", 24, 230, radius=9).put("side_table", 52, 234, radius=9, scale=.8).put("wall_prints", 320, 109, scale=.55)
    s.put("bed", 320, 204, 0, (32, 58)).put("wardrobe", 254, 224, -PI / 2, (22, 42)).put("steamer_trunk", 292, 234, 0, (32, 18)).put("side_table", 300, 170, radius=9, scale=.75).put("rug", 280, 196, z=-1, scale=.7)
    s.lamp(62, 214, "ffd9a0", .75, 100).lamp(113, 40, "ffae78", .6, 90).lamp(170, 124, "ffae78", .65, 90).lamp(290, 124, "ffae78", .6, 85).lamp(290, 192, "ffcc99", .7, 80)
    s.window(S, 40).window(S, 96).window(S, 286).window(N, 60)
    spot(s, "bohemia_room_1", 166, 118, 13); spot(s, "bohemia_room_2", 304, 118, 13); spot(s, "bohemia_room_3", 204, 130, 13)
    s.r["quiet"] += [dict(id="", name=n, pos=s.at(x, y), side=list(d), width=26, lit=lit, lines=[], sounds=[]) for n, x, y, d, lit in (("1", 166, 100, N, True), ("2", 304, 100, N, True), ("3", 204, 148, S, False))]
    s.person("tibbs", "Harold Tibbs", "patron_man", 280, 192, PI).spot("tibbs", "Talk to the man in Room 4", 266, 176, 18)

    t = Floor(h, "bohemia_third", "Hotel Bohemia, third floor", 2, "floor_carpet", sound="bohemia_up")
    t.void(136, 148, 204, 100)
    t.wall(136, 0, 136, 100).wall(136, 100, 340, 100, (176, 28), (290, 28)).wall(238, 0, 238, 100).wall(136, 148, 136, 248).wall(136, 148, 340, 148)
    t.put("bed", 218, 44, 0, (32, 56)).put("wardrobe", 160, 20, 0, (44, 22)).put("chair", 152, 62, PI / 2).put("rug", 180, 64, z=-1, scale=.8).put("steamer_trunk", 152, 84, 0, (28, 16), scale=.85)
    t.put("bed", 320, 44, 0, (32, 56)).put("wardrobe", 264, 20, 0, (44, 22)).put("side_table", 296, 22, radius=9, scale=.75).put("rug", 282, 62, z=-1, scale=.8).put("chair", 252, 62, PI / 2)
    t.put("cabinet", 28, 96, 0, (30, 24)).put("cabinet", 28, 126, 0, (30, 24)).put("sacks", 28, 160, radius=12).put("bench", 60, 236, PI, (56, 12), scale=.85).put("palm", 118, 232, radius=7).put("wall_prints", 238, 109)
    t.lamp(113, 40, "ffd9a0", .7, 100).lamp(60, 214, "ffae78", .5, 80).lamp(190, 124, "ffae78", .6, 90).lamp(300, 124, "ffae78", .5, 80).lamp(188, 50, "ffcc99", .7, 80).lamp(290, 50, "ffcc99", .45, 70)
    t.window(N, 188).window(N, 290).window(S, 60).window(N, 60)
    t.person("irina", "Irina Volkova", "patron_woman", 176, 56, PI / 2).spot("irina", "Talk to the woman in Room 5", 176, 80, 18)
    spot(t, "bohemia_room_6", 206, 130, 13)
    t.r["quiet"].append(dict(id="", name="6", pos=t.at(206, 148), side=list(S), width=26, lit=True, lines=[], sounds=[]))
    t.quiet("bohemia_linen", "The linen room", 300, 148, S, ["Shelves of sheets, and Bridie has counted them. It's locked between rounds."], lit=False)

    c = Floor(h, "bohemia_cellar", "Hotel Bohemia, the cellar", -1, "floor_concrete", room=(0, 28, 340, 220), sound="boiler")
    c.wall(216, 28, 216, 248, (204, 36))
    c.put("wine_rack", 150, 45, 0, (68, 14)).put("wine_rack", 126, 100, 0, (68, 14)).put("barrels", 188, 102, 0, (44, 26)).put("crate_stack", 28, 96, 0, (28, 28)).put("crate_stack", 28, 130, 0, (28, 28)).put("sacks", 28, 164, radius=12)
    c.put("boiler", 300, 70, 0, (52, 50)).put("coal_pile", 244, 60, -PI / 2, (36, 54), scale=.95).put("wash_tubs", 300, 234, PI, (56, 20)).put("laundry_line", 276, 184, z=1, scale=.9).put("workbench", 60, 236, PI, (88, 20))
    c.put("wine_rack", 166, 150, 0, (68, 14))
    c.link("bohemia_arch", "smuggling", "bricked_arch", 19, 198, W, "Squeeze through the arch", "Old brick in an older arch, the mortar two different colors - and the bottom of it pulled out again and stacked to one side. Beyond, the ice company's tunnel goes off under the street.")
    c.lamp(120, 62, "ffc27a", .6, 100).lamp(110, 206, "ffd0a0", .7, 105).lamp(300, 104, "ff9a50", .9, 100).lamp(276, 206, "ffc27a", .5, 80)
    c.spot("bohemia_bottles", "Look at the racks", 126, 120, 18)

    h.stairs((A, B), Y, L, S, ("bohemia", "bohemia_upstairs"), ("bohemia_upstairs", "bohemia_third"), ("bohemia_cellar", "bohemia"))
    n = h.node
    n("@street", 0, 70, -4); n("door", 0, 70, 24); n("lobby", 0, 112, 44); n("desk", 0, 118, 160); h.way("@street", "door", "lobby", "desk"); h.way("door", "foot0"); h.way("lobby", "head-1"); h.way("door", "head-1")
    n("land1", 1, 113, 208); n("corr1", 1, 113, 124); n("corr1b", 1, 166, 124); n("corr1c", 1, 204, 124); n("corr1d", 1, 304, 124); n("@1", 1, 166, 88); n("@2", 1, 304, 88); n("@3", 1, 204, 160)
    h.way("head0", "land1", "corr1", "corr1b", "corr1c", "corr1d"); h.way("head0", "foot1"); h.way("land1", "foot1"); h.way("corr1b", "@1"); h.way("corr1c", "@3"); h.way("corr1d", "@2")
    n("land2", 2, 113, 44); n("corr2", 2, 113, 124); n("corr2b", 2, 206, 124); n("corr2c", 2, 290, 124); n("corr2d", 2, 300, 130); n("@linen", 2, 300, 160); n("7_in", 2, 290, 78)
    h.way("head1", "land2", "corr2", "corr2b", "corr2c", "corr2d", "@linen"); h.way("corr2c", "7_in")
    n("cell_a", -1, 112, 208); n("cell_b", -1, 216, 204); n("cell_c", -1, 290, 206); n("cell_d", -1, 106, 124); h.way("foot-1", "cell_a", "cell_b", "cell_c"); h.way("cell_a", "cell_d"); n("cell_e", -1, 262, 110); n("cell_be", -1, 242, 200); h.way("cell_b", "cell_be", "cell_e")
    h.person("bridie", "Bridie Nolan", "lady", "Talk to the chambermaid",
             (0, 48, [("@linen", 14), ("7_in", 26, "work"), ("corr1b", 9, "work"), ("@3", 40), ("cell_c", 34, "work"), ("@linen", 30), ("corr2b", 10, "work")]), pace=62)
    h.person("riley", "Tom Riley", "worker", "Talk to the porter",
             (0, 48, [("lobby", 40, "lean"), ("cell_d", 16, "work"), ("desk", 12, "talk"), ("corr1d", 8), ("lobby", 36, "lean"), ("cell_e", 20, "work")]), pace=56)
    h.person("bohemia_guest", "a guest", "patron_man", "Talk to the guest",
             (20, 28, [("@street", 46), ("desk", 10, "talk"), ("@2", 90), ("@street", 80)]), (0, 48, [("@2", 240)]), pace=52)
    return h, {"23": b}, [], [], []


# ====================================================================== U007: the subway's halls on the street

def station(district, index, key, name, door, line_y, flight, lower, board_x):
    """A street hall over a subway station: the agent's booth, the turnstiles, the stairs down. Below it the station is the
    subway's own (Tools/map/below.py): the flight's lower end is a room of that network, not of this building."""
    b = copy.deepcopy(SOURCE[district]["buildings"][index])
    h = House(district, index, b["rect"], "iron")
    w, hh = b["rect"][2], b["rect"][3]
    for d in b["doorways"]: d["lit"] = True
    b["items"] = [i for i in b["items"] if i["tex"] != "roof/skylight"]
    b["items"].append(dict(tex=f"signs/subway_{key}", lit="", pos=[b["rect"][0] + w / 2, b["rect"][1] + 30.0], size=[210.0, 34.0], rot=0.0, lift=0.0))
    g = Floor(h, f"station_{key}", name, 0, "floor_platform", sound="station")
    g.r["marker"] = "ui/marker_subway"
    dw = 28 if key == "halloran" else 36
    g.door(N, door, dw)
    gap = dw / 2 + 2
    g.wall(0, line_y, door - gap, line_y).wall(door + gap, line_y, w, line_y)
    g.gate(door, line_y, S, 2 * gap)
    g.put("turnstile", door - gap - 9, line_y, z=5).put("turnstile", door + gap + 9, line_y, z=5)
    g.put("ticket_booth", 24, line_y - 44, -PI / 2, (34, 62))
    g.person(f"agent_{key}", "the ticket agent", "clerk", 15, line_y - 44, 0).spot(f"agent_{key}", "Talk to the ticket agent", 58, line_y - 44, 20)
    g.put(f"sign_{key}", board_x, 14, scale=.72)
    g.put("sign_out", 60, line_y + 9, z=5, scale=.8).put("sign_trains", w - 60, line_y + 9, z=5, scale=.8)
    fx, fy, fw, fh, rise = flight
    g.flight(fx, fy, fw, fh, rise, lower, f"station_{key}", "iron")
    g.lamp(door, line_y / 2, "fff0cf", 1.0, 150).lamp(w / 2, (line_y + hh) / 2, "fff0cf", .95, 150).lamp(fx + fw / 2, fy + fh / 2, "ffe6c0", .7, 110)
    g.window(N, 40).window(N, w - 40)
    return g, h, b


def station_marlowe():
    g, h, b = station("riverside", 27, "marlowe", "Marlowe Avenue Station", 150, 110, (210, 124, 38, 110, S), "subway_marlowe_mezz", 222)
    g.put("bench", 24, 190, -PI / 2, (14, 62)).put("bench", 120, 252, PI, (62, 12)).put("tall_clock", 288, 140, PI / 2, (12, 16)).put("noticeboard", 90, 262, PI)
    return h, {"27": b}, [], [27], []


def station_halloran():
    g, h, b = station("halloran", 22, "halloran", "Halloran Square Station", 129.5, 100, (100, 170, 110, 38, W), "subway_halloran_mezz", 198)
    g.put("bench", 236, 140, PI / 2, (14, 62)).put("bench", 150, 252, PI, (62, 12)).put("noticeboard", 60, 262, PI)
    return h, {"22": b}, [], [22], []


def station_market():
    g, h, b = station("market", 24, "market", "Market Street Station", 107.5, 96, (150, 104, 38, 110, S), "subway_market_mezz", 190)
    g.put("bench", 24, 172, -PI / 2, (14, 62)).put("bench", 236, 150, PI / 2, (14, 62)).put("noticeboard", 90, 238, PI)
    return h, {"24": b}, [], [24], []


# ====================================================================== checks

def solids(floor, all_rects, upper_of):
    """Boxes (centre, half size, angle) and circles, as Room makes them."""
    r, boxes, rounds = floor.r, [], []
    x0, y0, w, h = r["room"]
    def add(x, y, w, h):
        if w > .01 and h > .01: boxes.append((x + w / 2, y + h / 2, w / 2, h / 2, 0.0))
    def split(x, y, w, h, across, gaps):
        start, end = (x, x + w) if across else (y, y + h)
        c = start
        for a, b in sorted(gaps) + [(end, end)]:
            a = min(max(a, start), end)
            if a > c + .01: add(c, y, a - c, h) if across else add(x, c, w, a - c)
            c = max(c, min(max(b, start), end))
    for side, box in ((N, (x0, y0, w, WALL)), (S, (x0, y0 + h - WALL, w, WALL)), (W, (x0, y0, WALL, h)), (E, (x0 + w - WALL, y0, WALL, h))):
        split(*box, side[0] == 0, [(d["at"] - d["width"] / 2, d["at"] + d["width"] / 2) for d in r["doors"] if tuple(d["side"]) == side])
    for p in r["partitions"]:
        ax, ay, bx, by = *p["a"], *p["b"]
        gaps = [(p["door_at"] - p["door_width"] / 2, p["door_at"] + p["door_width"] / 2)] if "door_at" in p else []
        split(min(ax, bx) - 4, min(ay, by) - 4, abs(bx - ax) + 8, abs(by - ay) + 8, abs(ay - by) < .01, gaps)
    for v in r["voids"]:
        c = (v[0] + v[2] / 2, v[1] + v[3] / 2)
        if not any(o != r["room"] and o[0] < c[0] < o[0] + o[2] and o[1] < c[1] < o[1] + o[3] for o in all_rects): add(*v)
    for f in r["flights"]:
        fx, fy, fw, fh = f["rect"]
        shut = f["rise"] if f["lower"] == r["id"] else [-v for v in f["rise"]]     # the end one cannot walk in at, as Room.Rails
        if abs(f["rise"][1]) > .5:
            add(fx - 2, fy, 2, fh); add(fx + fw, fy, 2, fh)
            add(fx, fy if shut[1] < 0 else fy + fh - 3, fw, 3)
        else:
            add(fx, fy - 2, fw, 2); add(fx, fy + fh, fw, 2)
            add(fx if shut[0] < 0 else fx + fw - 3, fy, 3, fh)
    for f in r["furniture"]:
        if "box" in f: boxes.append((*f["pos"], f["box"][0] / 2, f["box"][1] / 2, f.get("rot", 0)))
        elif "radius" in f: rounds.append((*f["pos"], f["radius"]))
    return boxes, rounds


def blocked(x, y, boxes, rounds, radius):
    for cx, cy, hw, hh, a in boxes:
        dx, dy = x - cx, y - cy
        if a:
            c, s = math.cos(-a), math.sin(-a)
            dx, dy = dx * c - dy * s, dx * s + dy * c
        qx, qy = max(abs(dx) - hw, 0), max(abs(dy) - hh, 0)
        if qx * qx + qy * qy < radius * radius: return True
    return any((x - cx) ** 2 + (y - cy) ** 2 < (r + radius) ** 2 for cx, cy, r in rounds)


def check(h):
    bad = []
    by_level = {}
    for f in h.floors: by_level.setdefault(f.level, []).append(f)
    made = {f.id: solids(f, [o.r["room"] for o in by_level[f.level]], None) for f in h.floors}
    for level, floors in sorted(by_level.items()):
        boxes = sum((made[f.id][0] for f in floors), []); rounds = sum((made[f.id][1] for f in floors), [])
        # where to begin: at the foot or the head of a flight
        starts = []
        for f in floors:
            for fl in f.r["flights"]:
                x, y, w, hh = fl["rect"]
                rx, ry = fl["rise"]
                half = (w if abs(rx) > .5 else hh) / 2
                k = -(half + 13) if fl["lower"] == f.id else half + 13    # beyond the foot from below, beyond the head from above
                starts.append((x + w / 2 + rx * k, y + hh / 2 + ry * k, fl))
        assert starts, f"{level}: no stairs"
        # a way counts when Danny gets through it with room to spare: 3 px more than he needs, as the smoke run's 8 px flood does
        step, seen, queue = 4, set(), [(round(starts[0][0] / 4), round(starts[0][1] / 4))]
        if blocked(starts[0][0], starts[0][1], boxes, rounds, 8.6): bad.append(f"{floors[0].id}: the first flight's landing is blocked")
        rects = [f.r["room"] for f in floors]
        seen.add(queue[0])
        while queue:
            i, j = queue.pop()
            for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
                if (a, b) in seen: continue
                x, y = a * step, b * step
                if not any(r[0] - 6 < x < r[0] + r[2] + 6 and r[1] - 6 < y < r[1] + r[3] + 6 for r in rects) or blocked(x, y, boxes, rounds, 10.1): continue
                seen.add((a, b)); queue.append((a, b))
        free = [(a * step, b * step) for a, b in seen]
        near = lambda x, y, r: any((a - x) ** 2 + (b - y) ** 2 < r * r for a, b in free)
        for x, y, fl in starts:
            if not near(x, y, 6): bad.append(f"{floors[0].id}: a flight cannot be reached at {x - h.rect[0]:.0f},{y - h.rect[1]:.0f}")
        for f in floors:
            for s in f.r["spots"]:
                if not near(*s["pos"], s["radius"] - 2): bad.append(f"{f.id}: {s['id']} cannot be reached")
                if any(b[0] < s["pos"][0] < b[0] + b[2] and b[1] < s["pos"][1] < b[1] + b[3] for b in f.r["voids"]): bad.append(f"{f.id}: {s['id']} is in a void")
            for q in f.r["quiet"] + f.r["links"]:
                x, y = q["pos"][0] - q["side"][0] * 16, q["pos"][1] - q["side"][1] * 16
                if not near(x, y, 10): bad.append(f"{f.id}: {q['id'] or q['name']} cannot be reached")
            for d in f.r["doors"]:
                rx, ry, rw, rh = f.r["room"]
                sx, sy = d["side"]
                x, y = (d["at"], ry + 20 if sy < 0 else ry + rh - 20) if sy else (rx + 20 if sx < 0 else rx + rw - 20, d["at"])
                if not near(x, y, 7): bad.append(f"{f.id}: the door at {d['at'] - h.rect[0 if sy else 1]:.0f} cannot be reached")
            for p in f.r["people"]:
                if not any(True for _ in [0]): pass
                x, y, w, hh = f.r["room"]
                if not (x < p["pos"][0] < x + w and y < p["pos"][1] < y + hh): bad.append(f"{f.id}: {p['id']} stands outside")
        f0 = floors[0]
        f0.free = free
    # the rounds
    for a, b in h.ways:
        (la, xa, ya), (lb, xb, yb) = h.nodes[a], h.nodes[b]
        if la != lb: continue
        boxes = sum((made[f.id][0] for f in by_level[la]), []); rounds = sum((made[f.id][1] for f in by_level[la]), [])
        if a.startswith("@") or b.startswith("@"): continue
        n = max(2, int(math.hypot(xb - xa, yb - ya) / 3))
        for k in range(n + 1):
            x, y = h.rect[0] + xa + (xb - xa) * k / n, h.rect[1] + ya + (yb - ya) * k / n
            if blocked(x, y, boxes, rounds, 6):
                bad.append(f"the way {a} - {b} runs into something at {x - h.rect[0]:.0f},{y - h.rect[1]:.0f}")
                break
    # everybody can get from every stop of theirs to every other
    near = {k: set() for k in h.nodes}
    for a, b in h.ways:
        near[a].add(b); near[b].add(a)
    for p in h.folk:
        stops = {s["node"] for m in p["modes"] for s in m["stops"]}
        assert stops <= set(h.nodes), stops - set(h.nodes)
        seen, queue = set(), [next(iter(stops))]
        while queue:
            k = queue.pop()
            if k in seen: continue
            seen.add(k); queue += near[k]
        if not stops <= seen: bad.append(f"{p['id']} cannot get to {stops - seen}")
    return bad


# ====================================================================== pictures

def draw(h, folder):
    from PIL import Image, ImageDraw
    art, Z = {}, 2
    def sprite(kind):
        if kind not in art: art[kind] = Image.open(os.path.join(RES, "Art", kind + ".png")).convert("RGBA")
        return art[kind]
    for f in h.floors:
        r = f.r
        bx, by, bw, bh = h.rect
        im = Image.new("RGBA", (int(bw * Z) + 80, int(bh * Z) + 80), (30, 27, 26, 255)); d = ImageDraw.Draw(im)
        P = lambda x, y: ((x - bx) * Z + 40, (y - by) * Z + 40)
        x, y, w, hh = r["room"]
        tile = sprite(r["floor"]); size = int(SPECS[r["floor"]].get("tile_world_size", 128) * Z)
        tile = tile.resize((size, size))
        fl = Image.new("RGBA", (int(w * Z), int(hh * Z)))
        for i in range(0, fl.width, size):
            for j in range(0, fl.height, size): fl.paste(tile, (i, j))
        im.paste(fl, tuple(int(v) for v in P(x, y)))
        for v in r["voids"]: d.rectangle([*P(v[0], v[1]), *P(v[0] + v[2], v[1] + v[3])], fill=(44, 40, 40, 255))
        for q in r["flights"]:
            fx, fy, fw, fh = q["rect"]; lower = q["lower"] == r["id"]
            for k in range(11):
                t = k / 11
                up = t if q["rise"][1] > 0 else 1 - t
                c = int(90 + 120 * up) if lower else int(150 * up + 12)
                d.rectangle([*P(fx, fy + fh * t), *P(fx + fw, fy + fh * (t + 1 / 11))], fill=(c, int(c * .85), int(c * .7), 255), outline=(20, 16, 14))
            d.text(P(fx + 8, fy + fh / 2), "UP" if lower else "DOWN", fill="yellow")
        for it in sorted(r["furniture"], key=lambda i: i.get("z", 0)):
            if it["kind"].endswith("smoke"): continue
            s = sprite(it["kind"]); dw, dh = SPECS[it["kind"]]["display_size"]; k = it.get("scale", 1)
            s = s.resize((max(1, int(dw * k * Z)), max(1, int(dh * k * Z)))).rotate(-math.degrees(it.get("rot", 0)), expand=True)
            px, py = P(*it["pos"]); im.alpha_composite(s, (max(0, int(px - s.width / 2)), max(0, int(py - s.height / 2))))
        boxes, rounds = solids(f, [o.r["room"] for o in h.floors if o.level == f.level], None)
        for cx, cy, hw, hh2, a in boxes:
            if a: continue
            if hw * 2 <= 8.1 or hh2 * 2 <= 8.1: d.rectangle([*P(cx - hw, cy - hh2), *P(cx + hw, cy + hh2)], fill=(84, 64, 50, 255))
        for q in r["windows"]:
            sx, sy = q["side"]; a = q["at"]
            if sy: yy = y + 2 if sy < 0 else y + hh - 6; d.rectangle([*P(a - q["width"] / 2, yy), *P(a + q["width"] / 2, yy + 4)], fill=(130, 170, 200, 255))
            else: xx = x + 2 if sx < 0 else x + w - 6; d.rectangle([*P(xx, a - q["width"] / 2), *P(xx + 4, a + q["width"] / 2)], fill=(130, 170, 200, 255))
        for q in r["quiet"]: px, py = P(*q["pos"]); d.ellipse([px - 6, py - 6, px + 6, py + 6], fill=(220, 150, 60) if q["lit"] else (90, 90, 90)); d.text((px + 8, py - 6), q["name"], fill="white")
        for s in r["spots"]: px, py = P(*s["pos"]); e = s["radius"] * Z; d.ellipse([px - e, py - e, px + e, py + e], outline=(255, 235, 150)); d.text((px - 10, py), s["id"][:14], fill=(255, 235, 150))
        for p in r["people"]: px, py = P(*p["pos"]); d.ellipse([px - 18, py - 18, px + 18, py + 18], outline="cyan", width=2); d.line([px, py, px + 18 * math.cos(p["facing"]), py + 18 * math.sin(p["facing"])], fill="cyan", width=2)
        for a, b in h.ways:
            (la, xa, ya), (lb, xb, yb) = h.nodes[a], h.nodes[b]
            if f.level in (la, lb): d.line([*P(bx + xa, by + ya), *P(bx + xb, by + yb)], fill=(120, 230, 120, 255), width=1)
        for k, (lv, xa, ya) in h.nodes.items():
            if lv == f.level: px, py = P(bx + xa, by + ya); d.ellipse([px - 3, py - 3, px + 3, py + 3], fill=(120, 230, 120))
        d.text((6, 6), f"{f.id}  level {f.level}  {r['name']}", fill="white")
        im.convert("RGB").save(os.path.join(folder, f.id + ".png"))


def main():
    out, people, bad = {}, [], []
    for make in (marlowe, ledger, bohemia, station_marlowe, station_halloran, station_market):
        h, buildings, rooms, drop, props = make()
        bad += [f"{h.district}: {b}" for b in check(h)]
        if "--draw" in sys.argv: draw(h, sys.argv[sys.argv.index("--draw") + 1])
        o = out.setdefault(h.district, dict(buildings={}, rooms=[], drop=[], props=[], interiors=[]))
        o["buildings"].update(buildings); o["rooms"] += rooms; o["drop"] += drop; o["props"] += props; o["interiors"] += [f.r for f in h.floors]
        if not h.folk: continue
        people.append(dict(hall=next(f.id for f in h.floors if f.level == 0), nodes={k: dict(level=v[0], x=v[1], y=v[2]) for k, v in h.nodes.items()}, ways=h.ways, folk=h.folk))
    for b in bad: print("BAD", b)
    if bad: sys.exit(1)
    out["households"] = people
    path = os.path.join(DATA, "storeys.json")
    with open(path, "w", encoding="utf-8", newline="\n") as f: f.write(json.dumps(out, separators=(",", ":")))
    print("ok:", sum(len(v["interiors"]) for k, v in out.items() if k != "households"), "floors and flats,", sum(len(p["folk"]) for p in people), "people on their rounds,", os.path.getsize(path), "bytes")


if __name__ == "__main__": main()
