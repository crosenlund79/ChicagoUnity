"""U007: the city under the streets, set out here and written to Resources/Data/below.json.

Three networks, each a building with no street floor of its own: the Riverside sewers (with the steam main behind Marlowe
Flats), the old freight tunnel under Garrity Street (from the Evening Ledger to the Hotel Bohemia), and the subway (three
stations, Marlowe Avenue - Halloran Square - Market Street). A network's rooms are floors as in storeys.py; where two of
them meet edge to edge an arch is cut in both walls.

Unlike storeys.json everything here is in the FINAL layout (after Widening): the tunnels lie under the widened streets.
Where a network meets a building (the cellar doors, the station halls' stairs), the building's side is read from
storeys.json and moved as Widening moves its block, so the two sides meet exactly.

    python Tools/map/below.py                  # checks everything, writes the data (run storeys.py first)
    python Tools/map/below.py --draw folder    # also draws every level of every network

The checks: every room, spot, ladder, door and flight of a network level can be walked to from every other.
"""
import json, math, os, sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import storeys as S
from storeys import N, E, W, PI, WALL, blocked, solids

SS = (0, 1)
# Under the street the game keeps its tunnels this far south, out of the street's way: nothing up there touches them, and
# nothing down here is drawn while Danny is on the street. Everything else in this file is where it lies under the city.
DEEP = 16000
LAYOUT = json.load(open(os.path.join(HERE, "layout.json"), encoding="utf-8"))
STOREYS = json.load(open(os.path.join(S.DATA, "storeys.json"), encoding="utf-8"))
HARBOR = S.load("harbor")                 # run harbor.py first
SIDE = {N: 0.0, E: PI / 2, SS: PI, W: -PI / 2}


def shift(district, index):
    """How far Widening moved a building's block: the layout's final rect against the original's."""
    k = 0
    for name in ("riverside", "halloran", "yards", "market", "terrace"):
        for i, b in enumerate(S.load(name)["buildings"]):
            if name == district and i == index:
                f = LAYOUT["buildings"][k]["rect"]
                return round(f[0] - b["rect"][0], 3), round(f[1] - b["rect"][1], 3)
            k += 1
    raise KeyError((district, index))


def plan(district, id):
    """A floor of storeys.json, moved to the final layout."""
    r = next(r for r in STOREYS[district]["interiors"] if r["id"] == id)
    dx, dy = shift(district, r["building"])
    move = lambda p: [round(p[0] + dx, 3), round(p[1] + dy, 3)]
    return r, move


class Room:
    """One room of a network, in final map coordinates."""
    def __init__(self, net, id, name, level, x0, y0, x1, y1, floor, sound):
        self.net, self.id, self.level = net, id, level
        self.r = dict(id=id, name=name, marker="", floor=floor if "/" in floor else "interiors/" + floor, building=-1, level=level, building_rect=None,
                      room=[x0, y0, x1 - x0, y1 - y0], is_home=False, sound=sound, doors=[], partitions=[], furniture=[], lamps=[], people=[], spots=[],
                      voids=[], flights=[], quiet=[], links=[], windows=[], channels=[], rails=[])
        net.rooms.append(self)

    def put(self, kind, x, y, rot=0.0, box=None, radius=None, z=0, scale=1.0):
        kind = kind if "/" in kind else "interiors/" + kind
        assert kind in S.SPECS, kind
        f = dict(kind=kind, pos=[x, y], rot=round(rot, 4))
        if box: f["box"] = list(box) if abs(math.sin(rot)) < .9 else [box[1], box[0]]
        if radius: f["radius"] = radius
        if z: f["z"] = z
        if scale != 1: f["scale"] = scale
        self.r["furniture"].append(f)
        return self

    def lamp(self, x, y, hex, energy, radius, cage=True):
        self.r["lamps"].append(dict(pos=[x, y], color=S.colour(hex), energy=energy, radius=radius))
        if cage: self.put("cage_lamp", x, y, z=4)
        return self

    def person(self, id, name, look, x, y, facing, prompt, spot=None):
        self.r["people"].append(dict(id=id, name=name, look="characters/" + look, pos=[x, y], facing=round(facing, 4)))
        sx, sy = spot or (x, y)
        self.r["spots"].append(dict(id=id, prompt=prompt, pos=[sx, sy], radius=22))
        return self

    def spot(self, id, prompt, x, y, radius=18): self.r["spots"].append(dict(id=id, prompt=prompt, pos=[x, y], radius=radius)); return self
    def water(self, x0, y0, x1, y1): self.r["channels"].append(dict(rect=[x0, y0, x1 - x0, y1 - y0], kind="water")); return self
    def rail(self, a, b): self.r["rails"] += [list(a), list(b)]; return self

    def link(self, id, kind, art, x, y, side, prompt, text="", to=None, out=None, face=None):
        """A way through a wall to another room (to), or up a ladder to the street (to = "street", out where he comes up)."""
        l = dict(id="link/" + id, kind=kind, pos=[x, y], side=list(side), prompt=prompt, text=text, to=to)
        if out: l["out"], l["face"] = list(out), round(face, 4)
        self.r["links"].append(l)
        if art: self.put(art, x, y, SIDE[side], z=3)
        return self

    def ladder(self, id, x, y, side, street, text=""):
        """Up to a manhole: the ladder in the tunnel, the cover in the street over it."""
        self.link(id, "ladder", "ladder", x, y, side, "Climb the ladder", text, "street", street, MAP_FACE[side])
        self.net.hatches.append(dict(id="hatch/" + id, pos=list(street), prompt="Climb down the manhole", room=self.id,
                                     out=[x - side[0] * 22, y - side[1] * 22], face=MAP_FACE[(-side[0], -side[1])]))
        return self

    def flight(self, f):
        self.r["flights"].append(f)
        return self


