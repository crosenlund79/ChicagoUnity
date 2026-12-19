"""Draws the hybrid cars' detail sheets:  python Tools/art/hybrid_cars.py [--workers 2] [overlay ...]
                                        python Tools/art/hybrid_cars.py --preview OUT_DIR [overlay ...]

The hybrid ("vehicle mode 8" of ChicagoVisualLab v0.3.1) keeps every car's painted body, which turns smoothly, and lays
over it only the small hard parts of a pixel-art car: chrome, glass, lamps, tyres, signs and badges, drawn in fixed
directions so that the light on them stays put. Lettering, louvres, loads and the paint itself stay with the painting.

Every overlay is a model traced part by part from the game's own picture of the car (Resources/Art/cars), in map pixels at
the lab's 100 % (the size in Data/vehicles.json), nose +x, y to the car's right. The lab's seven traced cars are ported as
they were; the vans, trucks, the bus, the fire engine, the ambulance and the cabriolet are new, traced the same way.

Output, for each overlay and each car size (per cent of the 100 % size, redrawn on the same art-pixel grid, not scaled):
  Resources/Art/px/cars/OVERLAY_PCT.png   32 directions, 8 columns x 4 rows, direction k = row * 8 + col shows the nose at
                                          map angle k * 11.25 degrees (0 east, 90 south); the middle of a cell is the
                                          middle of the car. The game turns the nearest direction by what is left.
  Resources/Data/px_cars.json             directions, sizes, the overlay for every paint and the cell sizes.

--preview lays each overlay at 150 % over the body as the game draws it (and one car at 130 and 180 %) to check the fit.
"""
import json
import math
import multiprocessing
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from carkit import (AMBER, ART, BRASS, CHROME, GLASS, GLASS_D, GLASS_L, LAMP, LENS, P, SEAM, SLAT, TYRE,  # noqa: E402
                    WHITE, Car, drawn, low_priority, pale, png)

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES_DIR = os.path.join(ROOT, "Assets", "Chicago", "Resources")
OUT = os.path.join(RES_DIR, "Art", "px", "cars")
DIRS, COLS = 32, 8
SIZES = (130, 140, 150, 160, 170, 180)
OVERLAYS = {}       # name: (length, width at 100 %, model)

# the paint (Resources/Art/cars/NAME) each overlay lies on: the sedans are all the layered sedan, whatever their paint
PAINTS = {
    "sedan": "sedan", "sedan_b": "sedan", "sedan_maroon": "sedan", "sedan_black": "sedan",
    "coupe": "coupe", "coupe_b": "coupe", "lefty": "lefty", "police": "police", "taxi": "taxi",
    "cabriolet": "cabriolet", "cabriolet_b": "cabriolet",
    "bakery_van": "van", "van_plain": "van",
    "dump_truck": "dump_truck", "tow_truck": "tow_truck", "tow_truck_b": "tow_truck", "works_truck": "works_truck",
    "freight_truck": "freight_truck", "freight_truck_b": "freight_truck",
    "school_bus": "school_bus", "fire_engine": "fire_engine", "ambulance": "ambulance",
}


def overlay(length, width):
    def keep(f):
        OVERLAYS[f.__name__] = (length, width, f)
        return f
    return keep


# ------------------------------------------------------------------ shared parts


def glass(p, a, b, c, d, z, streak=True):
    """A pane, with the sky's light lying across one end of it."""
    p.quad(a, b, c, d, z, GLASS, bevel=.3)
    if streak:
        y = a[1] * .42
        p.stroke(a[0] + .5, y, b[0] - .4, y - 1.6, 2.0, z + .2, GLASS_L, power=1.2)


def louvres(p, x, count, y, z, paint):
    # every second art pixel, whatever the car's size: a larger car has more of them. The painting keeps them; drawn here
    # only for the light and the vote round the details
    for k in range(round(count * p.size)):
        at = (round(x * p.size / P) + k * 2 + .5) * P / p.size
        p.stroke(at, y - 1.2, at, y + 1.2, .95, z, pale(paint, .42), power=1.4, detail=False)


def tail_lamps(p, x, y, r=1.45, z=9):
    for s in (-1, 1):
        p.spot(x, y * s, r, z, LAMP, power=1.5, light=.8)


def middle_line(p):
    """y of a line one art pixel wide just right of the middle, at any size."""
    return p.snap(.01)


def headlamp(p, x, y, rim, lens, z=11, ahead=.6):
    p.spot(x, y, rim, z, "69707c", metal=.8, power=1.3)
    p.spot(x + ahead, y, lens, z + 1.5, LENS, light=.9, power=1.5, bevel=.6)


def grille(p, x0, x1, y0, y1, z):
    """A radiator: a chrome shell with a dark slat on every second art pixel row inside it."""
    p.quad((x0, y0), (x1, y0), (x1, y1), (x0, y1), z, CHROME, metal=.8, bevel=.6)
    first, last = math.ceil(y0 * p.size / P) + 1, math.floor(y1 * p.size / P) - 1
    for row in range(first, last, 2):
        y = (row + .5) * P / p.size
        p.stroke(x0 + .55, y, x1 - .55, y, .75 * P / p.size, z + .2, SLAT, power=1.5)


def bumper(p, x, half, width=1.6, z=9):
    """A straight bar across the nose, its ends rounded."""
    p.slab(x, 0, width, half * 2, z, CHROME, r=width / 2, detail=True, metal=.8, power=1.5)


# ------------------------------------------------------------------ the lab's small cars (make_cars.py, unchanged)


def chassis(p, paint, fender, board):
    front = [(5.5, 9.8), (8, 13.2), (12, 14.7), (15, 15.8), (20, 16.6), (24, 16.9), (30, 16.2), (34, 14.5), (37, 11.2), (38.6, 8.4)]
    rear = [(-35.7, 11.6), (-34.5, 13.5), (-32, 15.3), (-29, 16.5), (-20, 16.5), (-18.6, 15.2), (-16, 13.4), (-13.6, 10.1)]
    for s in (-1, 1):
        p.slab(-3, 11.6 * s, 26, 3.0, 3, board, bevel=.5)
        p.slab(-20.6, 16.2 * s, 3, 1.6, 2.5, TYRE)     # no detail of the hybrid's: it would stand out past the painted wing
        p.loft(front, 4, 6.5, fender, side=s, inner=[(5.5, 9.5), (30, 9.2), (38.6, 8.2)])
        p.loft(rear, 4, 6.5, fender, side=s, inner=[(-35.7, 11.2), (-34.7, 9.5), (-13.6, 9.9)])


