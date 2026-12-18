"""U009: the harbor's buildings with floors in them, written to Resources/Data/harbor.json (see storeys.py, whose checks these pass).

Unlike storeys.json these are given where they stand in the finished city, after Widening has moved the streets:
Game/Core/HarborMap.cs puts them in last. The outsides are made there too, from the same rectangles.

    python Tools/map/harbor.py [--draw folder]
"""
import json, os, sys
from storeys import House, Floor, N, S, E, W, PI, DATA, check, draw


def stacks(f, *spots):
    for i, (kind, x, y) in enumerate(spots):
        box = {"crate_stack": (28, 28), "freight_crates": (54, 38), "barrels": (48, 32), "sacks": (26, 26), "tarp_stack": (62, 46), "ice_blocks": (58, 34), "fish_boxes": (50, 32)}[kind]
        f.put(kind, x, y, 0, box)
    return f


def union():
    """General freight: an open floor to the quay, a gallery round a well above it."""
    h = House("yards", 31, (4190, 4470, 300, 560), "iron")
    A, B, Y, L = 246, 204, 38, 110
    g = Floor(h, "union_floor", "Union Transit", 0, "floor_concrete", sound="warehouse")
    g.door(W, 210, 40).door(W, 420, 60).door(E, 250, 60).door(E, 460, 60)
    g.wall(150, 0, 150, 130).wall(0, 130, 150, 130, (112, 30))
    g.put("desk", 56, 60, 0, (68, 30)).put("typewriter", 56, 56, z=1).put("chair", 56, 34, PI / 2).put("filing_cabinet", 128, 18, 0, (20, 16)).put("filing_cabinet", 104, 18, 0, (20, 16)).put("noticeboard", 48, 14).put("telephone", 80, 62, z=1)
    stacks(g, ("freight_crates", 60, 270), ("freight_crates", 60, 314), ("crate_stack", 110, 268), ("crate_stack", 110, 300), ("tarp_stack", 70, 506), ("freight_crates", 140, 512), ("sacks", 190, 520), ("sacks", 218, 520),
           ("freight_crates", 236, 330), ("crate_stack", 250, 372), ("barrels", 176, 360), ("barrels", 176, 396))
    g.put("platform_scale", 120, 210, 0, (32, 26)).put("hand_truck", 160, 250, .4).put("hand_truck", 226, 420, -.5).put("hoist", 150, 440, z=2).put("workbench", 62, 544, PI, (88, 22))
    g.lamp(60, 60, "ffd9a0", 1.0, 120).lamp(100, 200, "ffe2b0", .7, 140).lamp(150, 300, "ffe2b0", .9, 170).lamp(150, 440, "ffe2b0", .9, 170).lamp(230, 190, "ffd9a0", .55, 100)
    g.window(N, 60).window(W, 70).window(W, 330).window(E, 60).window(E, 360)
    g.person("u_lyle", "Arthur Lyle", "clerk", 56, 92, -PI / 2).spot("u_lyle", "Talk to the manager", 56, 96, 26)
    g.person("u_jo", "Jo Tannen", "dispatcher", 168, 190, PI).spot("u_jo", "Talk to the dispatcher", 146, 190, 24)
    g.spot("u_timebook", "Read the time book", 116, 40, 16)
    u = Floor(h, "union_loft", "Union Transit, the gallery", 1, "floor_boards", sound="warehouse")
    u.void(90, 220, 120, 230)
    u.wall(0, 150, 190, 150, (60, 30))
    u.put("bedroll", 30, 24, 0).put("potbelly", 160, 26, radius=11).put("chair", 130, 34, 0).put("long_table", 80, 78, 0, (120, 44)).put("lantern", 70, 76, z=1).put("records_shelf", 60, 136, PI, (64, 14))
    stacks(u, ("crate_stack", 32, 240), ("crate_stack", 32, 272), ("sacks", 32, 370), ("sacks", 32, 400), ("freight_crates", 60, 520), ("barrels", 150, 526), ("crate_stack", 268, 300), ("crate_stack", 268, 332), ("tarp_stack", 240, 518))
    u.lamp(90, 70, "ffd9a0", .9, 130).lamp(50, 320, "ffe2b0", .6, 120).lamp(250, 400, "ffe2b0", .6, 120).lamp(150, 500, "ffe2b0", .6, 130)
    for y in (60, 300, 420): u.window(W, y).window(E, y + 30)
    u.spot("crates/union", "Look through the crates", 64, 290, 18)
    h.stairs((A, B), Y, L, S, ("union_floor", "union_loft"))
    return h, dict(name="Union Transit", sign="signs/freight", doors=[(W, 210, 40, True), (W, 420, 60, False), (E, 250, 60, True), (E, 460, 60, False)])