MAP_FACE = {N: -PI / 2, SS: PI / 2, E: 0.0, W: PI}


class Net:
    def __init__(self, id, name, kind, rock, levels):
        self.id, self.name, self.kind, self.rock, self.levels = id, name, kind, rock, levels
        self.rooms, self.hatches = [], []
        NETS.append(self)

    def room(self, id, name, level, x0, y0, x1, y1, floor="floor_brick", sound="sewer"):
        return Room(self, id, name, level, x0, y0, x1, y1, floor, sound)

    def rect(self):
        xs = [v for r in self.rooms for v in (r.r["room"][0], r.r["room"][0] + r.r["room"][2])]
        ys = [v for r in self.rooms for v in (r.r["room"][1], r.r["room"][1] + r.r["room"][3])]
        return [min(xs) - 200, min(ys) - 200, max(xs) - min(xs) + 400, max(ys) - min(ys) + 400]

    def join(self):
        """Where two rooms of a level meet edge to edge, an arch through both walls, as wide as they share less the walls."""
        for a in self.rooms:
            for b in self.rooms:
                if a is b or a.level != b.level: continue
                ax, ay, aw, ah = a.r["room"]; bx, by, bw, bh = b.r["room"]
                for side, touch, lo, hi in ((E, abs(ax + aw - bx) < .5, max(ay, by), min(ay + ah, by + bh)), (W, abs(bx + bw - ax) < .5, max(ay, by), min(ay + ah, by + bh)),
                                            (SS, abs(ay + ah - by) < .5, max(ax, bx), min(ax + aw, bx + bw)), (N, abs(by + bh - ay) < .5, max(ax, bx), min(ax + aw, bx + bw))):
                    if touch and hi - lo > 2 * WALL + 20:
                        a.r["doors"].append(dict(side=list(side), at=round((lo + hi) / 2, 3), width=round(hi - lo - 2 * WALL, 3), inner=True, arch=True))


NETS = []
DOORS = []      # pairs of links, one each side of a wall


def pair(a, b): DOORS.append([a, b])


def wall_link(room, id, kind, art, cellar_district, cellar_id, link_id, prompt, text):
    """The other side of a cellar's door: the cellar's link, moved to the final layout, and this one through the wall from it."""
    r, move = plan(cellar_district, cellar_id)
    l = next(l for l in r["links"] if l["id"] == "link/" + link_id)
    (x, y), (sx, sy) = move(l["pos"]), l["side"]
    room.link(id, kind, art, round(x + sx * 34, 3), round(y + sy * 34, 3), (-sx, -sy), prompt, text, cellar_id)
    pair("link/" + link_id, "link/" + id)


def harbor_link(room, id, kind, art, cellar_id, link_id, prompt, text):
    """U009: the same for the harbor's cellars, which harbor.py sets out where they finally stand."""
    r = next(f for b in HARBOR["buildings"] for f in b["floors"] if f["id"] == cellar_id)
    l = next(l for l in r["links"] if l["id"] == "link/" + link_id)
    (x, y), (sx, sy) = l["pos"], l["side"]
    room.link(id, kind, art, round(x + sx * 34, 3), round(y + sy * 34, 3), (-sx, -sy), prompt, text, cellar_id)
    pair("link/" + link_id, "link/" + id)


def hall_flight(district, hall_id):
    """The station hall's stairs, as they lie once Widening has moved the hall."""
    r, move = plan(district, hall_id)
    f = dict(r["flights"][0])
    x, y = move(f["rect"][:2])
    f["rect"] = [x, y] + f["rect"][2:]
    return f


# ====================================================================== the Riverside sewers