def nose(p, from_x, paint):
    """Grille, headlamps, bumper, the bonnet's chrome line and its louvres."""
    last = None
    for k in range(-5, 6):
        y = k * 1.62
        q = 38.7 - 2.9 * (k / 5) ** 2, y
        if last:
            p.stroke(*last, *q, 1.5, 8, CHROME, metal=.8, power=1.5)
        last = q
    p.quad((32.6, -4.4), (35.4, -3.3), (35.4, 3.3), (32.6, 4.4), 13, CHROME, metal=.8, bevel=.8)
    p.quad((35.3, -3.3), (37.3, 0), (37.3, 0), (35.3, 3.3), 12, WHITE, bevel=.6)
    for y in (-2.9, -.98, .98, 2.9):
        p.stroke(32.9, y, 35, y, .8, 13.2, SLAT, power=1.5)
    p.stroke(from_x, P / 2, 31.5, P / 2, .9, 16.5, CHROME, metal=.8, power=1.5)
    p.stroke(30, P / 2, 33.4, P / 2, 1.3, 17, WHITE, power=1.6)
    for s in (-1, 1):
        p.spot(31.8, 7.7 * s, 2.7, 11, "69707c", metal=.8, power=1.3)
        p.spot(32.6, 7.7 * s, 1.7, 12.5, LENS, light=.9, power=1.5, bevel=.6)
        louvres(p, 15.2, 7, 5.6 * s, 14, paint)


def speedster(p, paint, fender, board):
    chassis(p, paint, fender, board)
    p.loft([(-37.6, .5), (-37, 3.2), (-35.5, 6), (-33, 7.9), (-28, 9), (-20, 9.7), (-12, 10.2), (0, 10.2), (6, 9.8), (14, 8.9), (22, 7.4), (28, 6), (32.6, 4.7)], 7, 8.5, paint)
    nose(p, 6.8, paint)


def open_coupe(p, paint, fender, seat, top):
    """The open coupe: cockpit, bench, wheel, folded top, a spare on each side."""
    speedster(p, paint, fender, fender)
    p.slab(-5.3, 0, 17.2, 17.2, 9, "2c1b14", r=3.2, bevel=.6)
    p.slab(-10.3, 0, 6.6, 15, 12, seat, r=2.6, bevel=2.4)
    p.stroke(-13, 0, -7.4, 0, .8, 12.2, SEAM, power=1.2, detail=False)
    p.slab(-16.4, 0, 4.7, 16, 14.5, top, r=1.2, bevel=1.4)
    with p.at(-2.4, -4.1):
        p.ring(2.6, 1.0, 13, "0f0f12", ry=3.1, over=True, power=1.6)
    p.detail("0f0f12", 0, 1.6)
    for s in (-1, 1):
        p.stroke(3.3, 8 * s, 6.1, 0, 1.25, 17, GLASS_L, power=1.6)
        p.spot(12.7, 11.6 * s, 3.5, 12, TYRE, ry=3.1, power=1.2)
        p.spot(12.7, 11.6 * s, 2.3, 12.4, WHITE, ry=1.9, power=1.3, bevel=.6)
        p.spot(12.7, 11.6 * s, .9, 12.8, "8d939c", power=1.2)
    p.spot(-31, 0, 1.25, 16, "7c828c", metal=.8, power=1.4)
    tail_lamps(p, -35.4, 7.2)


@overlay(80, 36)
def coupe(p):
    """cars/coupe and cars/coupe_b: the same parts, only the paint differs (the lab's two sheets are identical)."""
    open_coupe(p, "e9ddb4", "8e2129", "b02a2a", "b3936a")


@overlay(80, 36)
def lefty(p):
    """The closed coupe: black, a cream roof, exhaust pipes out of the bonnet, a trunk on the rack."""
    speedster(p, "2f2f38", "3a3a44", "2b2b32")
    for s in (-1, 1):
        for a, b in (((-31, 8.4), (-12, 9.2)), ((6, 8.0), (28, 6.0))):
            p.stroke(a[0], a[1] * s, b[0], b[1] * s, .7, 17, "8a7c58", power=1.3)
        for k in range(3):
            p.stroke(16.6 + k * 3.15, 6.5 * s, 18.8 + k * 3.15, 9.4 * s, 1.15, 15, CHROME, metal=.8, power=1.8)
        p.spot(4.1, 8 * s, 1.1, 14, CHROME, metal=.8, power=1.6)
    p.slab(-7.2, 0, 18.4, 16.4, 16, GLASS_D, r=4, detail=True, bevel=1.2)
    p.slab(-15.5, 0, 1.6, 7.2, 16.2, GLASS, detail=True)
    glass(p, (1.6, -7), (4.8, -5.9), (4.8, 5.9), (1.6, 7), 16)
    p.slab(-7, 0, 14.8, 14.2, 17, "eadfbd", r=3.6, dome=3.2, bevel=6)
    p.slab(-36.7, 0, 4.4, 11.8, 12, "744423", r=.8, detail=True, bevel=1)
    for y in (-3.8, 3.8):
        p.stroke(-38.6, y, -34.8, y, .9, 12.3, "b8a58c", power=1.5)
    tail_lamps(p, -35.1, 7.4)