def customs():
    """The bonded warehouse: a counter, a hall, and a cage with the only valuable things in it."""
    h = House("yards", 15, (4190, 5627, 296, 573), "iron")
    A, B, Y, L = 242, 200, 38, 110
    g = Floor(h, "bonded_floor", "The Bonded Warehouse", 0, "floor_concrete", sound="warehouse")
    g.door(N, 100, 36).door(E, 300, 60)
    g.wall(0, 180, 296, 180, (150, 34)).wall(0, 420, 296, 420, (210, 44))
    g.put("clerk_counter", 84, 110, 0, (146, 24)).put("bench", 20, 60, -PI / 2, (16, 66)).put("filing_cabinet", 20, 164, PI, (20, 16)).put("filing_cabinet", 44, 164, PI, (20, 16)).put("wall_map", 60, 14).put("flag_stand", 166, 20, radius=6)
    stacks(g, ("freight_crates", 50, 220), ("freight_crates", 50, 264), ("crate_stack", 100, 218), ("tarp_stack", 54, 330), ("barrels", 50, 386), ("barrels", 106, 388), ("freight_crates", 250, 220), ("crate_stack", 258, 362), ("crate_stack", 258, 394))
    stacks(g, ("crate_stack", 40, 462), ("crate_stack", 40, 494), ("freight_crates", 60, 544), ("crate_stack", 120, 548), ("crate_stack", 266, 548), ("freight_crates", 104, 464))
    g.put("platform_scale", 170, 260, 0, (32, 26)).put("hand_truck", 196, 330, .4).put("chair", 252, 462, PI).put("safe", 268, 500, 0, (18, 18))
    g.lamp(80, 100, "fff0cf", 1.0, 140).lamp(150, 250, "ffe2b0", .8, 150).lamp(140, 350, "ffe2b0", .7, 150).lamp(150, 500, "ffd9a0", .9, 150).lamp(230, 60, "ffd9a0", .5, 90)
    g.window(N, 40).window(W, 90).window(E, 240).window(E, 370).window(W, 300)
    g.person("u_beck", "Inspector Beck", "patron_man", 84, 148, -PI / 2).spot("u_beck", "Talk to the customs inspector", 84, 80, 26)
    g.spot("cage/lock", "", 210, 398, 20).spot("crates/customs", "", 78, 494, 22)
    u = Floor(h, "bonded_offices", "The Bonded Warehouse, the customs office", 1, sound="office")
    u.wall(0, 240, 296, 240, (136, 34)).wall(170, 240, 170, 573, (330, 34))
    for x, y in ((60, 60), (60, 130)): u.put("desk", x, y, 0, (68, 30)).put("typewriter", x, y - 4, z=1).put("chair", x, y + 26, -PI / 2)
    u.put("desk", 80, 330, 0, (68, 30)).put("chair", 80, 304, PI / 2).put("telephone", 100, 330, z=1).put("records_shelf", 60, 256, 0, (64, 14)).put("records_shelf", 130, 14).put("wall_map", 50, 14).put("filing_cabinet", 20, 300, -PI / 2, (20, 16))
    u.put("bedroll", 40, 540, 0).put("potbelly", 140, 540, radius=11).put("long_table", 90, 450, 0, (120, 44)).put("armchair", 260, 300, radius=10)
    stacks(u, ("crate_stack", 262, 520), ("crate_stack", 262, 488), ("freight_crates", 230, 548))
    u.lamp(60, 60, "ffe2b0", .9, 120).lamp(80, 330, "ffe2b0", 1.0, 130).lamp(90, 450, "ffd9a0", .6, 120).lamp(230, 420, "ffd9a0", .5, 120)
    for y in (80, 160, 330, 460): u.window(W, y)
    u.spot("u_manifest", "Read the bonded list", 80, 356, 18)
    h.stairs((A, B), Y, L, S, ("bonded_floor", "bonded_offices"))
    return h, dict(name="U.S. Customs, Bonded Warehouse", sign="", doors=[(N, 100, 36, True), (E, 300, 60, False)])