def sewers():
    n = Net("sewer", "The Riverside sewers", "sewer", "roofs/ballast", {"-1": "Sewer"})
    s = n.room("sewer_steam", "The steam main", -1, 2620, 96, 3832, 200, "floor_concrete", "steam")
    for x in range(2780, 3800, 120): s.put("pipes", x, 112, 0, (120, 14))
    s.put("valve", 2960, 113, z=1).put("valve", 3420, 113, z=1).put("valve", 3730, 113, z=1)
    s.put("bedroll", 3330, 178, 0, (34, 16)).put("sacks", 3372, 176, radius=11).put("lantern", 3306, 180)
    s.person("ike", "Old Ike", "worker", 3330, 172, PI, "Wake the man by the pipes", (3330, 150))
    s.put("crate_stack", 2640, 180, 0, (28, 28)).put("barrels", 3560, 180, 0, (44, 26), scale=.85)
    for x in (2700, 2990, 3270, 3560, 3790): s.lamp(x, 188, "ffc27a", .5, 120)
    s.ladder("alley", 2700, 128, N, (2700, 128), "You put your shoulder to the cover and it lifts. The alley, the bins, the backs of Marlowe Avenue.")
    wall_link(s, "steam_cellar", "maintenance", "iron_door", "riverside", "marlowe_cellar", "marlowe_steam", "Go through the iron door", "Marlowe Flats' cellar: the boiler's roar, and Mrs. Kowalczyk's washing.")

    w = n.room("sewer_wharf", "The Wharf Street sewer", -1, 3832, -520, 3960, 640)
    w.water(3878, -512, 3914, 632)
    for y in (-380, -120, 140, 400, 600): w.lamp(3952, y, "ffbf70", .45, 115)
    w.ladder("wharf_north", 3850, -200, W, (3850, -200), "The cover's heavy, and the rain comes in round it. Wharf Street, under the lamps.")
    w.put("sacks", 3936, 300, radius=10).put("crate_stack", 3940, -60, 0, (26, 26), scale=.9)

    o = n.room("sewer_outfall", "The Calloway Street outfall", -1, 3960, -520, 4640, -400, sound="outfall")
    o.water(3968, -476, 4632, -444)
    o.put("grate", 4628, -460, PI / 2, (16, 64)).put("crate_stack", 4560, -424, 0, (28, 28)).put("lantern", 4600, -424)
    for x in (4100, 4360, 4590): o.lamp(x, -510, "ffbf70", .45, 115)
    o.ladder("outfall", 4590, -500, N, (4590, -470), "Up the iron rungs to the end of Calloway Street, where the quay drops to the river.")
    o.spot("outfall_grate", "Look through the grate", 4600, -460, 22)

    c = n.room("sewer_chamber", "The Wharf Street overflow chamber", -1, 3800, 640, 3992, 900, sound="chamber")
    c.water(3878, 648, 3914, 892)
    c.put("sluice", 3896, 656, 0, (44, 14), scale=.7).put("grate", 3896, 886, PI, (44, 10), scale=.7)
    c.put("bench", 3972, 780, PI / 2, (14, 62), scale=.8).put("lantern", 3970, 730).put("noticeboard", 3984, 690, PI / 2).put("hand_truck", 3822, 870)
    c.person("dunne", "Mick Dunne", "worker", 3964, 780, PI, "Talk to the sewer man", (3944, 780))
    c.lamp(3840, 700, "ffd9a0", .8, 140).lamp(3950, 850, "ffd9a0", .7, 130)
    c.spot("chamber_sluice", "Look at the sluice gate", 3896, 688, 18)

    s2 = n.room("sewer_wharf_south", "The Wharf Street sewer, south", -1, 3832, 900, 3960, 1500)
    s2.water(3878, 908, 3914, 1492)
    for y in (1040, 1280): s2.lamp(3952, y, "ffbf70", .45, 115)
    s2.ladder("wharf_south", 3850, 1450, W, (3850, 1450), "Wharf Street again, south of the avenue, by the warehouses.")

    m = n.room("sewer_maint", "The subway maintenance passage", -1, 3240, 728, 3800, 808, "floor_concrete", "tunnel")
    m.put("sign_tunnel", 3320, 741, z=5).put("pipes", 3520, 795, PI, (120, 14)).put("pipes", 3640, 795, PI, (120, 14))
    for x in (3330, 3560, 3760): m.lamp(x, 740, "ffc27a", .45, 110)
    m.link("sewer_subway", "maintenance", "iron_door", 3259, 768, W, "Go through the iron door", "SUBWAY - MAINTENANCE - NO ADMITTANCE. The tail tracks beyond, and the hum of the third rail's feeder.", "subway_tail_east")
    return n


# ====================================================================== the freight tunnel