def saloon(p, paint, roof, fender=None):
    """The small closed body the police and the cabs drive."""
    chassis(p, paint, fender or paint, "2c2c30")
    p.slab(-37.3, 0, 4.2, 12, 11, paint, r=1.3, bevel=1.5)
    p.loft([(-35.8, 5.6), (-35, 7), (-32.5, 9), (-14.5, 9.9), (4.5, 9.9), (10, 9.4), (18, 8.4), (26, 6.8), (32.7, 4.6)], 7, 8, paint)
    nose(p, 10, paint)
    p.stroke(-26, -8, -26, 8, .7, 15.5, SEAM, power=1.2, detail=False)
    p.slab(-5.2, 0, 21, 18.2, 17.5, roof, r=2.6, dome=3, bevel=7)
    glass(p, (5.1, -8.6), (9.5, -7), (9.5, 7), (5.1, 8.6), 17)
    p.quad((-19, -5.8), (-16.6, -6.6), (-16.6, 6.6), (-19, 5.8), 17, GLASS_D, bevel=.3)
    for s in (-1, 1):
        p.slab(-38.1, 9 * s, 1.3, 5, 7, "8d939c", r=.6, detail=True, power=1.5)
    tail_lamps(p, -33.9, 11.4, 1.5)


def belt(p, colour=GLASS_D):
    for s in (-1, 1):
        p.slab(-5, 10 * s, 19, 1.5, 16, colour, detail=True, power=1.3)


@overlay(80, 36)
def police(p):
    saloon(p, "262b39", "262b39")
    belt(p)
    # eighteen pixels are too few for the word POLICE: the white roof and a star have to say it
    p.slab(-4.2, 0, 17.6, 12.6, 21, WHITE, r=1, detail=True, bevel=.4)
    with p.at(-4.2, 0):
        for k in range(5):
            a = math.radians(-90 + 72 * k)
            p.line(0, 0, 3.6 * math.cos(a), 3.6 * math.sin(a), 1.7, 21.4, "2a3350", over=True, bevel=.2, power=1.4)
    p.detail("2a3350", 0, 1.4)
    p.spot(28.4, -12.6, 2.2, 13, CHROME, metal=.8)
    p.spot(28.4, -12.6, 1.5, 14, LAMP, light=.9, power=1.7)
    p.spot(8.4, -10.6, 1.3, 14, CHROME, metal=.8, power=1.6)


@overlay(80, 36)
def taxi(p):
    saloon(p, "dca32a", "27262a")
    # two art pixels to a check, an odd number of checks
    wide, n = 2.22 / p.size, round((9 * p.size - 1) / 2) * 2 + 1
    for s in (-1, 1):
        for k in range(n):
            p.slab(p.snap(-5.02 - (n - 1) / 2 * wide) + k * wide, 10.4 * s, wide, 1.9, 16, WHITE if k % 2 else "1c1c20", detail=True, power=1.1)
    p.slab(-4.4, 0, 8, 7.2, 22.5, "e8dcae", r=.8, detail=True, light=.8, bevel=.6)
    for k in (-1, 0, 1):        # nor do the four letters of TAXI fit: three dark marks, as a sign looks from far off
        p.slab(p.snap(-4.4) + k * 2 * P / p.size, 0, 1.0, 2.4, 23, "2a2620", detail=True, power=1.5)


@overlay(86, 34.4)
def sedan(p):
    """The layered sedan (cars/layered, Data/layered_sedan.json), in any of its coats: traced by the lab from its flat
    pictures cars/sedan_maroon and cars/sedan_black, which are the same car on the same 216 x 86 canvas."""
    paint, dark, insert, spare, light = "a3292d", "332a27", "5a453d", "a3292d", "b8695a"
    front = [(7, 12), (10, 13.1), (14, 15), (20, 16.2), (26, 16.4), (32, 15.5), (36, 13.6), (38.6, 11.2)]
    rear = [(-37.7, 11.6), (-36, 14), (-32, 15.8), (-28, 16.4), (-23, 16.2), (-19, 14.3), (-16, 11.9)]
    for s in (-1, 1):
        p.slab(-3.5, 13.7 * s, 28.4, 2.8, 3, "1e1e22", bevel=.4)
        p.quad((11.5, 6.8 * s), (33.4, 5.4 * s), (33.4, 10.6 * s), (11.5, 11.3 * s), 5, dark, detail=False, bevel=.5)
        p.loft(front, 5, 6.5, paint, side=s, inner=[(7, 11.6), (20, 10.8), (30, 10.4), (38.6, 10.5)])
        p.loft(rear, 5, 6.5, paint, side=s, inner=[(-37.7, 10.9), (-16, 11.3)])
        p.slab(-42.1, 9.2 * s, 1.5, 6.2, 8, CHROME, detail=True, metal=.8, power=1.5)
    p.slab(-40.8, 0, 4.8, 12.4, 11, TYRE, r=1.6, detail=True, bevel=1.4)
    p.slab(-40.2, 0, 2.6, 10.4, 12, spare, r=1.2, bevel=1.2)
    p.loft([(11.4, 7), (33.2, 5.7)], 10, 6.5, paint)
    p.loft([(-37.8, 6), (-37, 9), (-35, 10.6), (-24, 10.9), (-17.5, 11.9), (-15, 12.7), (4, 12.7), (8, 11.2), (11.8, 8.8)], 9, 7, paint)
    for x, h in ((-24.6, 10.4), (-34, 8.6)):
        p.stroke(x, -h, x, h, .75, 16.5, SEAM, power=1.15, detail=False)
    p.stroke(-33.2, -1.4, -33.2, 1.4, 1, 17, CHROME, metal=.8)
    p.slab(-7.8, 0, 25.4, 19.4, 19, paint, r=3.6, dome=2.8, bevel=6)
    p.slab(-7.6, 0, 15, 12.8, 22, insert, r=2.6, bevel=.5)
    for k in range(-2, 3):
        p.stroke(-13.6, k * 2.4, -1.6, k * 2.4, .7, 22.2, pale(insert, .72), power=1.25, detail=False)
    glass(p, (5.2, -10), (9.4, -9.1), (9.4, 9.1), (5.2, 10), 18)
    glass(p, (-24.3, -5), (-21.2, -5.8), (-21.2, 5.8), (-24.3, 5), 18, False)
    p.quad((33, -5.7), (36.6, -4.6), (36.6, 4.6), (33, 5.7), 14, CHROME, metal=.8, bevel=.7)
    p.quad((36.5, -4.6), (38.7, 0), (38.7, 0), (36.5, 4.6), 13, WHITE, bevel=.6)
    for y in (-4, -2.2, 0, 2.2, 4):
        p.stroke(33.4, y, 36, y, .85, 14.2, SLAT, power=1.5)
    for bar, deep in ((40.4, 1.2), (42.9, 1.4)):
        last = None
        for k in range(-6, 7):
            q = bar - deep * (k / 6) ** 2, k * 2.0
            if last:
                p.stroke(*last, *q, 1.35, 9, CHROME, metal=.8, power=1.4)
            last = q
    p.stroke(12, P / 2, 31.5, P / 2, .9, 17.2, CHROME, metal=.8, power=1.5)
    p.stroke(31, P / 2, 34, P / 2, 1.3, 17.6, WHITE, power=1.6)
    for s in (-1, 1):
        p.slab(-7, 11.1 * s, 14.8, 1.5, 18, GLASS, detail=True, power=1.4 if p.size == 1 else 2.4)
        p.stroke(40.2, 4.9 * s, 42.4, 4.9 * s, 1.2, 9.4, "8d939c", power=1.4)
        p.spot(34.8, 8.6 * s, 2.3, 12, "69707c", ry=2.1, metal=.8, power=1.3)
        p.slab(37, 8.6 * s, 1.7, 3.6, 12.6, LENS, r=.6, detail=True, light=.9, power=1.6)
        p.spot(-35.7, 13.3 * s, 1.55, 12, CHROME, metal=.6, power=1.3)
        p.spot(-35.7, 13.3 * s, 1.1, 12.6, LAMP, light=.8, power=1.9 if p.size == 1 else 3.5)     # or the larger cars lose them to the chrome
        louvres(p, 14.4, 8, 4.7 * s, 16, paint)
        p.stroke(-15, 12.2 * s, 4, 12.2 * s, .6, 17, light, power=1.2, detail=False)