def keeler():
    """Cold storage: rooms within rooms, ice, and a cellar the old freight tunnel comes to."""
    h = House("yards", 22, (3038, 5627, 578, 559), "iron")
    A, B, Y, L = 520, 478, 38, 110
    g = Floor(h, "keeler_floor", "Keeler Cold Storage", 0, "floor_concrete", sound="cellar")
    g.door(N, 289, 36).door(S, 130, 60)
    g.wall(0, 180, 578, 180, (130, 40), (320, 40)).wall(220, 180, 220, 559, (300, 40), (480, 40)).wall(400, 180, 400, 559, (460, 40)).wall(190, 0, 190, 180, (90, 34))
    g.put("desk", 80, 60, 0, (68, 30)).put("chair", 80, 34, PI / 2).put("typewriter", 84, 58, z=1).put("filing_cabinet", 20, 60, -PI / 2, (20, 16)).put("potbelly", 166, 30, radius=11).put("coat_rack", 168, 160, radius=7).put("noticeboard", 120, 14)
    g.put("platform_scale", 400, 120, 0, (32, 26)).put("hand_truck", 360, 100, .3).put("hand_truck", 170, 300, .3)
    stacks(g, ("ice_blocks", 50, 230), ("ice_blocks", 50, 272), ("fish_boxes", 46, 350), ("fish_boxes", 46, 392), ("fish_boxes", 46, 434), ("ice_blocks", 180, 230), ("barrels", 180, 360), ("barrels", 186, 520),
           ("ice_blocks", 262, 226), ("ice_blocks", 358, 400), ("fish_boxes", 262, 380), ("fish_boxes", 262, 424), ("crate_stack", 366, 440), ("crate_stack", 366, 530), ("crate_stack", 334, 530),
           ("ice_blocks", 450, 226), ("ice_blocks", 530, 226), ("fish_boxes", 540, 330), ("fish_boxes", 540, 374), ("barrels", 440, 530), ("barrels", 500, 530), ("crate_stack", 550, 480))
    g.lamp(80, 60, "ffd9a0", 1.0, 120).lamp(320, 90, "e8f0ff", .8, 150).lamp(110, 330, "cfe2ff", .8, 170).lamp(310, 320, "cfe2ff", .7, 160).lamp(310, 490, "cfe2ff", .5, 130).lamp(480, 330, "cfe2ff", .8, 170).lamp(480, 480, "cfe2ff", .5, 120)
    g.window(N, 90).window(N, 400).window(W, 70)
    g.person("u_keeler", "Sam Keeler", "foreman", 80, 92, -PI / 2).spot("u_keeler", "Talk to Keeler", 80, 100, 26)
    g.spot("crates/keeler", "Look through the boxes", 92, 392, 20)
    c = Floor(h, "keeler_cellar", "Keeler Cold Storage, the ice cellar", -1, "floor_brick", sound="cellar")
    c.wall(300, 0, 300, 559, (300, 40))
    stacks(c, ("ice_blocks", 50, 40), ("ice_blocks", 114, 40), ("ice_blocks", 178, 40), ("ice_blocks", 50, 240), ("ice_blocks", 50, 420), ("barrels", 250, 520), ("fish_boxes", 540, 300), ("fish_boxes", 540, 344), ("crate_stack", 540, 520), ("crate_stack", 508, 520))
    c.put("boiler", 420, 240, 0, (60, 50)).put("pipes", 420, 190, 0, z=1).put("workbench", 360, 16, 0, (88, 22)).put("cage_lamp", 150, 280, z=1)
    c.lamp(150, 120, "cfe2ff", .6, 150).lamp(150, 420, "cfe2ff", .6, 160).lamp(440, 330, "ffb070", .7, 150).lamp(500, 170, "ffd9a0", .5, 100)
    c.link("keeler_tunnel", "freight", "iron_door", 150, 548, S, "Go through the iron door", "An iron door with a rubber lip, cold as a tongue. Rails begin on the other side.")
    h.stairs((A, B), Y, L, S, ("keeler_cellar", "keeler_floor"))
    return h, dict(name="Keeler Cold Storage", sign="signs/cold_storage", doors=[(N, 289, 36, True), (S, 130, 60, False)])