def freight():
    n = Net("freight", "The old freight tunnel", "freight", "roofs/steel", {"-2": "Freight tunnel"})
    l = n.room("freight_ledger", "The Ledger's freight spur", -2, -3124, 2470, -2888, 2556, "floor_concrete", "tunnel")
    l.rail((-3124, 2513), (-2896, 2513))
    wall_link(l, "freight_ledger", "freight", "iron_door", "halloran", "ledger_cellar", "ledger_freight", "Go through the iron door", "The Evening Ledger's paper store: rolls of newsprint, and the press thumping overhead.")
    l.lamp(-2960, 2548, "ffc27a", .5, 110)

    a = n.room("freight_north", "The Garrity Street freight tunnel", -2, -3220, 2380, -3124, 3700, "floor_concrete", "tunnel")
    a.rail((-3172, 2388), (-3172, 3700))
    a.put("tunnel_car", -3172, 3180, PI / 2, (26, 62)).put("hand_truck", -3140, 2900)
    for y in (2480, 2800, 3120, 3440): a.lamp(-3212, y, "ffb860", .4, 110)
    a.ladder("garrity", -3200, 2410, N, (-3200, 2400), "An old freight shaft. You come up under a grating on Garrity Street.")
    a.spot("freight_car", "Look at the tunnel car", -3150, 3180, 20)

    b = n.room("freight_south", "The Garrity Street freight tunnel, south", -2, -3220, 3700, -3124, 5100, "floor_concrete", "tunnel")
    b.rail((-3172, 3700), (-3172, 5092))
    # U009: the crates that shut the way south stand against the wall now
    b.put("crate_stack", -3202, 5060, 0, (28, 28)).put("sacks", -3202, 5030, radius=10)
    for y in (3760, 4080, 4400, 4720, 5000): b.lamp(-3212, y, "ffb860", .4, 110)

    v = n.room("freight_vault", "The old ice vault", -2, -3124, 3880, -2960, 4120, "floor_concrete", "vault")
    v.put("freight_crates", -3000, 3912, 0, (54, 38)).put("barrels", -2996, 4090, 0, (44, 26)).put("crate_stack", -3100, 4096, 0, (28, 28)).put("lantern", -3040, 3990)
    v.put("bench", -2976, 4000, PI / 2, (14, 62), scale=.8)
    v.person("stosh", "Stosh", "worker", -2992, 4000, PI, "Talk to the man with the lantern", (-3016, 4000))
    v.lamp(-3040, 3960, "ffcf96", .7, 130, False).lamp(-3040, 4060, "ffcf96", .5, 100, False)

    t = n.room("freight_subway", "The subway connection", -2, -3124, 4449, -3000, 4529, "floor_concrete", "tunnel")
    t.link("freight_subway", "maintenance", "iron_door", -3019, 4489, E, "Go through the iron door", "A steel door with the subway's paint on this side and the tunnel company's under it.", "subway_tail_west")
    t.lamp(-3060, 4520, "ffc27a", .4, 90)

    h = n.room("freight_bohemia", "The ice company's passage", -2, -3124, 4974, -2888, 5060, "floor_concrete", "tunnel")
    h.rail((-3124, 5017), (-2896, 5017))
    wall_link(h, "freight_bohemia", "smuggling", "bricked_arch", "market", "bohemia_cellar", "bohemia_arch", "Squeeze through the arch", "The Hotel Bohemia's cellar: racks of bottles that never saw a customs house.")
    h.lamp(-2980, 5052, "ffc27a", .45, 100)

    # ---- U009: on under the canal streets and Foundry Street to the Yards: the freight company's old main to the docks
    k = n.room("freight_canal", "The freight tunnel under Canal Street", -2, -3220, 5100, -3124, 6198, "floor_concrete", "tunnel")
    k.rail((-3172, 5100), (-3172, 6198))
    k.put("tunnel_car", -3150, 5640, PI / 2, (26, 62)).put("barrels", -3196, 5900, PI / 2, (44, 26))
    for y in (5260, 5560, 5860, 6120): k.lamp(-3212, y, "ffb860", .4, 110)
    runs = [("freight_dorsey", "The dock tunnel, west", -3220, -1000), ("freight_kessler", "The dock tunnel", -1000, 1300), ("freight_yards", "The dock tunnel, under the Yards", 1300, 3720)]
    for i, (id, name, x0, x1) in enumerate(runs):
        e = n.room(id, name, -2, x0, 6198, x1, 6294, "floor_concrete", "tunnel")
        e.rail((x0 + (48 if i == 0 else 0), 6250), (x1 - (30 if i == 2 else 0), 6250))
        for x in range(x0 + 160, x1 - 60, 320): e.lamp(x, 6286, "ffb860", .4, 115)
        if i == 0: e.put("crate_stack", -2400, 6274, 0, (28, 28)).put("hand_truck", -1500, 6276, .6)
        if i == 1:
            e.ladder("dorsey", -220, 6228, N, (-220, 6240), "An old freight shaft. You come up on Dorsey Street, south of the works.")
            e.put("tunnel_car", 600, 6272, 0, (62, 26))
        if i == 2:
            e.ladder("wharf", 3656, 6228, N, (3656, 6240), "Iron rungs, wet with the river. You come up on Wharf Street, by the docks.")
            e.put("freight_crates", 1700, 6274, 0, (54, 30)).put("barrels", 2760, 6274, 0, (48, 28)).put("crate_stack", 3500, 6274, 0, (28, 28))
            harbor_link(e, "dock_solberg", "freight", "iron_door", "solberg_cellar", "solberg_tunnel", "Go through the iron door", "An oiled iron door. Beyond it, herring, and somebody's ledger closing.")
            harbor_link(e, "dock_keeler", "freight", "iron_door", "keeler_cellar", "keeler_tunnel", "Go through the iron door", "A cold iron door with a rubber lip. Keeler Cold Storage is behind it.")
    return n