# ------------------------------------------------------------------ new: traced from the game's pictures


@overlay(95.5, 36)
def cabriolet(p):
    """The touring cabriolet (cars/cabriolet, cream on maroon wings; cars/cabriolet_b, green on black: the same parts).
    Chrome nose, bumper and bonnet line, head and cowl lamps, the curved windscreen, the ivory wheel, fuel cap, tail lamps.
    The four round things in the cockpit are its passengers' hats: the painting keeps them."""
    paint, wing = "e6d9ae", "6a1c22"
    for s in (-1, 1):
        p.loft([(9, 10.4), (13, 13.6), (19, 15.6), (27, 16.4), (35, 15.6), (41, 13.2), (45, 10.4), (46.6, 8.6)], 4, 6.5, wing, side=s,
               inner=[(9, 9.6), (30, 9.2), (46.6, 8)])
        p.loft([(-46, 9.4), (-44, 12.8), (-40, 15.4), (-34, 16.6), (-28, 16), (-24, 13.6), (-22, 11)], 4, 6.5, wing, side=s,
               inner=[(-46, 8.8), (-22, 9.4)])
        p.slab(-6, 11.4 * s, 34, 2.6, 3, wing, bevel=.5)
    p.loft([(-46.4, .5), (-46, 3.4), (-44.5, 6.4), (-41, 8.6), (-34, 9.6), (-20, 9.9), (0, 9.9), (12, 9.6), (22, 8.8), (32, 7.2),
            (38, 5.6), (41.5, 3.6), (43.2, 1)], 7, 8.5, paint)
    p.slab(-6, 0, 34, 16.6, 9, "2a1a14", r=3, bevel=.6)               # the cockpit, x -23..11
    p.slab(-25, 0, 3.8, 15.4, 14.5, "b3936a", r=1, bevel=1.2)         # the folded top
    p.hoop(-2.8, -4.3, 2.2, .75, 13, "e8dcb4", power=1.6)             # the wheel, ivory
    p.spot(-2.8, -4.3, .7, 13.2, "c9b98a", power=1.6)
    p.curve([(11.0, -8.1), (13.6, 0), (11.0, 8.1)], 1.0, 17, GLASS_L, power=1.6)     # the windscreen, a shallow V
    y = middle_line(p)
    p.stroke(15, y, 39.6, y, .9, 16.5, CHROME, metal=.8, power=1.5)
    # the nose: a round chrome shell with its slats, and the thin bumper curved round it
    p.spot(42.4, 0, 2.6, 13, CHROME, ry=3.6, metal=.8, power=1.3)
    for row in range(-3, 3):
        yy = (2 * row + .5) * P / p.size
        if abs(yy) < 2.6:
            p.stroke(41.4, yy, 43.6, yy, .7 * P / p.size, 13.3, SLAT, power=1.5)
    p.curve([(43.4, -8.2), (45.2, -5.6), (46.4, -2.2), (46.6, 0), (46.4, 2.2), (45.2, 5.6), (43.4, 8.2)], 1.0, 9, CHROME, metal=.8, power=1.5)
    for s in (-1, 1):
        headlamp(p, 39.4, 7.7 * s, 2.0, 1.3, z=11, ahead=.5)
        p.spot(20.5, 11.5 * s, 2.2, 11, "69707c", ry=1.6, metal=.8, power=1.3)    # the cowl lamps on the wings
        p.spot(21.3, 11.5 * s, 1.3, 12.2, LENS, ry=1.1, light=.9, power=1.5, bevel=.6)
    p.spot(-37.6, 0, 1.2, 16, "7c828c", metal=.8, power=1.4)
    tail_lamps(p, -43.2, 7.2, 1.1)


def van_body(p, paint):
    for s in (-1, 1):
        p.slab(-27.2, 14.6 * s, 11, 4.6, 3, "1e1e22", r=1)               # the rear tyres under the box
        p.slab(17.4, 12 * s, 9, 2.4, 3, "1e1e22")                         # the steps
        p.loft([(25, 12.6), (28, 15.2), (33, 16.2), (38, 15.8), (42, 14), (44.4, 11.2)], 4, 6, paint, side=s, inner=[(25, 8), (44.4, 8)])
    p.loft([(25.4, 8.2), (36, 7.8), (38.6, 6.4)], 8, 5.5, paint)
    p.slab(-14.5, 0, 55.4, 25.4, 18, paint, r=2.5, dome=2, bevel=5)      # the box, x -42.2..13.2
    p.slab(17.6, 0, 9.4, 22.4, 17, paint, r=2, dome=2, bevel=4)          # the cab's roof