def solberg():
    """A respectable firm: herring on the floor, a carpet upstairs, and a cellar with a door nobody mentions."""
    h = House("yards", 20, (2228, 5627, 460, 559), "wood")
    A, B, Y, L = 402, 360, 38, 110
    g = Floor(h, "solberg_floor", "Solberg Storage", 0, "floor_boards", sound="warehouse")
    g.door(N, 230, 36).door(S, 330, 60)
    g.wall(0, 180, 460, 180, (230, 44))
    g.put("clerk_counter", 100, 110, 0, (146, 24))
    g.put("bench", 290, 20, 0, (66, 16)).put("tall_clock", 180, 15, 0, (16, 12)).put("wall_map", 80, 14)
    stacks(g, *[("barrels", x, y) for x in (50, 110) for y in (222, 262, 340, 380, 458, 498)], *[("barrels", x, y) for x in (410, 350) for y in (222, 262, 350, 390)], ("crate_stack", 430, 470), ("crate_stack", 430, 502), ("sacks", 180, 520), ("freight_crates", 240, 526))
    g.put("hand_truck", 200, 300, .4).put("hoist", 230, 400, z=2)
    g.lamp(100, 90, "ffe2b0", .9, 130).lamp(220, 240, "ffe2b0", .8, 160).lamp(230, 420, "ffe2b0", .8, 170).lamp(400, 180, "ffd9a0", .4, 90)
    g.window(N, 90).window(N, 340).window(S, 120).window(W, 300)
    g.person("u_clerk", "The Solberg clerk", "clerk", 100, 146, -PI / 2).spot("u_clerk", "Talk to the clerk", 100, 80, 24)
    g.spot("crates/solberg", "Look through the barrels", 152, 300, 22)
    u = Floor(h, "solberg_offices", "Solberg Storage, the offices", 1, "floor_carpet", sound="office")
    u.wall(0, 200, 460, 200, (230, 34)).wall(250, 200, 250, 559, (300, 34))
    u.put("desk", 110, 330, 0, (68, 30)).put("chair", 110, 304, PI / 2).put("telephone", 134, 330, z=1).put("rug", 110, 372, z=-1).put("armchair", 80, 400, radius=10).put("armchair", 146, 400, radius=10).put("safe", 24, 224, 0, (18, 18)).put("records_shelf", 120, 216, 0, (64, 14)).put("palm", 224, 530, radius=8).put("wall_map", 120, 548, PI)
    for x in (60, 150): u.put("desk", x, 80, 0, (68, 30)).put("typewriter", x, 76, z=1).put("chair", x, 106, -PI / 2)
    u.put("filing_cabinet", 20, 170, PI, (20, 16)).put("filing_cabinet", 44, 170, PI, (20, 16)).put("tall_clock", 260, 15, 0, (16, 12)).put("radiator", 300, 14)
    u.put("long_table", 360, 380, PI / 2, (44, 120)).put("wall_prints", 350, 216, scale=.8).put("bench", 440, 480, PI / 2, (16, 66))
    u.lamp(110, 330, "ffd9a0", 1.1, 150).lamp(110, 80, "ffe2b0", .9, 140).lamp(360, 380, "ffe2b0", .8, 150).lamp(320, 100, "ffd9a0", .5, 110)
    for x in (80, 180, 300): u.window(N, x)
    for x in (80, 180, 340): u.window(S, x)
    u.person("u_ingrid", "Ingrid Solberg", "lady", 110, 296, PI / 2).spot("u_ingrid", "Talk to Mrs. Solberg", 110, 360, 26)
    c = Floor(h, "solberg_cellar", "Solberg Storage, the cellar", -1, "floor_brick", sound="cellar")
    c.wall(0, 260, 460, 260, (300, 40))
    stacks(c, ("freight_crates", 50, 40), ("freight_crates", 50, 84), ("crate_stack", 110, 36), ("barrels", 50, 220), ("barrels", 110, 222), ("crate_stack", 40, 300), ("crate_stack", 40, 332), ("freight_crates", 50, 520), ("barrels", 410, 520), ("barrels", 410, 480), ("crate_stack", 430, 320))
    c.put("workbench", 220, 16, 0, (88, 22)).put("lantern", 210, 14, z=1).put("hand_truck", 170, 420, .3)
    c.lamp(200, 120, "ffb070", .8, 160).lamp(220, 400, "ffb070", .8, 170).lamp(400, 180, "ffd9a0", .4, 90)
    c.spot("crates/solberg_cellar", "Look at what's stacked here", 84, 330, 20)
    c.link("solberg_tunnel", "freight", "iron_door", 200, 548, S, "Go through the iron door", "An iron door on oiled hinges. Somebody has chalked a small neat S on it.")
    h.stairs((A, B), Y, L, S, ("solberg_floor", "solberg_offices"), ("solberg_cellar", "solberg_floor"))
    return h, dict(name="Solberg Storage", sign="", doors=[(N, 230, 36, True), (S, 330, 60, False)])