# ====================================================================== the subway

TRACK_EW = (683, 853)            # Marlowe Avenue: the north track, the south
TRACK_NS = (-2094, -1924)        # Ashby Street: the west track, the east
TRACK_C = (4404, 4574)           # Market Street


def arc(c, r, a0, a1, k=10):
    return [[round(c[0] + r * math.cos(math.radians(a0 + (a1 - a0) * i / k)), 2), round(c[1] + r * math.sin(math.radians(a0 + (a1 - a0) * i / k)), 2)] for i in range(k + 1)]


def tracks():
    one = [[2990, 683]] + arc((-1864, 913), 230, -90, -180) + arc((-2154, 4344), 60, 0, 90) + [[-2770, 4404]]
    two = [[2990, 853]] + arc((-1864, 913), 60, -90, -180) + arc((-2154, 4344), 230, 0, 90) + [[-2770, 4574]]
    return [dict(id="north", points=one), dict(id="south", points=two)]


def platform(room, x0, y0, x1, y1):
    """The island between the tracks: its tiles, its white edges."""
    room.r["channels"].append(dict(rect=[x0, y0, x1 - x0, y1 - y0], kind="platform"))


def subway():
    n = Net("subway", "The Marlowe-Market subway", "subway", "roofs/steel", {"-1": "Mezzanine", "-2": "Platforms"})
    T = "tunnel"

    # ---- Marlowe Avenue
    mz = n.room("subway_marlowe_mezz", "Marlowe Avenue Station, the mezzanine", -1, 2560, 700, 2760, 1345, "floor_platform", "mezzanine")
    mz.flight(hall_flight("riverside", "station_marlowe"))
    down = dict(rect=[2580, 752, 110, 38], rise=[1, 0], lower="subway_marlowe", upper="subway_marlowe_mezz", style="iron")
    mz.flight(down).put("sign_trains", 2660, 713, z=5).put("sign_marlowe", 2660, 1330, PI, z=5, scale=.6).put("bench", 2742, 1000, PI / 2, (14, 62))
    mz.lamp(2660, 760, "fff0cf", .9, 150, False).lamp(2660, 1000, "fff0cf", .8, 140, False).lamp(2660, 1220, "fff0cf", .8, 140, False)
    p = n.room("subway_marlowe", "Marlowe Avenue Station", -2, 2320, 640, 3020, 896, "floor_concrete", "platform")
    platform(p, 2328, 718, 3012, 818)
    p.flight(down).put("sign_marlowe", 2470, 653, z=5).put("sign_marlowe", 2880, 653, z=5).put("bench", 2420, 768, 0, (62, 12)).put("bench", 2900, 768, 0, (62, 12))
    for x in range(2380, 3000, 140): p.lamp(x, 768, "fff0cf", .75, 150, False)
    p.person("greycoat", "The man in the grey coat", "clerk", 2900, 768, -PI / 2, "Talk to the man reading the Ledger", (2900, 744))
    t = n.room("subway_tail_east", "The tail tracks, Marlowe Avenue", -2, 3020, 640, 3240, 896, "floor_concrete", T)
    t.link("subway_sewer", "maintenance", "iron_door", 3221, 768, E, "Go through the iron door", "The sewer department's side: wet brick, and the smell.", "sewer_maint")
    t.put("crate_stack", 3200, 670, 0, (28, 28)).lamp(3130, 768, "ffc27a", .45, 120)
    pair("link/subway_sewer", "link/sewer_subway")

    # ---- Marlowe Avenue to Ashby Street
    e = n.room("subway_marlowe_tunnel", "The Marlowe Avenue tunnel", -2, 120, 640, 2320, 896, "floor_concrete", T)
    w = n.room("subway_marlowe_tunnel_west", "The Marlowe Avenue tunnel, west", -2, -1881, 640, 120, 896, "floor_concrete", T)
    for r, x0, x1 in ((e, 200, 2300), (w, -1800, 100)):
        for x in range(x0, x1, 180): r.put("column", x, 768, radius=10)
        for x in range(x0 + 90, x1, 360): r.lamp(x, 768, "ffc27a", .4, 120, False)
    niche = n.room("subway_kessler_niche", "A refuge niche", -2, 1916, 896, 1980, 968, "floor_concrete", T)
    niche.ladder("kessler", 1948, 958, SS, (1948, 952), "An emergency hatch in the roadway. You come up between the streetcar rails on Marlowe Avenue.")
    niche.lamp(1948, 920, "ff9a60", .45, 80)
    k = n.room("subway_ashby_curve", "The Ashby Street curve", -2, -2137, 640, -1881, 896, "floor_concrete", T)
    k.put("column", -1990, 760, radius=10).lamp(-2000, 770, "ffc27a", .4, 120, False)

    # ---- Halloran Square
    hp = n.room("subway_halloran", "Halloran Square Station", -2, -2137, 896, -1881, 1540, "floor_concrete", "platform")
    platform(hp, -2059, 904, -1959, 1532)
    hd = dict(rect=[-2028, 1210, 38, 110], rise=[0, -1], lower="subway_halloran", upper="subway_halloran_mezz", style="iron")
    hp.flight(hd).put("sign_halloran", -2009, 1450, z=5, scale=.62).put("sign_halloran", -2009, 980, z=5, scale=.62)
    hp.put("bench", -2009, 1080, PI / 2, (12, 62)).put("bench", -2009, 1380, PI / 2, (12, 62))
    for y in range(950, 1540, 140): hp.lamp(-2009, y, "fff0cf", .75, 150, False)
    hm = n.room("subway_halloran_mezz", "Halloran Square Station, the mezzanine", -1, -2470, 1160, -1900, 1360, "floor_platform", "mezzanine")
    hm.flight(hall_flight("halloran", "station_halloran")).flight(hd)
    hm.put("sign_trains", -2140, 1173, z=5).put("sign_halloran", -2240, 1173, z=5, scale=.6).put("bench", -2100, 1346, PI, (62, 12))
    hm.lamp(-2380, 1260, "fff0cf", .85, 150, False).lamp(-2160, 1260, "fff0cf", .85, 150, False).lamp(-1960, 1260, "fff0cf", .8, 140, False)

    # ---- Ashby Street to Market Street
    a = n.room("subway_ashby_tunnel", "The Ashby Street tunnel", -2, -2137, 1540, -1881, 2950, "floor_concrete", T)
    b = n.room("subway_ashby_tunnel_south", "The Ashby Street tunnel, south", -2, -2137, 2950, -1881, 4361, "floor_concrete", T)
    for r, y0, y1 in ((a, 1620, 2940), (b, 3000, 4340)):
        for y in range(y0, y1, 180): r.put("column", -2009, y, radius=10)
        for y in range(y0 + 90, y1, 360): r.lamp(-2009, y, "ffc27a", .4, 120, False)
    pn = n.room("subway_pruitt_niche", "A refuge niche", -2, -2209, 1968, -2137, 2032, "floor_concrete", T)
    pn.ladder("pruitt", -2199, 2000, W, (-2196, 2000), "An emergency hatch at the kerb of Pruitt Street, by Ashby.")
    pn.lamp(-2172, 2000, "ff9a60", .45, 80)
    kc = n.room("subway_market_curve", "The Market Street curve", -2, -2137, 4361, -1881, 4617, "floor_concrete", T)
    kc.put("column", -2000, 4480, radius=10).lamp(-2010, 4490, "ffc27a", .4, 120, False)

    # ---- Market Street
    mp = n.room("subway_market", "Market Street Station", -2, -2780, 4361, -2137, 4617, "floor_concrete", "platform")
    platform(mp, -2772, 4439, -2145, 4539)
    md = dict(rect=[-2470, 4470, 110, 38], rise=[1, 0], lower="subway_market", upper="subway_market_mezz", style="iron")
    mp.flight(md).put("sign_market", -2640, 4374, z=5).put("sign_market", -2260, 4374, z=5).put("bench", -2680, 4489, 0, (62, 12)).put("bench", -2240, 4489, 0, (62, 12))
    for x in range(-2730, -2150, 140): mp.lamp(x, 4489, "fff0cf", .75, 150, False)
    mm = n.room("subway_market_mezz", "Market Street Station, the mezzanine", -1, -2480, 4400, -2290, 5045, "floor_platform", "mezzanine")
    mm.flight(hall_flight("market", "station_market")).flight(md)
    mm.put("sign_trains", -2385, 4413, z=5).put("sign_market", -2385, 5030, PI, z=5, scale=.6).put("bench", -2306, 4700, PI / 2, (14, 62))
    mm.lamp(-2385, 4480, "fff0cf", .9, 150, False).lamp(-2385, 4720, "fff0cf", .8, 140, False).lamp(-2385, 4960, "fff0cf", .8, 140, False)
    mt = n.room("subway_tail_west", "The tail tracks, Market Street", -2, -3000, 4361, -2780, 4617, "floor_concrete", T)
    mt.link("subway_freight", "maintenance", "iron_door", -2981, 4489, W, "Go through the iron door", "An older tunnel, narrower, with little rails in it.", "freight_subway")
    mt.put("crate_stack", -2960, 4600, 0, (28, 28)).lamp(-2890, 4489, "ffc27a", .45, 120)
    pair("link/subway_freight", "link/freight_subway")
    return n