@overlay(89, 38)
def van(p):
    """The delivery van (cars/bakery_van and cars/van_plain: the same body; KOWALSKI'S BAKERY and the plain van's roof
    load stay with the painting). Windscreen, the bonnet's chrome line, grille, bumper, headlamps, tail lamps."""
    van_body(p, "2f4a3e")
    p.slab(23.6, -.2, 3.2, 18.8, 16.5, GLASS, r=1, detail=True, bevel=.3)
    p.stroke(24.2, -5.5, 24.6, -8.2, 1.3, 16.8, GLASS_L, power=1.4)
    y = middle_line(p)
    p.stroke(26.4, y, 38.2, y, .9, 13.5, CHROME, metal=.8, power=1.5)
    grille(p, 38.4, 41.3, -5.5, 5.6, 12)
    bumper(p, 43.05, 10.6, 1.6)
    for s in (-1, 1):
        headlamp(p, 40.2, 11.55 * s, 1.8, 1.15, ahead=.4)
        p.spot(-40.4, 12.2 * s, 1.3, 19.5, LAMP, power=1.5, light=.8)


def brennan(p, dx, paint):
    """The Brennan trucks' cab and front end, traced from cars/tow_truck. The tow and works trucks have it where it is;
    the dump truck's is the same, 8.8 further forward."""
    def at(points):
        return [(x + dx, y) for x, y in points]
    for s in (-1, 1):
        p.slab(11.5 + dx, 16.4 * s, 19, 3.4, 3, "1e1e22")                    # the steps, x 2..21
        p.loft(at([(21, 15), (24, 18.4), (30, 19.7), (37, 19.5), (42, 17.6), (45, 14.2), (46.6, 11)]), 4, 6, paint, side=s,
               inner=at([(21, 10.6), (46.6, 10.6)]))
    p.loft(at([(21, 10.5), (36, 10.4), (39.8, 9.2)]), 8, 6, paint)          # the bonnet
    p.slab(10.2 + dx, 0, 15.6, 29, 18, paint, r=2.5, dome=2, bevel=4)        # the cab's roof, x 2.4..18
    p.slab(19.35 + dx, -.2, 3.1, 27, 17, GLASS, r=1.2, detail=True, bevel=.3)
    p.stroke(19.9 + dx, -6, 20.3 + dx, -11, 1.3, 17.3, GLASS_L, power=1.4)
    y = middle_line(p)
    p.stroke(21.2 + dx, y, 39.4 + dx, y, .9, 14.5, CHROME, metal=.8, power=1.5)
    grille(p, 40 + dx, 43.4 + dx, -8.8, 8.6, 12)
    bumper(p, 45.5 + dx, 12.7, 1.9)
    for s in (-1, 1):
        headlamp(p, 39.6 + dx, 13.65 * s, 2.0, 1.15, ahead=.5)


def flatbed(p, colour):
    p.slab(-22.6, 0, 49.2, 34.4, 8, colour)                       # x -47.2..2, y +-17.2
    p.slab(2.6, 0, 2.2, 38.4, 20, "5a1c1c", r=.8)                 # the headboard behind the cab
    for s in (-1, 1):
        p.slab(-26.6, 19.2 * s, 17, 4.6, 3, "1e1e22", r=1.2)      # the rear tyres


@overlay(94.4, 44)
def tow_truck(p):
    """Brennan's tow truck (cars/tow_truck; cars/tow_truck_b only changes the cab's colour and the door's word): the
    front end, the winch drum and the hook's eye on the yellow boom (the boom itself is painted), tail lamps."""
    brennan(p, 0, "2b3a30")
    flatbed(p, "45464a")
    for s in (-1, 1):
        p.stroke(-44, .8 * s, -6.6, 13 * s, 1.6, 12, "c9a23a", detail=False)
    p.slab(-25.8, -1.3, 2.6, 5.4, 13.5, CHROME, r=1.2, detail=True, metal=.8, power=1.5)
    p.spot(-44.2, 0, 1.4, 12.5, "5a5e66", metal=.8, power=1.4)
    for s in (-1, 1):
        p.spot(-45.8, 15.1 * s, 1.3, 9, LAMP, power=1.5, light=.8)


@overlay(94.4, 44)
def works_truck(p):
    """The streets department's truck (cars/works_truck): the Brennan front end, and on its bed the striped barrier, the
    warning lamp, the lantern on the tarpaulin and the cable drum's hub; tail lamps."""
    brennan(p, 0, "2e3238")
    flatbed(p, "8a6a44")
    p.slab(-38.2, 8.3, 12.4, 13.6, 12, "4a5650", r=.8)                # the tarpaulin
    p.spot(-14, 6, 7.4, 11, "3a2a1e", bevel=2.5, detail=False)        # the cable drum
    p.spot(-14, 6, 1.4, 14.5, CHROME, metal=.8, power=1.5)
    # the barrier: a white board striped red in a dark frame
    p.slab(-26.9, -2.4, 9.4, 4.6, 12, "2a2620", r=.3, detail=True, power=1.2)
    p.slab(-26.9, -2.4, 8.4, 3.6, 12.4, WHITE, detail=True, power=1.3, bevel=.3)
    for k in range(4):
        x = -29.9 + k * 2.3
        p.stroke(x - .7, -.8, x + .7, -4.0, .9, 12.6, LAMP, power=1.6)
    p.spot(-26.6, 9.2, 1.8, 12.5, "e0482e", light=.85, power=1.6)   # the warning lamp
    p.spot(-38.2, 8.3, 1.1, 13.5, AMBER, light=.9, power=1.6)       # the lantern
    for s in (-1, 1):
        p.spot(-45.6, 15.2 * s, 1.25, 9, LAMP, power=1.5, light=.8)