def office():
    """The Harbor Office over the Anchor Canteen."""
    h = House("yards", 32, (4190, 6230, 290, 300), "wood")
    A, B, Y, L = 236, 194, 38, 110
    g = Floor(h, "anchor_canteen", "The Anchor Canteen", 0, "floor_boards", sound="bar_low")
    g.r["marker"] = "ui/marker_bar"
    g.door(W, 160, 36).door(E, 190, 36)
    g.put("bar_counter", 96, 70, 0, (176, 20), scale=.9).put("stove", 24, 24, 0, (24, 22)).put("shelf_grocery", 110, 14, 0, (116, 16)).put("potbelly", 266, 270, radius=11)
    g.put("long_table", 100, 206, 0, (120, 44)).put("bench", 100, 238, 0, (66, 14)).put("bench", 100, 174, PI, (66, 14)).put("side_table", 220, 250, radius=11).put("chair", 220, 274, -PI / 2).put("side_table", 36, 268, radius=11).put("chair", 60, 272, PI).put("noticeboard", 150, 288, PI).put("coat_rack", 272, 160, radius=7)
    g.lamp(96, 60, "ffd9a0", 1.0, 140).lamp(100, 206, "ffd9a0", .9, 140).lamp(220, 250, "ffc890", .7, 100).lamp(36, 268, "ffc890", .5, 80)
    g.window(W, 60).window(W, 240).window(S, 80).window(S, 230).window(E, 260)
    g.person("u_hanna", "Hanna Dorsch", "patron_woman", 96, 42, PI / 2).spot("u_hanna", "Talk to the canteen keeper", 96, 100, 24)
    g.person("u_ruzicka", "Anna Ruzicka", "patron_woman", 70, 152, PI / 2).spot("u_ruzicka", "Talk to the union rep", 46, 152, 22)
    g.person("u_moe", "Moe Tillery", "patron_man", 220, 226, PI / 2).spot("u_moe", "Talk to the man at the corner table", 190, 238, 22)
    g.person("u_hegarty", "Con Hegarty", "patron_man", 36, 244, PI / 2).spot("u_hegarty", "Talk to the old man", 62, 250, 18)
    g.person("u_teddy", "Teddy Marek", "worker", 136, 152, PI / 2).spot("u_teddy", "Talk to the dockworker", 160, 150, 20)
    g.person("u_nils", "Nils Aune", "worker", 130, 262, -PI / 2).spot("u_nils", "Talk to the big man", 150, 264, 20)
    u = Floor(h, "harbor_office", "The Harbor Office", 1, sound="office")
    u.wall(0, 190, 290, 190, (236, 34))
    u.put("clerk_counter", 90, 60, 0, (146, 24)).put("switchboard", 30, 100, -PI / 2, (14, 40)).put("wall_map", 60, 14).put("records_shelf", 140, 14).put("bench", 100, 176, PI, (66, 14))
    u.put("desk", 80, 244, 0, (68, 30)).put("typewriter", 80, 240, z=1).put("chair", 80, 268, -PI / 2).put("records_shelf", 40, 206, 0, (64, 14)).put("records_shelf", 120, 206, 0, (64, 14)).put("filing_cabinet", 20, 288, PI, (20, 16)).put("armchair", 250, 260, radius=10).put("safe", 180, 284, 0, (18, 18))
    u.lamp(90, 50, "ffe2b0", 1.0, 140).lamp(90, 230, "ffe2b0", .9, 130).lamp(240, 220, "ffd9a0", .5, 100)
    for y in (60, 120, 230): u.window(W, y)
    for y in (200, 250): u.window(E, y)
    u.person("u_lorenz", "Edith Lorenz", "lady", 90, 30, PI / 2).spot("u_lorenz", "Talk to the shipping agent", 90, 94, 26)
    u.person("u_ada", "Ada Finch", "lady", 80, 270, -PI / 2).spot("u_ada", "Talk to the bookkeeper", 122, 258, 22)
    u.spot("u_board", "Read the shipping board", 180, 100, 16)
    h.stairs((A, B), Y, L, S, ("anchor_canteen", "harbor_office"))
    return h, dict(name="Harbor Office", sign="", doors=[(W, 160, 36, True), (E, 190, 36, True)])


def main():
    out, bad = [], []
    for make in (union, customs, keeler, solberg, office):
        h, outside = make()
        bad += [f"{h.index}: {b}" for b in check(h)]
        if "--draw" in sys.argv: draw(h, sys.argv[sys.argv.index("--draw") + 1])
        x, y, w, hh = h.rect
        outside["doors"] = [dict(side=list(s), at=at + (x if s[1] else y), width=wide, lit=lit) for s, at, wide, lit in outside["doors"]]
        out.append(dict(index=h.index, rect=h.rect, **outside, floors=[f.r for f in h.floors]))
    for b in bad: print("BAD", b)
    if bad: sys.exit(1)
    path = os.path.join(DATA, "harbor.json")
    with open(path, "w", encoding="utf-8", newline="\n") as f: f.write(json.dumps(dict(buildings=out), separators=(",", ":")))
    print("ok:", sum(len(b["floors"]) for b in out), "floors,", os.path.getsize(path), "bytes")


if __name__ == "__main__": main()