STATIONS = [
    dict(id="marlowe", name="Marlowe Avenue", hall="station_marlowe", platform="subway_marlowe", stops=[[2670, 683], [2670, 853]]),
    dict(id="halloran", name="Halloran Square", hall="station_halloran", platform="subway_halloran", stops=[[-2094, 1218], [-1924, 1218]]),
    dict(id="market", name="Market Street", hall="station_market", platform="subway_market", stops=[[-2458, 4404], [-2458, 4574]]),
]


# ====================================================================== checks

class Shim:
    """What storeys.solids wants of a floor: its record."""
    def __init__(self, r): self.r = r


def check(net):
    """Floods every level from every place one can stand; the pieces must make one whole, the flights joining the levels."""
    bad, step = [], 4
    levels, piece, places = {}, {}, []
    for r in net.rooms: levels.setdefault(r.level, []).append(r)
    for level, rooms in levels.items():
        rects = [r.r["room"] for r in rooms]
        boxes, rounds = [], []
        for r in rooms:
            b, c = solids(Shim(r.r), rects, None)
            boxes += b; rounds += c
        points = []
        for r in rooms:
            for l in r.r["links"]: points.append((f"{r.id} {l['id']}", l["pos"][0] - l["side"][0] * 22, l["pos"][1] - l["side"][1] * 22, None))
            for f in r.r["flights"]:
                x, y, w, h = f["rect"]; rx, ry = f["rise"]
                half = (w if abs(rx) > .5 else h) / 2
                k = -(half + 13) if f["lower"] == r.id else half + 13
                points.append((f"{r.id} flight {f['lower']}-{f['upper']}", x + w / 2 + rx * k, y + h / 2 + ry * k, (f["lower"], f["upper"])))
            for sp in r.r["spots"]: points.append((f"{r.id} {sp['id']}", sp["pos"][0], sp["pos"][1], None))
        inside = lambda x, y: any(q[0] - 6 < x < q[0] + q[2] + 6 and q[1] - 6 < y < q[1] + q[3] + 6 for q in rects)
        cells = {}
        for nm, x, y, _ in points:
            if not inside(x, y): bad.append(f"{nm} lies in no room at {x:.0f},{y:.0f}")
        for nm, x, y, fl in points:
            home = next((cells[(round(x / step) + di, round(y / step) + dj)] for di in range(-4, 5) for dj in range(-4, 5) if (round(x / step) + di, round(y / step) + dj) in cells), None)
            if home is None:
                if blocked(x, y, boxes, rounds, 9.5): bad.append(f"{nm}: where one stands is blocked"); continue
                home = len(piece)
                piece[home] = home
                start = (round(x / step), round(y / step))
                cells[start] = home; queue = [start]
                while queue:
                    i, j = queue.pop()
                    for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
                        if (a, b) in cells: continue
                        px, py = a * step, b * step
                        if not inside(px, py) or blocked(px, py, boxes, rounds, 10.1): continue
                        cells[(a, b)] = home; queue.append((a, b))
            places.append((nm, home, fl))
        for r in rooms:
            x0, y0, w, h = r.r["room"]
            if not any(x0 < a * step < x0 + w and y0 < b * step < y0 + h for a, b in cells): bad.append(f"{r.id}: nobody can get into it")
    def root(k):
        while piece[k] != k: k = piece[k]
        return k
    ends = {}
    for nm, home, fl in places:
        if fl: ends.setdefault(fl, []).append(home)
    for fl, homes in ends.items():
        for h in homes[1:]: piece[root(h)] = root(homes[0])
    whole = {root(h) for _, h, _ in places}
    if len(whole) > 1:
        first = root(places[0][1])
        for nm, h, _ in places:
            if root(h) != first: bad.append(f"{net.id}: {nm} cannot be reached from {places[0][0]}")
    return bad