@overlay(112, 44)
def dump_truck(p):
    """Brennan's dump truck (cars/dump_truck): the Brennan front end 8.8 further forward, the tailgate's hinges and tail
    lamps. The red bed and its load of coal stay painted."""
    brennan(p, 8.8, "2b3a30")
    p.slab(-21.5, 0, 69, 37, 12, "7a2a22", r=1)                     # the bed, x -56..13
    p.slab(-20.5, 0, 63, 31, 13, "2a2a2c")                          # its load
    for s in (-1, 1):
        p.slab(-29.5, 19.6 * s, 17, 3.6, 3, "1e1e22", r=1.2)
        p.slab(-54.5, 12.5 * s, 1.3, 2.2, 13.5, CHROME, r=.5, detail=True, metal=.8, power=1.5)
        p.spot(-52.8, 17.2 * s, 1.3, 13.5, LAMP, power=1.5, light=.8)


@overlay(112, 44)
def freight_truck(p):
    """The harbor's freight trucks (cars/freight_truck, _b: another cab, another canvas): the Brennan front end where the
    dump truck has it, the canvas' hoops, the crates at the tail, tail lamps."""
    brennan(p, 8.8, "5a2622")
    p.slab(-22.5, 0, 65, 34.8, 12, "8a6a44", r=.8)
    p.slab(-16, 0, 47, 32.8, 17, "7e7e62", r=2.4, dome=3, bevel=5)
    for s in (-1, 1):
        p.slab(-30, 19.6 * s, 18, 3.6, 3, "1e1e22", r=1.2)
        for x in (-53, -40, -27, -14, -1, 8):
            p.slab(x, 17.1 * s, 1.5, 1.8, 18, "5a4028", r=.2, detail=True, power=1.3)
        p.spot(-54.6, 15.2 * s, 1.3, 13.5, LAMP, power=1.5, light=.8)


@overlay(140, 42)
def school_bus(p):
    """St. Brendan's school bus (cars/school_bus): the side windows with their posts, windscreen, grille and starting
    handle, bumper, headlamps, tail lamps. The lettering and the roof hatches stay painted."""
    paint = "e8a92a"
    for s in (-1, 1):
        p.loft([(50, 12.4), (53, 16.6), (58, 18.4), (64, 18), (68, 15.6), (70, 12.6)], 4, 6, "1e1e22", side=s, inner=[(50, 9.6), (70, 9.6)])
    p.loft([(49.8, 10), (62, 9.8), (64, 8.6)], 8, 5.5, paint)                       # the bonnet
    p.slab(-11.2, 0, 115.8, 37.4, 18, paint, r=3, dome=2.5, bevel=6)                # the body, x -69.1..46.7
    # the windows, a post between each pair, along both sides
    posts = (-57, -48.4, -40.1, -31.5, -22.6, -13.8, -5.4, 3.3, 11.7, 20.6, 29.4, 37.7, 46.7)
    for y in (-16.2, 15.85):
        p.slab((posts[0] + posts[-1]) / 2, y, posts[-1] - posts[0], 2.0, 20.6, GLASS_D, detail=True, power=1.4, bevel=.3)
        for x in posts:
            p.slab(x, y, 1.0, 2.2, 21, "e2d6ae", detail=True, power=1.7, bevel=.2)
    p.slab(48.7, -.4, 2.8, 27.6, 17, GLASS, r=1.2, detail=True, bevel=.3)
    p.stroke(49.3, -6, 49.6, -12, 1.3, 17.3, GLASS_L, power=1.4)
    # the radiator shell: the painting shows it lit on its upper half and lost in shadow below
    p.spot(66.2, -5.3, 1.8, 13, CHROME, ry=4.2, metal=.8, power=1.3)
    for row in range(-8, -1, 2):
        yy = (row + .5) * P / p.size
        if -9 < yy < -1.8:
            p.stroke(65.2, yy, 67.2, yy, .7 * P / p.size, 13.3, SLAT, power=1.5)
    p.stroke(62.3, -4.7, 65, -4.7, .9, 14, CHROME, metal=.8, power=1.6)            # the starting handle
    bumper(p, 69.5, 12.4, 1.4)
    for s, y in ((-1, -13.4), (1, 13.15)):
        headlamp(p, 64.5, y, 1.9, 1.2, ahead=.5)
    p.spot(-66.8, -15.5, 1.55, 20, LAMP, power=1.5, light=.8)
    p.spot(-66.8, 15.8, 1.55, 20, LAMP, power=1.5, light=.8)


@overlay(130, 45)
def fire_engine(p):
    """Engine 12 (cars/fire_engine): bumper, grille, headlamps and the spotlight, the brass siren, the red beacon, the
    windscreen, the pump's three gauges, the hose couplings, the rear step, tail lamps. Ladders and hose stay painted."""
    paint = "c22a22"
    for s in (-1, 1):
        p.loft([(27, 14), (32, 19.6), (40, 21.4), (48, 20.8), (54, 19), (57, 16.4), (58.4, 13)], 4, 6.5, paint, side=s, inner=[(27, 11), (58.4, 11)])
        p.slab(-39, 19.4 * s, 20, 5, 4, paint, r=2.4, dome=4, bevel=2.4)          # the rear wings
        p.slab(-4, 18.4 * s, 62, 2.4, 4, "7a7e84")                                 # the boards
    p.loft([(30.4, 10.4), (50, 10.2), (56.4, 8.6)], 8, 6, paint)                      # the bonnet
    p.slab(-25.4, 0, 76.4, 31, 13, paint, r=1.5)                                     # the body, x -63.6..12.8
    p.slab(-29, 0, 56, 19, 15, "d8c48a")                                             # the hose
    p.slab(19.4, 0, 6, 24, 10, "1a1414")                                             # the open cab
    p.slab(28.8, -.6, 3.2, 26, 15.5, GLASS, r=1.2, detail=True, bevel=.3)
    p.stroke(29.4, -6, 29.8, -11, 1.3, 15.8, GLASS_L, power=1.4)
    grille(p, 53.8, 57.4, -8.2, 8.4, 12)
    p.curve([(57.4, -13.8), (58.9, -10), (60, -5), (60.4, 0), (60, 5), (58.9, 10), (57.4, 13.8)], 1.1, 9, CHROME, metal=.8, power=1.5)
    headlamp(p, 53.2, -17.0, 2.2, 1.45, ahead=.6)
    headlamp(p, 53.2, 16.6, 2.2, 1.45, ahead=.6)
    p.slab(46.3, -17.5, 3.6, 2.2, 12.5, CHROME, r=1, detail=True, metal=.8, power=1.5)  # the spotlight
    p.spot(48.1, -17.5, .9, 13.5, LENS, light=.9, power=1.6, bevel=.5)
    p.spot(32.8, .4, 2.3, 13, BRASS, metal=.8, power=1.4)                                 # the siren
    p.hoop(24.4, -8.5, 2.1, .8, 12, "2a1a1a", power=1.5)                                 # the beacon in its rim
    p.spot(24.4, -8.5, 1.7, 12.5, LAMP, light=.85, power=1.6)
    for y in (-5.4, -.2, 5.0):
        p.spot(6.8, y, 1.5, 15.5, CHROME, metal=.8, power=1.4)                           # the pump's gauges
    for x in (-48, -24.4):
        p.spot(x, .3, 1.15, 16.5, BRASS, metal=.8, power=1.6)                            # hose couplings
    p.slab(-63.05, 0, 2.1, 19, 9, CHROME, r=.7, detail=True, metal=.8, power=1.5)        # the rear step
    p.spot(-47.7, -17.1, 1.3, 9, LAMP, power=1.5, light=.8)
    p.spot(-47.7, 17.3, 1.3, 9, LAMP, power=1.5, light=.8)


@overlay(92, 37)
def ambulance(p):
    """The ambulance (cars/ambulance, which the café scene sends): the windscreen, the red lamp and the siren on the roof,
    the mirror, grille, the curved bumper, headlamps, the back doors' handles, tail lamps. The word stays painted."""
    paint = "e6e2d6"
    for s in (-1, 1):
        p.loft([(18, 9), (22, 15.6), (28, 17.4), (35, 17), (40, 15), (42.4, 12)], 4, 6, "1e1e22", side=s, inner=[(18, 7), (42.4, 7)])
        p.slab(-28, 14.2 * s, 22, 5, 3, "1e1e22", r=2)                                 # the rear wings
    p.loft([(19.6, 7), (34, 6.6), (37.6, 5.4)], 8, 5.5, paint)                         # the bonnet
    p.slab(-13.6, 0, 60, 24.6, 18, paint, r=2.5, dome=2, bevel=5)                      # the body, x -43.6..16.4
    p.slab(17.2, -.6, 3.4, 20.6, 16.5, GLASS, r=1, detail=True, bevel=.3)
    p.stroke(17.8, -4.5, 18.1, -8.5, 1.2, 16.8, GLASS_L, power=1.4)
    p.spot(12.3, -.4, 2.0, 21, LAMP, light=.9, power=1.6)                              # the red lamp
    p.slab(10.6, -3, 2.6, 1.7, 21.5, CHROME, r=.8, detail=True, metal=.8, power=1.5)  # the siren
    p.spot(17.6, -11.6, .85, 17, CHROME, metal=.8, power=1.6)                          # the mirror
    grille(p, 37.6, 40.6, -4.8, 4.9, 11)
    p.curve([(40.2, -10.8), (41.6, -7), (42.4, -2.5), (42.5, 0), (42.4, 2.5), (41.6, 7), (40.2, 10.8)], 1.1, 9, CHROME, metal=.8, power=1.5)
    headlamp(p, 38.3, -13.6, 1.8, 1.15, ahead=.4)
    headlamp(p, 38.3, 13.4, 1.8, 1.15, ahead=.4)
    for y in (-1.5, 1.5):
        p.slab(-42.5, y, .9, 1.3, 18.5, CHROME, r=.3, detail=True, metal=.8, power=1.7)  # the back doors' handles
    p.spot(-35.5, -13.2, 1.0, 9, LAMP, power=1.6, light=.8)
    p.spot(-35.5, 13.2, 1.0, 9, LAMP, power=1.6, light=.8)


# ------------------------------------------------------------------ sheets


def reach(name, size):
    """Half the side of the square a drawing needs, in art pixels: the car's corner, turned, with room to spare."""
    length, width, _ = OVERLAYS[name]
    return math.ceil((math.hypot(length / 2, width / 2) * size + 3) / ART)


def drawing(job):
    name, size, k = job
    p = Car(k * 360 / DIRS, size, 2 * reach(name, size))
    OVERLAYS[name][2](p)
    return drawn(p, size)