def draw(net, folder):
    from PIL import Image, ImageDraw
    for level in sorted({r.level for r in net.rooms}):
        rooms = [r for r in net.rooms if r.level == level]
        x0 = min(r.r["room"][0] for r in rooms) - 40; y0 = min(r.r["room"][1] for r in rooms) - 40
        x1 = max(r.r["room"][0] + r.r["room"][2] for r in rooms) + 40; y1 = max(r.r["room"][1] + r.r["room"][3] for r in rooms) + 40
        Z = min(1.0, 2400 / max(x1 - x0, y1 - y0))
        im = Image.new("RGB", (int((x1 - x0) * Z) + 1, int((y1 - y0) * Z) + 1), (24, 20, 18)); d = ImageDraw.Draw(im)
        P = lambda x, y: ((x - x0) * Z, (y - y0) * Z)
        for r in rooms:
            x, y, w, h = r.r["room"]
            d.rectangle([*P(x, y), *P(x + w, y + h)], fill=(70, 60, 52), outline=(150, 120, 90))
            for c in r.r["channels"]:
                cx, cy, cw, ch = c["rect"]
                d.rectangle([*P(cx, cy), *P(cx + cw, cy + ch)], fill=(40, 70, 80) if c["kind"] == "water" else (170, 160, 130))
            for dr in r.r["doors"]:
                sx, sy = dr["side"]
                if sy: a, b = (dr["at"] - dr["width"] / 2, y + (h if sy > 0 else 0)), (dr["at"] + dr["width"] / 2, y + (h if sy > 0 else 0))
                else: a, b = (x + (w if sx > 0 else 0), dr["at"] - dr["width"] / 2), (x + (w if sx > 0 else 0), dr["at"] + dr["width"] / 2)
                d.line([P(*a), P(*b)], fill=(240, 200, 90), width=3)
            for f in r.r["flights"]:
                fx, fy, fw, fh = f["rect"]; d.rectangle([*P(fx, fy), *P(fx + fw, fy + fh)], outline=(255, 255, 0))
            for l in r.r["links"]: d.ellipse([*P(l["pos"][0] - 8, l["pos"][1] - 8), *P(l["pos"][0] + 8, l["pos"][1] + 8)], fill=(255, 80, 60))
            for s in r.r["spots"]: d.ellipse([*P(s["pos"][0] - 5, s["pos"][1] - 5), *P(s["pos"][0] + 5, s["pos"][1] + 5)], fill=(80, 220, 255))
            for f in r.r["furniture"]:
                if "box" in f:
                    fx, fy = f["pos"]; bw, bh = f["box"]
                    if abs(math.sin(f["rot"])) > .9: bw, bh = bh, bw
                    d.rectangle([*P(fx - bw / 2, fy - bh / 2), *P(fx + bw / 2, fy + bh / 2)], outline=(120, 90, 70))
                elif "radius" in f:
                    fx, fy = f["pos"]; d.ellipse([*P(fx - f["radius"], fy - f["radius"]), *P(fx + f["radius"], fy + f["radius"])], outline=(120, 90, 70))
            d.text(P(x + 4, y + 4), r.id, fill="white")
        for t in (tracks() if net.id == "subway" and level == -2 else []):
            d.line([P(*p) for p in t["points"]], fill=(200, 200, 210), width=2)
        im.save(os.path.join(folder, f"below_{net.id}_{-level}.png"))