def sheet(name, pct, pool):
    """The 32 directions on one sheet, each cell cut to the smallest even square that holds every one of them."""
    cells = list(pool.imap(drawing, [(name, pct / 100, k) for k in range(DIRS)]))
    half = cells[0].shape[0] // 2
    need = 0
    for a in cells:
        ys, xs = np.nonzero(a[..., 3])
        if len(xs):
            need = max(need, half - xs.min(), xs.max() + 1 - half, half - ys.min(), ys.max() + 1 - half)
    side = int(2 * (need + 1))  # one clear pixel all round, for smooth filtering at the edge
    cut = np.s_[half - side // 2:half + side // 2, half - side // 2:half + side // 2]
    out = np.zeros((DIRS // COLS * side, COLS * side, 4), np.uint8)
    for k, a in enumerate(cells):
        r, c = divmod(k, COLS)
        out[r * side:(r + 1) * side, c * side:(c + 1) * side] = a[cut]
    return out, side


def build(names, workers, sizes=SIZES):
    os.makedirs(OUT, exist_ok=True)
    manifest_path = os.path.join(RES_DIR, "Data", "px_cars.json")
    cells = {}
    try:
        with open(manifest_path, encoding="utf8") as f:
            cells = json.load(f).get("cells", {})      # the sizes and overlays not drawn this time keep their cells
    except (OSError, ValueError):
        pass
    total, rgba = 0, {pct: 0 for pct in SIZES}
    with multiprocessing.Pool(workers, initializer=low_priority, maxtasksperchild=64) as pool:
        for name in names:
            for pct in sizes:
                out, side = sheet(name, pct, pool)
                path = os.path.join(OUT, f"{name}_{pct}.png")
                png(out, path)
                cells.setdefault(name, {})[str(pct)] = [side, side]
                print(f"{name} {pct}%: cell {side}, sheet {out.shape[1]} x {out.shape[0]}, {os.path.getsize(path) / 1024:.0f} KB", flush=True)
    manifest = {"dirs": DIRS, "cols": COLS, "art_pixel": round(ART, 7), "sizes": list(SIZES), "paints": PAINTS,
                "cells": {n: cells[n] for n in OVERLAYS if n in cells}}
    with open(manifest_path, "w", encoding="utf8") as f:
        json.dump(manifest, f, indent=1)
        f.write("\n")
    for n, by in manifest["cells"].items():
        for pct, (w, h) in by.items():
            total += os.path.getsize(os.path.join(OUT, f"{n}_{pct}.png"))
            rgba[int(pct)] += w * COLS * h * (DIRS // COLS) * 4
    print(f"on disk {total / 2 ** 20:.1f} MB; as RGBA per size: " + ", ".join(f"{p}% {v / 2 ** 20:.1f} MB" for p, v in rgba.items()))


# ------------------------------------------------------------------ the check: each overlay on its painted body


def body(paint, pct):
    """The painted body as the game draws it, in map pixels: the picture stretched to its display size, or the layered
    sedan's intact parts on their canvas."""
    if paint == "sedan":
        with open(os.path.join(RES_DIR, "Data", "layered_sedan.json"), encoding="utf8") as f:
            m = json.load(f)
        art = os.path.join(RES_DIR, "Art", "cars", "layered")
        w, h = (int(v) for v in m["canvas"])
        canvas = Image.new("RGBA", (w, h))
        for layer in m["layers"]:
            if layer.get("shadow"):
                continue
            if layer.get("wheel"):
                wheel = Image.open(os.path.join(art, "wheel.png")).convert("RGBA")
                canvas.alpha_composite(wheel, (round(layer["at"][0] - wheel.width / 2), round(layer["at"][1] - wheel.height / 2)))
                continue
            first = next((i for i in layer["images"] if i), None)
            if first:
                canvas.alpha_composite(Image.open(os.path.join(art, first + ".png")).convert("RGBA"))
        return canvas, (86 * pct / 100, 86 * pct / 100 * h / w)
    with open(os.path.join(RES_DIR, "Data", "vehicles.json"), encoding="utf8") as f:
        types = json.load(f)
    size = next(t["size"] for t in types.values() if "cars/" + paint in t["paints"]) if paint != "ambulance" else (92, 37)
    return Image.open(os.path.join(RES_DIR, "Art", "cars", paint + ".png")).convert("RGBA"), (size[0] * pct / 100, size[1] * pct / 100)


def composite(paint, name, pct, k, zoom, sheet_img, side, with_overlay=True):
    pic, (w, h) = body(paint, pct)
    pic = pic.convert("RGBa").resize((round(w * zoom), round(h * zoom)), Image.LANCZOS)
    angle = k * 360 / DIRS
    pic = pic.rotate(-angle, Image.BICUBIC, expand=True).convert("RGBA")
    span = round(side * ART * zoom) + 8
    out = Image.new("RGBA", (max(span, pic.width), max(span, pic.height)), (88, 92, 96, 255))
    out.alpha_composite(pic, ((out.width - pic.width) // 2, (out.height - pic.height) // 2))
    if with_overlay:
        r, c = divmod(k, COLS)
        cell = sheet_img.crop((c * side, r * side, (c + 1) * side, (r + 1) * side))
        big = cell.resize((round(side * ART * zoom),) * 2, Image.NEAREST)
        out.alpha_composite(big, ((out.width - big.width) // 2, (out.height - big.height) // 2))
    return out


def preview(folder, names):
    os.makedirs(folder, exist_ok=True)
    shown = {n: [p for p, o in PAINTS.items() if o == n] for n in names}
    for name in names:
        for paint in shown[name]:
            if paint in ("sedan_b", "sedan_maroon", "sedan_black"):
                continue
            img = Image.open(os.path.join(OUT, f"{name}_150.png")).convert("RGBA")
            side = img.width // COLS
            big = [composite(paint, name, 150, 0, 6, img, side, False), composite(paint, name, 150, 0, 6, img, side)]
            row = [composite(paint, name, 150, k, 3, img, side) for k in (3, 8, 13, 20, 27)]
            W = max(sum(i.width for i in big), sum(i.width for i in row))
            out = Image.new("RGBA", (W, max(i.height for i in big) + max(i.height for i in row)), (60, 64, 68, 255))
            x = 0
            for i in big:
                out.alpha_composite(i, (x, 0))
                x += i.width
            x = 0
            for i in row:
                out.alpha_composite(i, (x, max(i.height for i in big)))
                x += i.width
            out.convert("RGB").save(os.path.join(folder, f"{paint}_150.png"))
            print(os.path.join(folder, f"{paint}_150.png"))
    for name in ("taxi", "tow_truck"):          # the other sizes: the body scaled by pct / 150, the details redrawn
        if name not in names or not all(os.path.exists(os.path.join(OUT, f"{name}_{pct}.png")) for pct in (130, 180)):
            continue
        parts = []
        for pct in (130, 180):
            img = Image.open(os.path.join(OUT, f"{name}_{pct}.png")).convert("RGBA")
            side = img.width // COLS
            parts += [composite(name, name, pct, k, 4, img, side) for k in (0, 5)]
        out = Image.new("RGBA", (sum(i.width for i in parts), max(i.height for i in parts)), (60, 64, 68, 255))
        x = 0
        for i in parts:
            out.alpha_composite(i, (x, 0))
            x += i.width
        out.convert("RGB").save(os.path.join(folder, f"{name}_130_180.png"))
        print(os.path.join(folder, f"{name}_130_180.png"))


def main():
    args = sys.argv[1:]
    low_priority()
    if args[:1] == ["--preview"]:
        preview(args[1], args[2:] or list(OVERLAYS))
        return
    workers, sizes = 1, SIZES
    while args[:1] in (["--workers"], ["--sizes"]):
        if args[0] == "--workers":
            workers = max(1, min(2, int(args[1])))      # a shared machine: never more than two
        else:
            sizes = tuple(int(v) for v in args[1].split(","))
        args = args[2:]
    build(args or list(OVERLAYS), workers, sizes)


if __name__ == "__main__":
    main()