def down(p): return [p[0], round(p[1] + DEEP, 3)]
def sink(r): return [r[0], round(r[1] + DEEP, 3), r[2], r[3]]


def deep(r):
    """A room as the game keeps it: DEEP further south, all of it but a ladder's top end."""
    r = json.loads(json.dumps(r))
    r["room"], r["building_rect"] = sink(r["room"]), sink(r["building_rect"])
    for d in r["doors"]:
        if d["side"][0]: d["at"] = round(d["at"] + DEEP, 3)
    for key in ("furniture", "lamps", "people", "spots", "links"):
        for x in r[key]: x["pos"] = down(x["pos"])
    for f in r["flights"]: f["rect"] = sink(f["rect"])
    for c in r["channels"]: c["rect"] = sink(c["rect"])
    r["rails"] = [down(p) for p in r["rails"]]
    return r


def main():
    for make in (sewers, freight, subway): make()
    bad = []
    for net in NETS:
        net.join()
        bad += check(net)
        if "--draw" in sys.argv: draw(net, sys.argv[sys.argv.index("--draw") + 1])
    ids = {r.id for n in NETS for r in n.rooms} | {f["id"] for b in HARBOR["buildings"] for f in b["floors"]}
    for n in NETS:
        for r in n.rooms:
            for l in r.r["links"]:
                if l["to"] not in ids | {"street"} and l["kind"] != "ladder" and not any(l["to"] == x["id"] for d in STOREYS.values() if isinstance(d, dict) for x in d.get("interiors", [])):
                    bad.append(f"{r.id}: {l['id']} goes to {l['to']}, which is nowhere")
    for b in bad: print("BAD", b)
    if bad: sys.exit(1)
    out = dict(offset=[0, DEEP], doors=DOORS, networks=[], tracks=[dict(t, points=[down(p) for p in t["points"]]) for t in tracks()],
               stations=[dict(s, stops=[down(p) for p in s["stops"]]) for s in STATIONS])
    for n in NETS:
        rect = n.rect()
        for r in n.rooms: r.r["building_rect"] = rect
        out["networks"].append(dict(id=n.id, name=n.name, kind=n.kind, rock=n.rock, levels=n.levels, rect=sink(rect), rooms=[deep(r.r) for r in n.rooms],
                                    hatches=[dict(h, out=down(h["out"])) for h in n.hatches]))
    path = os.path.join(S.DATA, "below.json")
    with open(path, "w", encoding="utf-8", newline="\n") as f: f.write(json.dumps(out, separators=(",", ":")))
    print("ok:", ", ".join(f"{n.id} {len(n.rooms)} rooms {len(n.hatches)} manholes" for n in NETS), "|", len(DOORS), "doors,", os.path.getsize(path), "bytes")


if __name__ == "__main__": main()
