"""Pixel-art furniture and small props (U008.5):  python Tools/art/pixel_props.py [kind ...]

Ported from ChicagoVisualLab's make_props.py / make_rooms.py and extended to the game's other pieces. Each piece is
modelled part by part (propkit) in map pixels about the middle of its painted picture, with the painted layout's sizes and
places, then finished as pixel art: one PNG pixel is one art pixel (ART map pixels), light from the upper left.

Writes Resources/Art/px/<kind>.png at round(display_size / ART + 2) pixels (the object plus a pixel of outline all round)
and Resources/Data/px_props.json, the list of them with their sizes. The game draws a pixel picture at its size x ART,
centred and turned like the painted one.
"""
import json
import math
import os
import random
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from propkit import ART, Prop, bleed  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES = os.path.join(ROOT, "Assets", "Chicago", "Resources")
OUT = os.path.join(RES, "Art", "px")

WOOD, WOOD_L, WOOD_D = "6e4126", "8f5a34", "45281a"
IRON, IRON_L = "24262c", "4a4f5a"
BRASS = "d9ac4a"
STONE, STONE_L, STONE_D, MOSS = "8d8f8c", "b4b4ac", "5c6062", "56683f"
PAPER, INK = "e6dfc8", "57534a"
RED, CREAM, GREEN = "b3282a", "efe6d0", "2f6b46"
LEATHER, VELVET, STEEL, TIN = "8a3a22", "8e1f28", "8d939c", "b9c4cc"
OAK, OAK_L, BAIZE, GLASS, GLOW = "7a4a2a", "8d5834", "24694a", "9db7c4", "ffe2a0"

PIECES = {}


def piece(kind, scale=1.0, ground=True, outline=True):
    def keep(f):
        PIECES[kind] = (f, scale, ground, outline)
        return f
    return keep


def slab(p, x, y, w, h, z, c, r=0.0, turn=0, **k):
    with p.at(x, y, turn):
        return p.box(w, h, z, c, r=r, over=True, **k)


def dot(p, x, y, r, z, c, **k):
    with p.at(x, y):
        return p.disc(r, z, c, over=True, **k)


def chair_at(p, x, y, turn=0, seat=4.3, back=5.0, z=6, span=56, colour="8c3a2c"):
    """A bentwood chair, its back towards -y before it is turned."""
    with p.at(x, y, turn):
        p.disc(seat, z, colour, bevel=seat * .5)
        p.ring(seat - .4, 1.0, z, WOOD, bevel=.5)
        last = None
        for k in range(-4, 5):
            a = math.radians(-90 + k * span / 4)
            q = back * math.cos(a), back * math.sin(a)
            if last:
                p.line(*last, *q, 1.6, z + 6, WOOD_L if k < 1 else WOOD, bevel=.6)
            last = q


def crate_at(p, x, y, w, h, turn=0, z=14, colour=WOOD_L, brace=True, cross=False):
    """A plank crate: its rim, the boards and a diagonal brace (or two)."""
    with p.at(x, y, turn):
        p.box(w, h, z, colour, bevel=1)
        if not cross:
            for k in range(1, 4):
                yy = -h / 2 + k * h / 4
                p.line(-w / 2 + 1, yy, w / 2 - 1, yy, .8, z + .1, WOOD, over=True, bevel=.2, power=1.3)
        if brace:
            p.line(-w / 2 + 1.5, -h / 2 + 1.5, w / 2 - 1.5, h / 2 - 1.5, 1.4 if cross else 2.0, z + 1, "6a4428" if cross else "a86d42", over=True)
        if cross:
            p.line(w / 2 - 1.5, -h / 2 + 1.5, -w / 2 + 1.5, h / 2 - 1.5, 1.4, z + 1, "6a4428", over=True)
        rim = 1.6 if cross else 2.2
        for xx, yy, ww, hh in ((0, -h / 2 + rim / 2, w, rim), (0, h / 2 - rim / 2, w, rim), (-w / 2 + rim / 2, 0, rim, h), (w / 2 - rim / 2, 0, rim, h)):
            slab(p, xx, yy, ww, hh, z + 1.4, "a86d42")


def columns(p, x0, x1, every=1):
    """The middles of every `every`-th column of art pixels between x0 and x1 (top-level map pixels)."""
    first = math.ceil((x0 + p.w / 2) / ART - .5)
    return [(k + .5) * ART - p.w / 2 for k in range(first, p.aw) if (k + .5) * ART - p.w / 2 <= x1][::every]


def frame_at(p, x, y, w, h, z, wood, inner, border=1.6, **k):
    """A picture frame on a wall: the moulding and what's in it."""
    slab(p, x, y, w, h, z, wood, bevel=.8)
    return slab(p, x, y, w - 2 * border, h - 2 * border, z + .2, inner, bevel=.3, **k)


def stone_face(p, w, h, c, arch=True, shoulder=False, grass=True, seed=1):
    """A headstone seen from the path: its face leaning back a little, the top edge catching the light."""
    top = -h / 2
    if arch:
        with p.at(0, top + h + .01):
            p.arch(w + .4, h + .4, 8, STONE_D, bevel=.6)
            with p.at(0, 0):
                p.arch(w - .8, h - 1.4, 9, c, bevel=.6, over=True, light=.6)
        with p.at(0, top + h * .5):
            hit = p.M > 0
    else:
        if shoulder:
            pts = [(-w / 2, top + 1.6), (-w / 2 + 1.6, top), (w / 2 - 1.6, top), (w / 2, top + 1.6), (w / 2, top + h), (-w / 2, top + h)]
        else:
            pts = [(-w / 2, top), (w / 2, top), (w / 2, top + h), (-w / 2, top + h)]
        p.poly(pts, 8, STONE_D, bevel=.6)
        p.poly([(x * (w - 1.2) / w, y * (h - 1.4) / h + .3) for x, y in pts], 9, c, bevel=.6, over=True, light=.6)
    p.line(-w / 2 + 1.4, top + .9, w / 2 - 1.4, top + .9, 1.0, 9.4, STONE_L, over=True, bevel=.2, light=.95, power=1.4)
    if grass:
        rnd = random.Random(seed)
        for _ in range(5):
            dot(p, rnd.uniform(-w / 2, w / 2), h / 2 - .6, rnd.uniform(.9, 1.5), 9.6, rnd.choice((MOSS, "3f6c36")), bevel=.4, light=.55)


# ================================================================== seats and tables

@piece("interiors/chair")
def chair(p):
    chair_at(p, 0, .6, seat=4.3, back=4.9)


@piece("interiors/stool", scale=.87)
def stool(p):
    p.disc(6, 8, "8d929c", bevel=1.2, metal=.4)
    p.disc(5, 9, RED, bevel=3, over=True)


@piece("interiors/armchair")
def armchair(p):
    p.box(17, 18, 8, LEATHER, r=3.5, bevel=2)
    slab(p, 0, 1.5, 9.5, 12, 7, "a34a2c", r=2, bevel=1.5)
    slab(p, 0, -7, 15, 3.6, 13, "74301c", r=1.6, bevel=1.4)


@piece("interiors/couch")
def couch(p):
    p.box(48.6, 16, 8, "4a2a20", r=3, bevel=1.8)
    for k in (-1, 0, 1):
        slab(p, k * 12.6, 1.8, 11.8, 9.4, 8.4, "6a3c2c", r=1.2, bevel=1.2)
    slab(p, 0, -5.8, 44, 3.4, 13, "3c2119", r=1.5, bevel=1.4)


@piece("interiors/barber_chair")
def barber_chair(p):
    p.box(25, 17, 9, TIN, r=3, metal=.5, bevel=1.6)
    slab(p, -1, 0, 16, 13, 11, VELVET, r=3, bevel=2.4)
    slab(p, -11.5, 0, 6, 8.4, 13, "a82c34", r=2, bevel=1.8)
    slab(p, 12.5, 0, 4.5, 10, 6, TIN, r=1, metal=.6)
    for y in (-7.6, 7.6):
        slab(p, -1, y, 13, 2.4, 13, CREAM, r=1, bevel=.8)


@piece("interiors/table_club")
def table_club(p):
    for a in (-73, 45, 172):
        chair_at(p, 17.7 * math.cos(math.radians(a)), 17.7 * math.sin(math.radians(a)), a + 90, seat=3.9, back=6.0, z=5)
    p.disc(13.7, 10, CREAM, bevel=2)
    p.ring(12.9, .9, 10.1, "cfc3a6", over=True, bevel=.3)
    for x, y, c in ((-7.7, -2.2, GLASS), (3.4, 7, GLASS), (5.4, -6.2, "3a3a40")):
        p.bead(x, y, 12, c, n=2)
    p.disc(3.4, 14, BRASS, metal=.8, bevel=1.5)
    p.disc(2.3, 16, GLOW, bevel=2, light=.97, over=True)


@piece("interiors/card_table")
def card_table(p):
    for s in (-1, 1):
        chair_at(p, 17.2 * s, 0, 90 * s, seat=3.8, back=6.4, z=5)
    p.disc(13.6, 10, WOOD, bevel=1.6)
    p.disc(11.8, 9.6, "1f6b48", bevel=.6, over=True)
    for i in range(5):
        slab(p, -5 + i * 2.5, 3.8, 2.2, 3.4, 10, CREAM, bevel=.2)
    for i, c in enumerate((RED, "2f4fa0", CREAM, RED)):
        p.bead(6.8 + (i % 2) * 2.3, -6.8 + (i // 2) * 2.3, 11, c, n=2, power=1.4)
    p.bead(2, -7.4, 11, "b86a2c", n=2)
    p.bead(-6.2, -6, 12, "6a6e76", n=3)
    p.bead(-6.2, -6, 12.2, "2a2a2e", n=1, power=1.5)


@piece("interiors/flat_table")
def flat_table(p):
    for s in (-1, 1):
        chair_at(p, 0, 16.1 * s, 0 if s < 0 else 180, seat=4.0, back=5.9, z=5)
    slab(p, 0, 0, 25.8, 22.2, 12, "e2ddcf", r=1, bevel=.8)
    for k in range(-2, 3):
        p.line(k * 5.2, -10, k * 5.2, 10, 1.0, 12.2, "8fb59c", over=True, bevel=.2, power=1.3)
        p.line(-12, k * 4.4, 12, k * 4.4, 1.0, 12.2, "a8574c", over=True, bevel=.2, power=1.3)
    slab(p, -5.5, -1.4, 9.5, 7.4, 12.8, PAPER, bevel=.3)
    for y in (-3.4, -1.4, .6):
        p.line(-8.6, y, -2.4, y, .8, 13, INK, over=True, bevel=.2, power=1.3)
    p.bead(6.3, -4.6, 14, BRASS, n=3, metal=.6)
    p.bead(7, 3.6, 14, GLASS, n=2)


@piece("interiors/side_table")
def side_table(p):
    p.disc(10.2, 10, WOOD_D, bevel=1.4)
    p.disc(8.4, 10.2, CREAM, over=True, bevel=.6)
    p.bead(-3, -3.4, 12, BRASS, n=2, metal=.6)
    p.bead(1.4, -4.6, 12, GLASS, n=2)
    p.bead(-3, 3, 12, "7a1f2a", n=3)
    p.bead(2.6, 3, 12, "5a5e66", n=3)
    p.bead(2.6, 3, 12.2, "2a2a2e", n=1, power=1.5)


@piece("interiors/poker_table")
def poker_table(p):
    p.disc(27.2, 10, WOOD_D, bevel=1.6)
    p.ring(25, 1.2, 10.4, WOOD, over=True, bevel=.4)
    p.disc(22.5, 9.6, BAIZE, bevel=.8, over=True)
    for i in range(5):
        slab(p, -5 + i * 2.6, -.6, 2.2, 3.6, 10, CREAM, bevel=.2)
    for x, y, t in ((0, -16.6, 0), (16.4, 0, 90), (0, 16.6, 0), (-16.6, 0, 90)):
        slab(p, x, y, 2.4, 3.2, 10.2, "8a1f22", turn=t, bevel=.2)
        p.bead(x + 2.2, y - 1.6 if t == 0 else y + 1.8, 11, "2f4fa0", n=2, power=1.4)
    for x, y in ((1, 4.6), (-1.2, 5.8)):
        p.bead(x, y, 11, RED if x > 0 else CREAM, n=2, power=1.4)
    for x, y, c in ((-12.6, -21.6, GLASS), (11.6, 20.4, GLASS), (21, -11.6, BRASS), (-21, 11.4, BRASS)):
        p.bead(x, y, 12, c, n=2, metal=.6 if c == BRASS else 0)
    p.bead(17.6, -18.6, 12, "6a6e76", n=3)
    p.bead(17.6, -18.6, 12.2, "2a2a2e", n=1, power=1.5)


@piece("interiors/booth")
def booth(p):
    for y in (-11.3, 11.3):
        slab(p, 0, y, 49, 8.4, 9, "8e2a24", r=2, bevel=2)
        slab(p, 0, y + (-2.2 if y < 0 else 2.2), 49, 2.4, 12, "6e1c18", r=1, bevel=.8)
    slab(p, 0, 0, 43.8, 12.2, 11, CREAM, r=1, bevel=.8)
    dot(p, -9.3, 0, 2.8, 11.6, "f4f0e4", bevel=.6)
    dot(p, -9.3, 0, 1.8, 11.4, "dcd6c4")
    slab(p, 11, 0, 10, 5, 11.6, "e8e2d0", bevel=.4)
    slab(p, 11, 0, 8, 3, 11.8, "cfc6ae", bevel=.2)


@piece("interiors/pew")
def pew(p):
    """Its back at the bottom; people sit facing the top."""
    p.box(98, 14, 6, OAK, r=.6, bevel=1)
    slab(p, 0, -2, 94, 8, 6.2, OAK_L, bevel=.5)
    slab(p, 0, 4.4, 98, 3.4, 13, "5a341c", bevel=.6)
    for x in (-48.6, 48.6):
        slab(p, x, 0, 2.6, 14.6, 11, "5a341c", bevel=.5)
    slab(p, -14, -3.6, 5, 3, 7.2, "2a3050", bevel=.3)


@piece("interiors/bench")
def bench(p):
    with p.at(0, -.5):
        p.box(67.4, 14.4, 7, OAK, r=.6, bevel=1)
    for y in (-4.6, -.6, 3.4):
        p.line(-32, y, 32, y, .8, 7.1, "5a341c", over=True, bevel=.2, power=1.3)
    for x in (-33, 33):
        slab(p, x, -.5, 2, 14.4, 9, "5a341c", bevel=.5)
    slab(p, 16.5, -.4, 11, 7.4, 7.6, PAPER, bevel=.3)
    for y in (-2, 0, 2):
        p.line(12.4, y - .4, 20.6, y - .4, .7, 7.8, INK, over=True, bevel=.2, power=1.3)


# ================================================================== beds, cupboards, desks

@piece("interiors/bed")
def bed(p):
    p.box(31.4, 59, 5, IRON, r=1, bevel=.8)
    slab(p, 0, 0, 28, 55, 9, "ddd6c6", r=1, bevel=1.2)
    slab(p, 0, 9, 28, 37, 10.5, "5c6a86", r=1.5, bevel=1.6)
    slab(p, 0, -8.8, 28, 2.4, 11.4, "8a2c2c", bevel=.8)
    slab(p, 0, -20.6, 20, 8, 13, "f2eee2", r=3, bevel=3)
    for x in (-8, 0, 7):
        p.line(x, 0, x - 1, 24, .9, 10.8, "465270", over=True, bevel=.3, power=1.3)
    for x in (-14.4, 14.4):
        for y in (-27.8, 27.8):
            dot(p, x, y, 1.5, 15, BRASS, metal=.8)


@piece("interiors/bedroll")
def bedroll(p):
    with p.at(0, .5):
        p.box(34, 15, 1.2, "d8cfb4", bevel=.6)
        p.box(31, 12, 1.3, "e6dfc8", over=True, bevel=.3)
        for y in (-3.5, 3.5):
            p.line(-15, y, 15, y, .7, 1.4, "8d8778", over=True, bevel=.2, power=1.2)
    slab(p, -4.4, 0, 18, 10, 5, "5a4436", r=1.6, bevel=2)
    slab(p, 9.4, 0, 8.4, 10, 6, "2f2a2a", r=2.6, bevel=2.4)


@piece("interiors/cabinet")
def cabinet(p):
    with p.at(0, -.5):
        p.box(27.2, 20.3, 22, WOOD_D, r=.6, bevel=1.2)
    with p.at(0, -.6):
        p.box(23, 16, 22.2, WOOD, over=True, bevel=.4)
    with p.at(-1, 1.4, -7):
        p.box(12, 7.4, 22.8, PAPER, over=True, bevel=.3)


@piece("interiors/wardrobe")
def wardrobe(p):
    with p.at(0, -.5):
        p.box(43.2, 20.3, 30, WOOD_D, r=.8, bevel=1.3)
        p.box(39, 16.3, 30.3, WOOD, over=True, bevel=.5)
    p.line(0, -8, 0, 8, .9, 30.5, WOOD_D, over=True, bevel=.2, power=1.5)
    slab(p, 10, 0, 14, 12.6, 31, "a8c4d0", r=.6, bevel=.5)
    p.line(6, 4, 13, -4, 1.4, 31.2, "dcecf0", over=True, bevel=.2, power=1.3)
    for x in (-3.2, -.8):
        dot(p, x, .4, .9, 31, BRASS, metal=.8, power=1.5)


@piece("interiors/filing_cabinet")
def filing_cabinet(p):
    p.box(19.2, 15.4, 20, "5d6b60", r=.8, bevel=1.2)
    slab(p, 0, -5.4, 16, 1.4, 20.3, "485248", bevel=.3)
    for y in (-2.8, .8, 4.4):
        slab(p, 0, y, 16, 2.6, 20.3, "74857a", bevel=.4)
        slab(p, 0, y, 4.4, 1.2, 20.8, TIN, metal=.6, power=1.5)


@piece("interiors/safe")
def safe(p):
    p.box(17.2, 17.2, 18, "2c3038", r=1, bevel=1.4)
    p.box(12.5, 12.5, 18.3, "3a404b", r=1, over=True, bevel=.5)
    p.line(-5, -5.8, 5, -5.8, .9, 18.6, BRASS, over=True, metal=.6, power=1.4)
    dot(p, 0, .5, 3.1, 20, BRASS, metal=.8)
    dot(p, 0, .5, 1.1, 21, IRON, power=1.5)


@piece("interiors/desk")
def desk(p):
    p.box(67.6, 29.6, 13, OAK, r=1, bevel=1.3)
    p.box(63, 25.4, 13.3, OAK_L, r=1, over=True, bevel=.4)
    slab(p, -7, -.6, 25, 17, 13.8, PAPER, bevel=.3)
    slab(p, -4.6, 1.4, 17, 12, 14.2, "f0ead6", bevel=.3)
    for y in (-1.6, 1, 3.6, 6):
        p.line(-11, y, 2, y, .8, 14.4, INK, over=True, bevel=.2, power=1.25)
    slab(p, 17.6, -5.6, 16, 11, 14.6, "2c4a38", r=.6, bevel=.6)
    p.line(12, -8.4, 22, -8.4, .7, 14.8, BRASS, over=True, power=1.3)
    slab(p, 16.6, 6.6, 11, 7.4, 15, "1d1d22", r=1, bevel=1)
    dot(p, -25.5, -7.6, 4.8, 20, "2c7a54", bevel=4)
    dot(p, -25.5, -7.6, 1.5, 22, "f4e6b0", light=.97, power=1.4)


@piece("interiors/long_table")
def long_table(p):
    with p.at(0, -1):
        p.box(120, 42, 12, OAK, r=1.6, bevel=1.4)
        p.box(115, 37, 12.3, OAK_L, r=1, over=True, bevel=.6)
    rnd = random.Random(9)
    for x, y in ((-42.6, -8.6), (-20.6, -10), (3, -9.6), (27.4, -10.2), (45.4, -8), (-38.6, 8), (-12.6, 8), (15.4, 8.4), (39.4, 7.4)):
        with p.at(x, y, rnd.uniform(-8, 8)):
            p.box(8.6, 8, 12.8, PAPER, bevel=.3)
            for yy in (-2, 0, 2):
                p.line(-2.8, yy, 2.8, yy, .7, 13, INK, over=True, bevel=.2, power=1.2)
    for x, y in ((-29.2, .6), (30.8, -.2)):
        with p.at(x, y):
            p.ring(2.2, 1.6, 13.4, BRASS, over=True, metal=.6, bevel=.5)
            p.disc(1.3, 12.8, "2a2420", over=True)
    dot(p, -2, 0, 4.6, 16, "5f8aa0", bevel=1.6)
    dot(p, -2, 0, 2.4, 17, "b8d2dc", bevel=1)


@piece("interiors/sideboard")
def sideboard(p):
    with p.at(0, -.5):
        p.box(54, 16, 15, WOOD_D, r=.8, bevel=1.2)
    with p.at(0, -.5):
        p.box(49, 12.5, 15.2, WOOD, over=True, bevel=.4)
    for k, c in enumerate(("3a6a44", "c08a36", "8a3a1e", "c08a36", "3a6a44")):
        p.bead(-21 + k * 5.4, -1.6, 21, c, n=3)
        p.bead(-21 + k * 5.4, -1.6, 22, CREAM, n=1, power=1.6)
    for k in range(3):
        p.bead(9.6 + k * 4.2, 2.6, 17, TIN, n=3, power=1.2)
    slab(p, 20.6, -2.4, 7, 5, 17, OAK_L, r=.6)


@piece("interiors/medicine_cabinet")
def medicine_cabinet(p):
    p.box(54, 18, 18, "dedcd4", r=1, bevel=1.2, metal=.3)
    p.box(48.6, 12.4, 17.6, "8eb2bc", r=.6, over=True, bevel=.4)
    rnd = random.Random(2)
    for k in range(13):
        x = -21.4 + k * 3.6
        c = ("d9ac4a", "e8e2cc", "2f5a3c", "6a3418", "8a3a1e", "2f5a3c")[rnd.randrange(6)]
        p.bead(x, -.2, 19, c, n=3 if k % 3 else 2)


@piece("interiors/stove")
def stove(p):
    p.box(23.2, 21, 15, "23262d", r=1, bevel=1.3)
    for x in (-5.2, 5.2):
        for y in (-4.6, 4.6):
            with p.at(x, y):
                p.ring(3.2, 1.1, 15.4, STEEL, over=True, bevel=.4)
    dot(p, 5.2, -4.6, 3.9, 19, TIN, metal=.7, bevel=1.2)
    p.line(3, -6.8, 7.4, -2.4, 1.2, 20, "e8ecf0", over=True, bevel=.3, power=1.3)


@piece("interiors/potbelly")
def potbelly(p):
    p.disc(8.6, 14, "2a2c32", bevel=4, dome=3)
    p.ring(6.6, 1.0, 17.4, "3a3e46", over=True, bevel=.4)
    p.disc(3.6, 22, "1c1d22", bevel=1.4)
    p.disc(2.2, 21.6, "3a3e46", over=True, bevel=.6)
    slab(p, 0, 6.6, 5, 2.2, 15, "ff8a2a", light=.97, power=1.6)


@piece("interiors/boiler")
def boiler(p):
    for x in (-14, 12.4):
        p.line(x, -31.6, x, -18, 3.4, 26, "6a4a30", bevel=1)
    p.line(20, -6.2, 32, -6.2, 3.4, 18, "6a4a30", bevel=1)
    p.disc(26.6, 22, "3a3c42", bevel=3)
    p.disc(21.4, 22.4, "4a4c52", over=True, bevel=1.2)
    for k in range(18):
        a = math.radians(k * 20 + 10)
        dot(p, 24 * math.cos(a), 24 * math.sin(a), .8, 23, "9aa0aa", metal=.6, power=1.6)
    dot(p, 0, -8.4, 5.2, 25, IRON, bevel=.6)
    dot(p, 0, -8.4, 4.4, 25.4, "e6dcc0", bevel=.8)
    p.line(0, -8.4, 2, -11, .8, 25.8, RED, over=True, bevel=.2, power=1.8)
    slab(p, 0, 19, 20, 18, 24, "1e1f24", r=.6, bevel=.8)
    for k in range(5):
        slab(p, -5.6 + k * 2.8, 19.4, 2.2, 12, 24.2, "ff7a22", light=.85 + .04 * (k % 2), power=1.4)


@piece("interiors/water_cooler")
def water_cooler(p):
    p.box(15.4, 16.6, 10, OAK, r=.6, bevel=1)
    with p.at(0, .4):
        p.disc(6, 18, "8ec4d4", bevel=3, dome=1.5)
        p.ring(3.4, 1.1, 19, "c8e8f0", over=True, bevel=.4)


@piece("interiors/tall_clock")
def tall_clock(p):
    p.box(15.4, 11.4, 30, WOOD_D, r=.6, bevel=1)
    slab(p, 0, -3.6, 15.4, 3, 31, "5a341c", bevel=.6)
    dot(p, .4, 1.6, 3.6, 30.4, "efe6d0", ry=2.6, bevel=.6)
    p.bead(.4, 1.6, 30.8, INK, n=1, power=1.6)
    p.bead(-.7, .5, 30.8, INK, n=1, power=1.6)


# ================================================================== counters, shelves, racks

@piece("interiors/bar_counter")
def bar_counter(p):
    p.box(177.4, 20, 12, WOOD, r=2, bevel=1.4)
    with p.at(0, -1.2):
        p.box(172, 12.5, 12.4, "8a4a2a", r=1, over=True, bevel=.8)
    for y in (-5, -1.6, 2):
        p.line(-84, y, 84, y, .7, 12.5, "74391f", over=True, bevel=.2, power=1.2)
    p.line(-87, 7.6, 87, 7.6, 1.7, 13.4, BRASS, metal=.9, over=True)
    with p.at(-74, -1):
        p.box(17, 10, 17, "33363e", r=1, bevel=1.4)
        with p.at(0, 1.8):
            p.box(11, 3.6, 17.4, BRASS, metal=.8, over=True)
        with p.at(0, -2.4):
            p.box(9, 2.2, 17.4, "e8e2cc", over=True)
    rnd = random.Random(7)
    for k in range(11):
        x, y = -56 + k * 13 + rnd.uniform(-3, 3), rnd.uniform(-3.5, 2.5)
        if k % 4 == 2:
            p.bead(x, y, 20, "2c5a3c" if k % 8 == 2 else "6a3418", n=3)
            p.bead(x, y, 22, BRASS, n=1, metal=.8, power=1.6)
        else:
            p.bead(x, y, 14.5, "b9cbd4", n=2, power=1.4)


@piece("interiors/back_bar")
def back_bar(p):
    p.box(178.6, 16, 14, WOOD_D, r=1, bevel=1)
    with p.at(0, -6.4):
        p.box(178.6, 2.4, 22, WOOD, over=True)
    rnd = random.Random(11)
    colours = ["2f6b46", "8a3a1e", "c08a36", "d8d2bc", "7a1f2a", "3a5a8a", "5a3418", "a9b8a0"]
    for row, y in enumerate((-2.6, 3.0)):
        x = -86.0 + row * 2.2
        while x < 86:
            p.bead(x, y, 19 - row * 2, rnd.choice(colours), n=3)
            p.bead(x, y, 21 - row * 2, rnd.choice(("e8dcb8", BRASS, "2a2420")), n=1, power=1.6)
            x += ART * rnd.choice((4, 4, 4, 5, 6))


@piece("interiors/barber_counter")
def barber_counter(p):
    p.box(148, 15.4, 13, "e4dfd0", r=1, bevel=1.2)
    slab(p, 0, -7.4, 148, 3.6, 22, "a8c4d0", bevel=.6)
    rnd = random.Random(5)
    for k in range(15):
        x = -67 + k * 9.6
        if k % 3 == 1:
            p.line(x - 2.4, 2.6, x + 2.6, .6, 1.2, 13.8, STEEL, over=True, metal=.6, power=1.5)
        else:
            p.bead(x, 1.4, 17, rnd.choice(("6a3a8a", "3a7a4a", "c08a36", "3a6a9a", CREAM)), n=2, power=1.4)


@piece("interiors/clerk_counter")
def clerk_counter(p):
    with p.at(0, -.5):
        p.box(147.2, 20.5, 14, OAK, r=1, bevel=1.4)
    with p.at(0, -3.6):
        p.box(142, 10, 14.3, OAK_L, r=.6, over=True, bevel=.4)
    slab(p, -9.5, -4.2, 19, 6, 14.8, "2c4a38", r=.4, bevel=.4)
    dot(p, 11.6, -4.2, 2.4, 16, BRASS, metal=.8, bevel=1)
    slab(p, 51.7, -4.2, 18.6, 5.6, 14.8, PAPER, bevel=.3)
    slab(p, 0, 4.9, 142, 7, 16, "5a3a1e", bevel=.4)
    for x in columns(p, -70, 70, 2):
        slab(p, x, 4.9, ART * .9, 6.2, 17, BRASS, metal=.7, power=1.6)
    p.line(-71, 1.8, 71, 1.8, .9, 17.2, BRASS, over=True, metal=.7, power=1.6)
    for x in (-37.6, 28.4):
        slab(p, x, 5, 14, 5.6, 17.4, "2a1c14", bevel=.4)


@piece("interiors/shop_counter")
def shop_counter(p):
    p.box(93.4, 19.8, 14, WOOD, r=1, bevel=1.4)
    p.box(88, 15, 14.3, OAK_L, r=1, over=True, bevel=.4)
    slab(p, -33, -.5, 17, 14, 22, BRASS, r=1, metal=.7, bevel=1.6)
    slab(p, -33, -3.4, 13, 4, 22.6, "2a2a2e", bevel=.4)
    for k in range(4):
        for y in (1.2, 4.2):
            dot(p, -38 + k * 3.3, y, 1.1, 23, CREAM, power=1.4)
    dot(p, 24, 0, 5.8, 17, STEEL, metal=.7, bevel=1.6)
    dot(p, 24, 0, 3.8, 16.6, TIN, metal=.4, bevel=1)
    slab(p, 38.5, 0, 8.6, 14, 15.4, "b98a55", r=2, bevel=1)


def shelf_body(p, w=117, h=18):
    with p.at(0, -.45):
        p.box(w, h, 20, WOOD, r=.6, bevel=1)
        p.box(w - 4, h - 4, 18, WOOD_D, over=True, bevel=.4)


@piece("interiors/shelf_grocery")
def shelf_grocery(p):
    shelf_body(p)
    rnd, x = random.Random(21), -54.0
    while x < 53:
        if rnd.random() < .55:
            for y in (-3.6, 3.0):
                p.bead(x + 2, y, 20.5, rnd.choice((RED, GREEN, "c8a03a", "3a5a8a", TIN)), n=3)
                p.bead(x + 2, y, 21, TIN, n=1, metal=.6, power=1.5)
            x += 5.2
        else:
            w = rnd.choice((6, 7))
            slab(p, x + w / 2, -.4, w, 10.5, 21, rnd.choice((PAPER, "c9a468", "9c4434", "dcd2b4")), bevel=.5)
            p.line(x + 1.5, -.4, x + w - 1.5, -.4, 1, 21.3, INK, over=True, bevel=.2, power=1.4)
            x += w + 1.2


@piece("interiors/shelf_hardware")
def shelf_hardware(p):
    shelf_body(p)
    rnd, x = random.Random(33), -54.0
    while x < 52:
        kind = rnd.random()
        if kind < .35:
            dot(p, x + 3, -.4, 3, 21, rnd.choice(("e8e6e0", "dcdad2")), bevel=1)
            dot(p, x + 3, -.4, 1.8, 21.4, rnd.choice(("2f4fa0", "2f7a3a", "c8a03a", "e8e6e0", RED)), bevel=.6)
            x += 7
        elif kind < .55:
            for k in (0, 3):
                p.line(x + k + .6, -4.4, x + k + 2.4, 3.6, 1.0, 20.6, "3a3a40", over=True, metal=.5, power=1.3)
            x += 6.4
        elif kind < .85:
            slab(p, x + 2.8, -.4, 5.6, 9.6, 21, rnd.choice(("d2b07a", "c9a468", "b08a58")), bevel=.5)
            x += 6.6
        else:
            with p.at(x + 4, -.4):
                p.ring(3.2, 2.0, 21, "c8b48a", bevel=.6)
                p.disc(1.2, 20, "6a5a3a")
            x += 8.4


@piece("interiors/records_shelf")
def records_shelf(p):
    with p.at(0, -.5):
        p.box(64, 13.2, 20, WOOD_D, r=.6, bevel=1)
    rnd, x = random.Random(17), -30.0
    while x < 29.5:
        w = rnd.choice((2.0, 2.2, 2.6, 3.0))
        if x + w > 30.5:
            break
        slab(p, x + w / 2, -.5, w - .3, 10, 21, rnd.choice(("4a1e1c", "5a3418", "2c3c5a", "2f4a34", "6a2a22", "1e1e22", "7a6234", "3a5a8a")), bevel=.3)
        x += w


@piece("interiors/wine_rack")
def wine_rack(p):
    with p.at(0, -.5):
        p.box(69.6, 15, 18, WOOD_D, r=.6, bevel=1)
    with p.at(0, -.5):
        p.box(66, 11.8, 18.2, "35200f", over=True, bevel=.3)
    rnd = random.Random(8)
    for row, y in enumerate((-3.2, 2.4)):
        for k in range(13):
            x = -30.6 + k * 5.1
            p.bead(x, y, 19, rnd.choice(("2f5a3c", "2f5a3c", "6a2a22", "8a5a22", "3a2a1e")), n=3)
            p.bead(x, y, 20, "d8c890", n=1, power=1.6)


@piece("interiors/workbench")
def workbench(p):
    p.box(89.2, 21.4, 13, "8a6236", r=.6, bevel=1.2)
    for y in (-5.2, 0, 5.2):
        p.line(-43, y, 43, y, .8, 13.1, "6a4826", over=True, bevel=.2, power=1.25)
    slab(p, -33, 4.4, 10, 6, 16, "4a4f58", r=.6, metal=.5)
    for a, c in ((-10, STEEL), (0, WOOD_D), (8, STEEL)):
        p.line(a - 3, -5, a + 3, 5, 1.3, 14.6, c, over=True, metal=.7 if c == STEEL else 0, power=1.4)
    with p.at(32, -.5):
        p.disc(3.6, 16, "5a5e66", bevel=.8)
        p.disc(2.2, 15.4, "3a3e46", over=True)


@piece("interiors/radiator")
def radiator(p):
    for k in range(9):
        slab(p, -17.8 + k * 4.45, .45, 3.6, 9.4, 14, "a9a594", r=1.6, bevel=1.5)
    dot(p, 19.6, 2.4, 1.3, 10, BRASS, metal=.8)


@piece("interiors/cue_rack")
def cue_rack(p):
    slab(p, 0, -3.6, 42.6, 2.8, 12, WOOD_D, bevel=.6)
    for k in range(7):
        x = -18 + k * 6
        p.line(x, -3.4, x + 1.6, 5, 1.0, 11, "d8b47a", bevel=.4)
    slab(p, 19.6, 3.2, 2.6, 2.6, 10, "3a5aa8", bevel=.4)


# ================================================================== the gaming room, the club, the chapel

@piece("interiors/billiard_table")
def billiard_table(p):
    p.box(91, 51, 12, WOOD, r=3, bevel=1.4)
    p.box(80, 40, 11, BAIZE, r=1, over=True, bevel=.6)
    for x in (-39, 0, 39):
        for y in (-19.6, 19.6):
            dot(p, x, y, 2.3, 11.4, "0c0c10", power=1.4)
    p.line(-30, -11, 10, 14, 1.2, 13, "c99a5e", over=True, power=1.6)
    dot(p, -13, 1, 1.6, 14, CREAM, power=1.5)
    for k, c in enumerate((RED, "e0b030", "2f4fa0", "1c1c22", "6a2c7a", GREEN, "d0642c", RED, "e0b030")):
        row, col = ((0, 0), (1, 0), (1, 1), (2, 0), (2, 1), (2, 2), (3, 0), (3, 1), (3, 2))[k]
        dot(p, 20 + row * 2.5, -row * 1.35 + col * 2.7, 1.35, 13.5, c, power=1.2)


@piece("interiors/roulette_rotor")
def roulette_rotor(p):
    rotor(p, 15.2)


def rotor(p, r):
    p.disc(r, 12, WOOD, bevel=1.2)
    p.disc(r * .9, 11.6, "2a2420", over=True, bevel=.4)
    for k in range(36):
        a = math.radians(k * 10)
        q = r * .78
        with p.at(q * math.cos(a), q * math.sin(a), k * 10 + 90):
            p.box(r * .1, r * .2, 11.8, "a81e22" if k % 2 else "141418", over=True, bevel=.1, power=1.1)
    dot(p, 0, 0, r * .6, 12.4, "7a4a26", bevel=r * .3)
    for a in (45, 135, 225, 315):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.line(c * r * .18, s * r * .18, c * r * .42, s * r * .42, 1.0, 14, "c8a050", over=True, power=1.2)
    dot(p, 0, 0, r * .17, 15, "f0d890", metal=.8, bevel=1)


@piece("interiors/roulette_table")
def roulette_table(p):
    p.box(125.6, 55.6, 12, "5a3418", r=12, bevel=1.4)
    p.box(119, 49, 11, BAIZE, r=9, over=True, bevel=.6)
    with p.at(-43.6, 0):
        rotor(p, 18.2)
    with p.at(23, -11):
        p.box(46, 22, 11.6, "1e1e22", over=True, bevel=.3)
        for c in range(12):
            for rw in range(3):
                slab(p, -21 + c * 3.82, -7.3 + rw * 7.3, 3.2, 6.4, 11.8, "a81e22" if (c + rw) % 2 else "141418", bevel=.2)
    p.poly([(-2, -11), (0, -22), (0, 0)], 11.8, "1e5a3e", over=True, bevel=.2)
    for k in range(3):
        slab(p, 9 + k * 14.4, 4.2, 13.4, 4.4, 11.6, "1e5a3e", bevel=.2)
    slab(p, 11, 10.6, 9, 3.8, 11.6, "a81e22", bevel=.2)
    slab(p, 21, 10.6, 9, 3.8, 11.6, "141418", bevel=.2)
    for x, y, c in ((-11.4, 2.8, BRASS), (-11.4, 5.4, BRASS), (24, -16, "2f4fa0"), (30, -7, RED), (44, 5, RED), (-15.6, -12.6, CREAM)):
        dot(p, x, y, 1.1, 13, c, metal=.6 if c == BRASS else 0, power=1.5)


@piece("interiors/slot_machine_owl")
def slot_owl(p):
    slot(p, "c87a2a", "e0a040", "owl")


@piece("interiors/slot_machine_bell")
def slot_bell(p):
    slot(p, "b3282a", "d84a3a", "bell")


@piece("interiors/slot_machine_star")
def slot_star(p):
    slot(p, "2f6b4a", "4a8a5e", "star")


def slot(p, body, top, sign):
    p.box(21, 29.6, 20, "3a2418", r=2, bevel=1.4)
    with p.at(-.4, -6.6):
        p.box(17, 13, 23, body, r=3, bevel=2.6)
        p.box(12, 9, 23.4, top, r=2, over=True, bevel=1.4)
        if sign == "owl":
            p.disc(3.6, 24, "e8c870", bevel=1.4)
            for x in (-1.4, 1.4):
                dot(p, x, -.4, 1.0, 24.6, "f8f0d8", power=1.6)
                dot(p, x, -.4, .5, 24.8, "1e1e22", power=2)
        elif sign == "bell":
            p.poly([(-1.4, -3.6), (1.4, -3.6), (3.4, 2.6), (-3.4, 2.6)], 24.4, "e8b830", bevel=.6, metal=.6)
        else:
            pts = []
            for k in range(10):
                rr = 3.6 if k % 2 == 0 else 1.6
                a = math.radians(-90 + k * 36)
                pts.append((rr * math.cos(a), rr * math.sin(a)))
            for k in range(0, 10, 2):
                p.poly([pts[(k - 1) % 10], pts[k], pts[(k + 1) % 10], (0, 0)], 24.4, "e8ecef", bevel=.3, over=True)
    with p.at(-.4, 4.4):
        p.box(16, 5.6, 20.6, "e8e2d0", r=.6, over=True, bevel=.4)
    for k, c in enumerate((RED, "e0b030", "1e1e22")):
        p.bead(-5.2 + k * 4.8, 4.4, 21, c, n=2, power=1.5)
    slab(p, -.4, 10.6, 9, 3, 20.6, BRASS, metal=.7, bevel=.4)
    p.line(12.6, -3.6, 12.6, 6.6, 1.2, 18, "b8bcc4", metal=.6, bevel=.4)
    dot(p, 12.6, 7.4, 1.6, 19, "1e1e22", bevel=1)


@piece("interiors/piano")
def piano(p):
    slab(p, -25.8, 0, 4.2, 11.8, 6, WOOD_D, r=1, bevel=1.2)
    black = "15161c"
    body = [(-23.2, -14.2), (8, -14.2), (19, -11), (24.8, -4.4), (24.8, 3.6), (19, 10.2), (8, 13.4), (-23.2, 13.4)]
    p.poly(body, 12, black, bevel=1.4)
    p.poly([(x * .84 + 2.6, y * .8 - .2) for x, y in body], 13, "1b1c24", bevel=1, over=True)
    p.poly([(-12, -10.4), (2, -10.4), (11, -8), (10, -6), (1, -8), (-12, -8)], 13.2, "464b5e", bevel=.4, over=True)
    with p.at(-21, -.4):
        p.box(4.4, 24.6, 12.6, CREAM, over=True, bevel=.5)
        for k in range(9):
            with p.at(.9, -10.6 + k * 2.65):
                p.box(2.6, 1.1, 13, "17171c", over=True, bevel=.2, power=1.4)


@piece("interiors/bandstand")
def bandstand(p):
    bow = lambda q: (np.abs((p.x - 29.5) / (57 - q)) ** 2.6 + np.abs(p.y / (55 - q)) ** 2.6) < 1
    for q, z, c in ((0, 5, WOOD), (5.5, 5.4, "701d29"), (9, 5.5, "8c2a34"), (10.5, 5.5, "701d29")):
        m = bow(q) & (p.x <= 29.5)
        p.put(np.where(m, -4.0, 4.0), z, c, bevel=.5, over=q > 0)
    for y in (-30, 21):
        with p.at(.6, y):
            p.box(4.4, 6.6, 12, "2a2a30")
            with p.at(1.2, 0):
                p.box(2.2, 5.8, 12.4, PAPER, over=True)
    with p.at(12.6, 38):
        p.disc(6.6, 14, "d8dade", metal=.6, bevel=1.2)
        p.disc(5, 13.6, "b23434", over=True, bevel=2)
    with p.at(4, 32.6):
        p.disc(3.6, 17, BRASS, metal=.9, bevel=2)


@piece("interiors/microphone")
def microphone(p):
    p.disc(4.5, 2, IRON, bevel=1.4)
    p.disc(2.6, 12, "9aa0aa", metal=.8, bevel=1.4)
    with p.at(3.5, 0):
        p.box(4.2, 4.2, 14, "c8ccd4", r=1.1, metal=.8)
        p.line(.5, -1.5, .5, 1.5, .8, 14.4, IRON, over=True, bevel=.2, power=1.5)
    dot(p, 0, 0, .9, 15, "f0f0f0", power=1.5)


@piece("interiors/flag_stand")
def flag_stand(p):
    p.disc(4.8, 3, WOOD_D, bevel=1.4)
    with p.at(4.6, -2, -24):
        p.box(9.6, 3.4, 18, "e8e2d0", r=1.4, bevel=1.4)
        for k in range(4):
            p.line(-3 + k * 2, -1.6, -3.6 + k * 2, 1.6, .8, 18.4, RED, over=True, bevel=.2, power=1.4)
        slab(p, 3.6, -.2, 2.6, 3.4, 18.6, "2f4fa0", r=1)
    dot(p, -1.2, 0, 1.4, 22, BRASS, metal=.9, bevel=1)


@piece("interiors/palm")
def palm(p):
    with p.at(.4, 1):
        p.disc(4.6, 8, "9a5a34", bevel=1)
        for k in range(8):
            a = math.radians(k * 45 + 12)
            c, s = math.cos(a), math.sin(a)
            r = 11.6 if k % 2 else 10.2
            w = 2.6
            pts = [(0, 0), (c * r * .45 - s * w, s * r * .45 + c * w), (c * r, s * r), (c * r * .45 + s * w, s * r * .45 - c * w)]
            p.poly(pts[::-1], 18 - k % 2 * 3, "4a9450" if k % 2 else "357a40", bevel=2.2, drop=3)
        p.disc(1.8, 20, "5a4a2a", bevel=1)


@piece("interiors/coat_rack")
def coat_rack(p):
    with p.at(-2.2, 2.4, -30):
        p.disc(3.8, 16, "6a4a2e", ry=2.8, bevel=2.2)
    with p.at(2.8, -.2, 10):
        p.disc(4.0, 18, "3a3c44", ry=2.8, bevel=2.2)
    dot(p, .4, .4, 1.3, 24, "5c3f29", bevel=.8)


@piece("interiors/spittoon", scale=.82)
def spittoon(p):
    p.disc(4.6, 5, BRASS, metal=.9, bevel=1.8)
    p.disc(2.2, 4, "3a2a12", over=True)


@piece("interiors/altar")
def altar(p):
    with p.at(0, -1):
        p.box(69.4, 21.4, 15, "e8e2d2", r=.6, bevel=1)
        slab(p, 0, 8.6, 69.4, 4.2, 15.2, RED, bevel=.6)
        p.line(-33, 6.2, 33, 6.2, 1.1, 15.6, BRASS, over=True, metal=.7, power=1.4)
        slab(p, 0, -1.4, 17, 10, 16.4, PAPER, r=.4, bevel=.4)
        p.line(0, -6, 0, 3.4, 1, 16.6, "8d8778", over=True, bevel=.2, power=1.5)
        for x in (-25, 25):
            dot(p, x, -1.4, 3.2, 17, BRASS, metal=.8, bevel=1.4)
            dot(p, x, -1.4, 1.2, 24, "fff0b8", light=.98, power=1.6)


@piece("interiors/candles")
def candles(p):
    with p.at(-.6, 0):
        p.box(30, 12, 10, IRON, r=1, bevel=1)
    slab(p, 14.6, 0, 2.6, 11, 12, OAK, bevel=.5)
    lit = (1, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 1)
    for k in range(12):
        x, y = -12 + (k % 6) * 4.2, -2.6 + (k // 6) * 5.2
        p.bead(x, y, 12, "a81e22", n=3)
        if lit[k]:
            p.bead(x, y, 13, "ffd070", n=1, light=.98, power=1.8)


@piece("interiors/rug", ground=False)
def rug(p):
    for r, c in ((34.2, "7d6436"), (29.8, "6d2a30"), (24.4, "405468"), (19, "86693a"), (13.6, "6d2a30"), (8.2, "9c8c66")):
        p.disc(r, .6, c, ry=r * .605, bevel=.5, over=True)


# ================================================================== stores, cellars, the press

@piece("interiors/produce")
def produce(p):
    rnd = random.Random(3)
    for k, c in enumerate((("b3282a", "c8403a"), ("a07a48", "8a6538"), ("5f9a3a", "7cb24c"))):
        x = -19.2 + k * 19.2
        slab(p, x, 0, 18, 20.6, 9, WOOD_L, bevel=.8)
        slab(p, x, 0, 14.6, 17.2, 6, WOOD_D, bevel=.4)
        for j in range(11):
            dot(p, x + rnd.uniform(-5.4, 5.4), rnd.uniform(-6.4, 6.4), 2.3, 9 + j * .12, c[j % 2], bevel=2.3)


@piece("interiors/sacks")
def sacks(p):
    for x, y, c in ((-5.4, -2.2, "d6d0c0"), (4.2, -3.2, "dcd6c6"), (-1, 5, "d2ccbc")):
        dot(p, x, y, 5.0, 9 if y < 0 else 12, c, bevel=4.6, ry=4.6)
        with p.at(x, y):
            p.line(-2.4, 0, 2.4, -.3, .9, 12.4 if y < 0 else 15.4, "8a774c", over=True, bevel=.3, power=1.5)


@piece("interiors/barrels")
def barrels(p):
    for x, y, r in ((-13, -4.8, 10), (9, -5.8, 10), (-2.6, 7.2, 9.2)):
        with p.at(x, y):
            p.disc(r, 12, WOOD, bevel=1.4)
            p.ring(r - .8, 1.3, 13, "4a5a7a")
            p.disc(r - 2.2, 11.5, WOOD_L, bevel=.5, over=True)
            for k in (-.4, 0, .4):
                p.line(k * r, -r * .62, k * r, r * .62, .8, 11.6, WOOD_D, over=True, bevel=.2, power=1.4)
    with p.at(16.6, 7.4):
        p.box(14.6, 12, 9, WOOD, r=4.6, bevel=3)
        for x in (-4.4, 4.4):
            p.line(x, -5.4, x, 5.4, 1.2, 9.6, "4a5a7a", over=True, bevel=.4)
        p.line(-6, -1.4, 6, -1.4, .8, 9.4, WOOD_D, over=True, bevel=.2, power=1.3)
        p.line(-6, 2, 6, 2, .8, 9.4, WOOD_D, over=True, bevel=.2, power=1.3)
        dot(p, 6.6, 0, 1.4, 9, BRASS, metal=.8)


@piece("interiors/crate_stack")
def crate_stack(p):
    for x, y in ((-5.8, -5.6), (6.2, -5.8), (-5.6, 6.6), (6.4, 6.4)):
        crate_at(p, x, y, 11.4, 11.4, z=14 if y < 0 else 12, colour="b08458", cross=True)


@piece("interiors/freight_crates")
def freight_crates(p):
    for r in range(3):
        for c in range(4):
            x, y = -20 + c * 13.17, -13.5 + r * 12.5
            with p.at(x, y):
                p.box(12, 11, 14, "b8864e", bevel=.8)
                p.line(-3, 0, 3, 0, 1.4, 14.2, "6a4a2a", over=True, bevel=.2, power=1.2)
    p.poly([(-26, -18.8), (2.2, -18.8), (5.4, -11), (2, -3.4), (-11.4, 2.4), (-26, 2.2)], 17, "4a7a46", bevel=1.6)
    p.line(-20, -12, -6, -14, .8, 17.2, "3a6238", over=True, bevel=.2)
    p.line(-18, -4, -4, -6, .8, 17.2, "3a6238", over=True, bevel=.2)
    slab(p, 22.4, 12.6, 5.4, 5.6, 14.6, PAPER, bevel=.3)


@piece("interiors/gun_crate")
def gun_crate(p):
    p.box(47.4, 20.6, 10, WOOD_L, bevel=.8)
    p.box(43, 16.4, 7, "d8b860", over=True, bevel=.6)
    for x in (-15, -5.6, 3.8):
        slab(p, x, -1.2, 7.4, 12.6, 9, "26283a", r=1.6, bevel=1.4)
    for y in (-5.8, .6):
        slab(p, 14.6, y, 8, 5, 8.6, "a82424", r=.4, bevel=.6)


@piece("interiors/paper_bundles")
def paper_bundles(p):
    for x, y, t, z in ((-12.5, -8.4, -3, 8), (5.6, -9.6, 2, 8), (-6.4, 3.2, 1, 10), (9.6, 4.2, -2, 10)):
        with p.at(x, y, t):
            p.box(14.6, 11, z, "e2dcc8", bevel=.8)
            for yy in (-2.6, 2.6):
                p.line(-5.6, yy, 5.6, yy, .8, z + .1, "a8a290", over=True, bevel=.2, power=1.1)
            p.line(0, -5.5, 0, 5.5, .8, z + .3, "8a5a30", over=True, bevel=.2, power=1.6)
            p.line(-7.3, 0, 7.3, 0, .8, z + .3, "8a5a30", over=True, bevel=.2, power=1.6)


@piece("interiors/paper_rolls")
def paper_rolls(p):
    for y in (-14, 2):
        with p.at(-6.6, y):
            p.box(37, 15.4, 12, "e6dfc8", r=3, bevel=7, drop=4)
            slab(p, -8, 0, 3.6, 15.4, 12.5, "8a5a30", bevel=.6)
        with p.at(10.8, y):
            p.disc(3.6, 13, "dcd4bc", ry=7.4, bevel=1)
            dot(p, 0, 0, 1.2, 13.4, "2a2420", ry=1.6)
    with p.at(15, 9.6):
        p.disc(12, 18, "ece6d2", bevel=1.4)
        for r in (9.6, 7, 4.6):
            p.ring(r, .7, 18.2, "c8bfa4", over=True, bevel=.2, power=1.2)
        p.disc(1.8, 18.6, "2a2420", over=True)


@piece("interiors/paper_stack")
def paper_stack(p):
    for x, y, t, c in ((-1.4, .6, 8, "e8e2cc"), (1, -.4, -6, "f0ead8"), (-.4, -.8, 2, "d8d2c0")):
        with p.at(x, y, t):
            p.box(12, 11, 2 + t * .02 + 2, c, bevel=.4)
    with p.at(-.4, -.8, 2):
        for yy in (-2.4, -.4, 1.6, 3.4):
            p.line(-4, yy, 3, yy, .7, 4.4, INK, over=True, bevel=.2, power=1.3)
    p.line(3.6, -2.6, 6.2, 4, .9, 5, RED, over=True, bevel=.2, power=1.5)


@piece("interiors/steamer_trunk")
def steamer_trunk(p):
    p.box(33.6, 19.6, 12, "4a2a1c", r=1, bevel=1)
    for x in (-10, 10):
        slab(p, x, 0, 3, 19.6, 12.4, "8a6236", bevel=.5)
    for x in (-16, 16):
        for y in (-9, 9):
            dot(p, x, y, 1.3, 13, BRASS, metal=.8)
    slab(p, -4.6, -2.6, 5.4, 4.2, 12.6, "e8e0c4", turn=-5)
    slab(p, 5.6, 2.6, 4.8, 4.8, 12.6, "a83a2a")


@piece("interiors/laundry_line")
def laundry_line(p):
    p.line(-51, -1, 51, -1, .8, 14, "6a6458", bevel=.2, power=1.6)
    for x0, x1, c in ((-47, -27.4, "e8e6e0"), (-25.6, -12, "c8605a"), (-10.6, 11.6, "c8dce8"), (13, 25.4, "e8e2cc"), (26.6, 44.4, "8aa4c8")):
        with p.at((x0 + x1) / 2, -.8):
            p.box(x1 - x0, 10.6, 10, c, r=1, bevel=1.2)
        for x in (x0 + 2, x1 - 2):
            slab(p, x, -1.6, 1.2, 2.4, 14.6, "a8784a", power=1.6)


@piece("interiors/coal_pile")
def coal_pile(p):
    with p.at(0, -1):
        p.box(58, 38, 8, OAK, bevel=1)
        p.box(51, 31, 6, "16171a", over=True, bevel=.4)
    rnd = random.Random(12)
    for _ in range(70):
        x, y = rnd.uniform(-22, 22), rnd.uniform(-13, 12)
        with p.at(x - 1, y - 1, rnd.uniform(0, 90)):
            p.box(rnd.uniform(2.2, 3.4), rnd.uniform(2.2, 3.4), 9 + rnd.uniform(0, 3) - abs(x) * .05, rnd.choice(("3a3c44", "4a4c56", "2c2e34")), bevel=1)
    p.line(9, -9, 20, 8, 1.6, 14, "9a6a3a", bevel=.5)
    with p.at(21, 10.4, -30):
        p.box(5.6, 6.4, 13, "9aa0a8", metal=.6, bevel=.6)


@piece("interiors/wash_tubs")
def wash_tubs(p):
    for x in (-17.1, 5.7):
        with p.at(x, -.5):
            p.box(22.6, 21, 9, "a8b0b8", r=2.6, bevel=1, metal=.4)
            p.box(17.6, 15.6, 7, "a8c8d8", r=1.6, over=True, bevel=.6)
            dot(p, -3, -1, 2.2, 7.2, "c8dce6", bevel=.6)
            dot(p, 2.6, 2.6, 1.6, 7.2, "c8dce6", bevel=.6)
    with p.at(23.5, -1):
        p.box(11, 18, 11, "b8884e", r=.8, bevel=.6)
        for y in (-5, -2.6, -.2, 2.2, 4.6):
            p.line(-2.8, y, 2.8, y, .9, 11.4, "f0e8d8", over=True, bevel=.3, power=1.3)


@piece("interiors/mop_bucket")
def mop_bucket(p):
    with p.at(0, 1.5):
        p.disc(7.3, 9, "8a929c", bevel=1, metal=.4)
        p.disc(5.8, 7, "4a5a66", over=True, bevel=.6)
        dot(p, -1.2, 1.6, 2.6, 8, "e8e2d0", bevel=1.6)
    p.line(-.6, 2.4, 5.6, -8.2, 1.2, 14, "b8884e", bevel=.4)


@piece("interiors/kennel")
def kennel(p):
    p.box(35, 31, 5, "4a4a4e", r=.6, bevel=.6)
    p.box(32, 28, 3, "b48850", over=True, bevel=.4)
    with p.at(-.6, 1.6):
        p.disc(10.6, 9, "c87a3a", ry=5.6, bevel=4)
        dot(p, 2, -.8, 2.6, 10, "f0ece0", ry=2.2, bevel=1.4)
    with p.at(-8.6, -2.2):
        p.disc(4.6, 10, "c87a3a", ry=3.8, bevel=2.4)
        dot(p, -1.4, 2.4, 2.6, 9.6, "8a4a22", ry=1.6, bevel=1, power=1.3)
    for x in np.arange(-15.5, 16, 2.6):
        p.line(x, -14, x, 14, .7, 6, "8a8e92", metal=.5, bevel=.2, power=.8)
    for y in (-14.6, 14.6):
        slab(p, 0, y, 35, 1.6, 14.4, "3a3a3e", bevel=.3)
    for x in (-16.6, 16.6):
        slab(p, x, 0, 1.6, 31, 14.4, "3a3a3e", bevel=.3)


@piece("interiors/exam_table")
def exam_table(p):
    p.box(57.2, 25.2, 12, "c8ccd2", r=1.4, metal=.5, bevel=1)
    p.box(52, 20.6, 12.6, "eef0f0", r=1.6, over=True, bevel=1.4)
    slab(p, 0, 0, 3.4, 25.6, 13.4, "6a3a20", bevel=.6)
    slab(p, 0, 0, 2.4, 3, 14, BRASS, metal=.8, bevel=.4)


@piece("interiors/type_table")
def type_table(p):
    with p.at(0, -1):
        p.box(68, 28, 12, "8a96a4", r=1, metal=.4, bevel=1)
    for x in (-21.4, -1.4, 18.6):
        with p.at(x, -1.6):
            p.box(17.4, 20, 12.6, "2a2e36", r=.6, over=True, bevel=.4)
            slab(p, 0, -7.6, 15, 2, 12.9, "d8dade", bevel=.2)
            for yy in (-4, -1.6, .8, 3.2, 5.6):
                p.line(-6, yy, 6, yy, .8, 12.8, "6a6e78", over=True, bevel=.2, power=1.1)
    p.line(29, -6, 31, 6, 1.2, 13.4, "c8a040", over=True, metal=.5, power=1.4)


@piece("interiors/printing_press")
def printing_press(p):
    for y in (-26.6, 26.6):
        slab(p, -6, y, 158, 12.6, 26, "3a3c42", r=2, bevel=1.4)
        for k in range(6):
            with p.at(-71 + k * 28.4, y):
                p.disc(4.6, 27, "4a4e56", bevel=1, metal=.4)
                p.disc(1.6, 29, BRASS, metal=.8)
    slab(p, -6, 0, 150, 40, 14, "2a2c32", bevel=.6)
    for k in range(6):
        with p.at(-71 + k * 28.4, 0):
            p.box(13.4, 42, 20, "9aa0aa", bevel=4, drop=4)
            for yy in np.arange(-12, 13, 3):
                p.line(-3.4, yy, 3.4, yy, .5, 20.2, "6a6e76", over=True, bevel=.1, power=.6)
        if k < 5:
            slab(p, -57 + k * 28.4, 0, 12, 34, 16, "e8e0c8", bevel=.6)
    slab(p, 75.6, 0, 9, 34, 16, "e8e0c8", bevel=.6)
    dot(p, 74.6, 7.4, 1.2, 16.6, RED, power=1.6)
    with p.at(78.4, 0):
        p.box(13, 25, 13, OAK, r=1, bevel=1)
        p.box(9, 20, 13.4, "f0ead8", over=True, bevel=.4)
        for yy in np.arange(-8, 9, 2.2):
            p.line(-3.4, yy, 3.4, yy, .6, 13.6, "9a9480", over=True, bevel=.2, power=1)


@piece("interiors/switchboard")
def switchboard(p):
    with p.at(.2, -.5):
        p.box(41.5, 15, 14, OAK, r=.6, bevel=1)
    with p.at(.2, -.5):
        p.box(38, 12, 14.2, "4a2a1a", over=True, bevel=.4)
    for r in range(3):
        for k in range(12):
            dot(p, -16.6 + k * 3.1, -4.4 + r * 2.8, .8, 14.6, "d8a040" if r < 2 else "c8c0a8", metal=.6, power=1.5)
    for x0, x1, c in ((-10, -6, RED), (-4, 1, "3a8a4a"), (2, 5, "e8e2d0"), (6, 11, RED), (9, 14, "3a8a4a")):
        p.line(x0, -1.6, x1, 5.6, .9, 15, c, over=True, bevel=.2, power=1.4)


@piece("interiors/mailboxes")
def mailboxes(p):
    with p.at(0, -.5):
        p.box(62, 15, 6, "4a2a1a", r=.6, bevel=.8)
    for k in range(8):
        x = -24.6 + k * 7.03
        slab(p, x, -.4, 6, 11.4, 8, "c8963a", metal=.5, r=.4, bevel=.5)
        slab(p, x, -2.6, 4.2, 2.6, 8.4, "efe6d0", bevel=.2)
        dot(p, x, 2.4, .7, 8.6, "6a4a1a", power=1.4)
        if k in (1, 6):
            slab(p, x + .6, -5.4, 3.6, 3, 9, "f4f0e4", turn=-12)


@piece("interiors/ticket_booth")
def ticket_booth(p):
    p.box(64, 38.6, 14, OAK, r=1, bevel=1.2)
    slab(p, 0, -5.4, 57, 20.4, 30, "3a2418", bevel=1.2)
    dot(p, -19, -5, 2.6, 31, "4a3020")
    slab(p, 14.6, -5.4, 10.6, 6, 30.6, PAPER, bevel=.3)
    slab(p, 0, 9.6, 52, 8, 14.4, "b8d0dc", bevel=.4)
    for x in np.arange(-24, 25, 3):
        p.line(x, 6, x, 13.4, .7, 15, "c8a040", over=True, metal=.6, power=.9)
    slab(p, 0, 15.6, 17.6, 5.6, 16, "d8a840", metal=.6, r=.6, bevel=.6)


@piece("interiors/turnstile")
def turnstile(p):
    with p.at(.2, -.2):
        p.disc(3.6, 10, "3a3a40", bevel=1.2)
        for a in (-150, -30, 90):
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            p.line(c * 1.6, s * 1.6, c * 9.4, s * 9.4, 1.4, 12, "c8ccd4", metal=.6, bevel=.5)
            dot(p, c * 9.4, s * 9.4, 1.0, 12.4, "e0e4e8", metal=.6)
        p.disc(2.0, 14, "e0a830", metal=.8, bevel=.8)


@piece("interiors/sluice")
def sluice(p):
    slab(p, 0, .6, 64, 17.6, 8, "3a3c40", bevel=.8)
    for x in np.arange(-28, 29, 8):
        p.line(x, -7.6, x, 8.6, .8, 8.2, "2a2c30", over=True, bevel=.2, power=1.1)
    for x in (-32.6, 32.6):
        slab(p, x, 0, 4.6, 22, 16, "4a4e58", metal=.4, bevel=.8)
    with p.at(0, -6.6):
        p.ring(4.6, 1.4, 20, "b82a24", bevel=.5)
        p.disc(3.8, 18, "3a3e48", bevel=.6)
        p.line(-4, 0, 4, 0, .8, 19, "b82a24", over=True, power=1.3)
        p.line(0, -4, 0, 4, .8, 19, "b82a24", over=True, power=1.3)


@piece("interiors/valve", scale=.97)
def valve(p):
    p.ring(5.4, 1.4, 10, "b82a24", bevel=.6)
    for a in range(0, 180, 30):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.line(-c * 5, -s * 5, c * 5, s * 5, 1.0, 9.6, "a82420", bevel=.4)
    p.disc(1.6, 11, "8a1c1a", bevel=.6)


@piece("interiors/ladder")
def ladder(p):
    p.box(18, 29.4, 2, "2a2c30", bevel=.4)
    for x in (-6, 6):
        p.line(x, -14, x, 13.6, 2, 8, "5a5e66", metal=.4, bevel=.6)
    for k in range(7):
        y = -11.4 + k * 4.1
        p.line(-6, y, 6, y, 1.6, 9, "a8acb4", metal=.5, bevel=.6)


@piece("interiors/hand_truck")
def hand_truck(p):
    for x in (-3.8, 3.8):
        p.line(x, -7.2, x, 7, 1.4, 10, "5a5e66", metal=.4, bevel=.5)
    for y in (-4, 0, 4):
        p.line(-3.8, y, 3.8, y, .9, 9.6, "4a4e56", metal=.4, bevel=.3)
    slab(p, 0, 7.6, 9.6, 2.4, 6, "6a6e76", metal=.4)
    for x in (-5.4, 5.4):
        slab(p, x, 8.1, 2.4, 4, 7, "1c1c20", r=.8, bevel=.8)
    for x in (-3.8, 3.8):
        dot(p, x, -7.4, 1.0, 11, "1c1c20")


@piece("interiors/cage_lamp")
def cage_lamp(p):
    p.disc(4, 6, "3a3c42", bevel=1)
    p.disc(2.8, 6.6, "ffe8a0", light=.97, over=True, bevel=1)
    p.line(-3.4, 0, 3.4, 0, .7, 7, "2a2c30", over=True, power=1.5)
    p.line(0, -3.4, 0, 3.4, .7, 7, "2a2c30", over=True, power=1.5)


@piece("interiors/lantern")
def hand_lantern(p):
    with p.at(.4, .8):
        p.disc(4.3, 7, "3a3c42", bevel=1)
        p.disc(2.8, 7.4, "ffd87a", light=.96, over=True, bevel=1)
        p.line(-3, 0, 3, 0, 1.0, 9, "5a5e66", over=True, power=1.5)


@piece("interiors/telephone")
def telephone(p):
    p.disc(4, 6, "1e1e22", bevel=1.6)
    with p.at(1.8, -2.4):
        p.disc(2.4, 10, "2a2a30", bevel=1.4)
    p.disc(1.4, 12, "2a2a30", bevel=.8)
    dot(p, -.4, 1.2, 1.1, 8, "e0a830", metal=.7, power=1.6)


@piece("interiors/typewriter")
def typewriter(p):
    slab(p, 0, -6.6, 9, 4, 12, PAPER, bevel=.3)
    with p.at(0, 2):
        p.box(15, 12, 9, "1e1e22", r=1.4, bevel=1.4)
        slab(p, 0, -5.4, 15.6, 2.4, 11, "2a2a30", r=.8, bevel=.6)
        for r, n in enumerate((6, 6, 5)):
            for k in range(n):
                dot(p, -(n - 1) * 1.1 + k * 2.2, -1.2 + r * 2.0, .7, 10, "f0ece0", power=1.6)


@piece("interiors/radio")
def radio(p):
    p.box(15.6, 10.8, 12, WOOD, r=3, bevel=1.8)
    slab(p, 0, 1.8, 8.6, 4.2, 12.3, "e0c890", r=.6, bevel=.4)
    for x in (-2.6, 2.6):
        dot(p, x, -2.4, 1.1, 12.6, "e8d8a0", power=1.4)


# ================================================================== flat pieces on walls (the wall at the top)

@piece("interiors/noticeboard")
def noticeboard(p):
    frame_at(p, 0, -.45, 58.2, 12.2, 4, OAK, "a8784a", border=1.4)
    rnd = random.Random(6)
    for k, x in enumerate(np.arange(-24.4, 25, 5.4)):
        c = rnd.choice(("e8e2cc", "f0ead8", "c8d8e8", "e0d8b8"))
        slab(p, x, -.2 + rnd.uniform(-.4, .4), 4.4, 7.6, 4.6, c, bevel=.2)
        dot(p, x, -3.2, .6, 5, rnd.choice((RED, "2f4fa0")), power=1.8)


@piece("interiors/chalkboard")
def chalkboard(p):
    frame_at(p, 0, -.45, 63.2, 12.2, 4, OAK, "1e3a2c", border=1.4)
    rnd = random.Random(14)
    for y in (-2.6, 0, 2.6):
        x = -27.0
        while x < 26:
            w = rnd.uniform(3, 8)
            p.line(x, y, min(x + w, 27), y, .6, 4.4, "4a6a58", over=True, bevel=.1, power=.9)
            x += w + rnd.uniform(1.4, 3)


@piece("interiors/photo_wall")
def photo_wall(p):
    for x, w, y in ((-19.5, 8.4, .2), (-10, 7.9, .5), (.5, 9.3, .2), (11.6, 9.3, .5), (21.4, 9.3, .2)):
        frame_at(p, x, y, w, 7.8, 4, "2a2420" if x != -10 else "8a6236", "c8c0a8", border=1.2)
        for xx in (-1.2, 1.2):
            dot(p, x + xx, .2, .9, 4.4, "3a3632", ry=1.4, power=1.3)


@piece("interiors/portrait")
def portrait(p):
    frame_at(p, 0, -.45, 25.4, 12, 4, "c8a040", "2a2420", border=1.6, metal=0)
    dot(p, 0, -1.4, 2.2, 4.6, "d8b898", bevel=.6)
    dot(p, 0, 3.6, 3.6, 4.4, "141416", ry=1.6, bevel=.6)


@piece("interiors/wall_map")
def wall_map(p):
    slab(p, 0, -.45, 67.6, 10, 3, "ece4cc", bevel=.4)
    for x in (-20, -11, -1):
        slab(p, x, -1, 7, 6, 3.2, "c8a47a", bevel=.2)
    p.poly([(10, -5.4), (18, -5.4), (15, 4.4), (8, 4.4)], 3.2, "8fb4d8", over=True, bevel=.2)
    p.line(-30, .6, 30, .6, .6, 3.4, "8a7a5a", over=True, bevel=.1, power=1.2)
    for x in (-26, -15.4, -6, 12.6, 22):
        dot(p, x, .6, .8, 3.6, RED, power=1.8)


@piece("interiors/wall_prints")
def wall_prints(p):
    for k, x in enumerate((-21.5, 0, 21.5)):
        frame_at(p, x, -.2, 19.2 if k == 1 else 16.5, 9.6, 4, "3a2418", "e8dfc4", border=1.4)
        if k == 1:
            p.line(x - .2, -2.2, x - .2, 2.6, 1.2, 4.6, "3a2a22", over=True, bevel=.2, power=1.3)
            dot(p, x, -2.2, 1.2, 4.8, RED, power=1.4)
        else:
            with p.at(x, 0):
                p.disc(4.4, 4.4, "4a3020", ry=1.4, bevel=.3, over=True)
                dot(p, 0, -1, 1.1, 4.8, RED if k == 0 else "2f4fa0", power=1.4)


@piece("interiors/charter")
def charter(p):
    frame_at(p, -9.5, -.5, 18.1, 9.2, 4, "6a4a2a", "efe6d0", border=1.2)
    for y in (-2.2, 1.6):
        p.line(-16, y, -3, y, .6, 4.4, "a89878", over=True, bevel=.1, power=1)
    dot(p, -9.5, .6, 1.4, 4.8, RED, power=1.6)
    frame_at(p, 10, -.2, 16.2, 8.7, 4, "2a2420", "4a4844", border=1.2)
    for k in range(6):
        dot(p, 5.1 + k * 1.95, -.2, .8, 4.6, "b0aca4", ry=1.3, power=1.3)


# ================================================================== the street

@piece("props/hydrant", scale=.78)
def hydrant(p):
    p.box(13.5, 4.6, 5, RED, r=2, bevel=1.4)
    for s in (-1, 1):
        with p.at(6.2 * s, 0):
            p.box(2.2, 5.6, 5.4, "8e1c22", r=.8)
    p.disc(4.6, 8, RED, bevel=3)
    p.ring(3.6, 1.1, 9, "e0563f")
    p.disc(1.9, 11, BRASS, metal=.8, bevel=1)


@piece("props/hydrant_broken")
def hydrant_broken(p):
    for a in (20, 110, 200, 290):
        with p.at(5.2 * math.cos(math.radians(a)), 5.2 * math.sin(math.radians(a)), a):
            p.box(2.6, 2.4, 3, "8e1c22", bevel=.6)
    p.disc(5.2, 5, RED, bevel=1.4)
    p.disc(3.4, 3, "141416", over=True, bevel=.6)
    for k in range(6):
        a = math.radians(k * 60 + 15)
        dot(p, 4.3 * math.cos(a), 4.3 * math.sin(a), .65, 5.6, BRASS, metal=.8, power=1.8)


@piece("props/lamp_base", scale=.77)
def lamp_base(p):
    p.disc(5.6, 3, IRON, bevel=2)
    p.ring(4.0, 1.2, 4, IRON_L)
    p.disc(2.3, 8, IRON_L, bevel=1)


@piece("props/lamp_head", scale=.62)
def lamp_head(p):
    pts = [(9 * math.cos(math.radians(22.5 + 45 * k)), 9 * math.sin(math.radians(22.5 + 45 * k))) for k in range(8)]
    p.poly(pts, 4, "3a3d46", bevel=1.5)
    p.poly([(x * .82, y * .82) for x, y in pts], 4, "f4e2a8", bevel=1, over=True, light=.95)
    p.poly([(x * .6, y * .6) for x, y in pts], 7, IRON, bevel=2, over=True)
    p.disc(1.6, 10, IRON_L, bevel=1)


@piece("props/lamp_head_broken")
def lamp_head_broken(p):
    pts = [(9.6 * math.cos(math.radians(22.5 + 45 * k)), 9.6 * math.sin(math.radians(22.5 + 45 * k))) for k in range(8)]
    p.poly(pts, 4, "3a3d46", bevel=1.2)
    p.poly([(x * .86, y * .86) for x, y in pts], 4.2, "e8dcb4", bevel=1, over=True)
    p.poly([(x * .68, y * .68) for x, y in pts], 4, "24262c", bevel=.6, over=True)
    for a in (45, 160, 240, 330):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        p.poly([(c * 4.4 - s * 1.2, s * 4.4 + c * 1.2), (c * 6.4, s * 6.4), (c * 4.4 + s * 1.2, s * 4.4 - c * 1.2)][::-1], 5, "a8c4d4", bevel=.4, over=True)
    p.disc(2.6, 7, IRON, bevel=1.4)
    p.disc(1.1, 8, IRON_L, bevel=.6)


@piece("props/mailbox", scale=.86)
def mailbox(p):
    p.box(12, 9, 9, "3c5b3a", r=3.2, bevel=3)
    with p.at(0, -1):
        p.box(8, 2.2, 10, "7d9b62", over=True)
    with p.at(0, 3.2):
        p.box(9, 1.2, 8, "22351f", over=True)


@piece("props/trash_can", scale=.85)
def trash_can(p):
    p.disc(7.2, 7, "7d828a", bevel=1.6)
    p.ring(6.0, 1.1, 7.2, "a7adb5")
    p.disc(4.8, 8, "8a9098", bevel=2.5)
    p.box(6, 2, 10, "4a4f58", r=1, over=True)


@piece("props/call_box", scale=.98)
def call_box(p):
    p.box(11, 11, 10, "27468a", r=2, bevel=2)
    p.box(7, 7, 10.4, "3c62b4", r=1, bevel=1, over=True)
    p.disc(1.9, 12, "f0d070", metal=.8)


@piece("props/crate", scale=.92)
def crate(p):
    p.box(22, 22, 14, WOOD_L, bevel=1)
    for k in (-1, 0, 1):
        with p.at(0, 5.6 * k):
            p.line(-10, 3.2, 10, 3.2, .9, 14.1, WOOD, over=True, bevel=.2, power=1.4)
    p.line(-9, -9, 9, 9, 2.6, 15, "a86d42", over=True)
    for x, y, w, h in ((0, -9.6, 22, 2.8), (0, 9.6, 22, 2.8), (-9.6, 0, 2.8, 22), (9.6, 0, 2.8, 22)):
        with p.at(x, y):
            p.box(w, h, 15.4, "a86d42", over=True)


@piece("props/crates")
def crates(p):
    crate_at(p, -9.2, 6.4, 15, 15, turn=-3, z=12)
    crate_at(p, 8.8, 7.4, 15.6, 15.6, turn=-13, z=12)
    crate_at(p, -.4, -7.6, 16.4, 16.4, turn=8, z=18)


@piece("props/barrel", scale=.88)
def barrel(p):
    p.disc(8.6, 12, WOOD, bevel=1.4)
    p.ring(8.0, 1.3, 13, IRON_L)
    p.disc(6.6, 11.5, WOOD_L, bevel=.5, over=True)
    for k in (-3.6, -1.2, 1.2, 3.6):
        p.line(k, -5.4, k, 5.4, .7, 11.6, WOOD_D, over=True, bevel=.2, power=1.5)
    p.disc(1.3, 12.4, IRON, over=True)


@piece("props/newsstand")
def newsstand(p):
    with p.at(0, -.4, s=.94):
        p.box(44, 26, 10, WOOD_D, bevel=1)
        with p.at(0, 5.5):
            p.box(41, 13, 10.5, WOOD, over=True)
        for i, c in enumerate((PAPER, "e9e2cc", PAPER, "d9b9a0", PAPER, "b8c6cf", PAPER)):
            with p.at(-17.1 + i * 5.7, 6):
                p.box(4.7, 9.4, 11.5, c, bevel=.4, over=True)
                p.line(-1.6, -3, 1.6, -3, 1, 11.7, "3a3832", over=True, bevel=.2, power=1.6)
                p.box(2.6, 2.6, 11.7, "8d8778", over=True, bevel=.2)
        with p.at(0, -7.5):
            p.box(46, 9, 17, "2f5f4c", bevel=2)
            for k in range(-3, 4):
                with p.at(k * 6.6, 0):
                    p.box(2.6, 9, 17.4, "4c8a70", over=True, bevel=.4)


@piece("props/film_can")
def film_can(p):
    with p.at(.2, 0):
        p.disc(6.2, 4, "9aa0a8", metal=.6, bevel=1)
        p.ring(5.2, .8, 4.4, "c8ccd2", over=True, metal=.6)
        slab(p, 0, -2.6, 6, 2, 4.4, "e8e8e4", bevel=.2)
        slab(p, 0, 2.8, 5, 1.6, 4.4, "e8e8e4", bevel=.2)
        dot(p, 0, 0, 1.0, 5, "5a5e66", power=1.4)


@piece("props/gas_pump")
def gas_pump(p):
    p.line(4.6, 2.6, 7.6, 5.4, 1.0, 6, "2a2a2e", bevel=.4)
    p.line(7.6, 5.4, 7.2, 7, 1.0, 6, "2a2a2e", bevel=.4)
    with p.at(-.2, -.4):
        p.box(11.4, 11.4, 22, "c42a24", r=1.6, bevel=1.6)
        p.disc(3.3, 23, "f0ece0", bevel=.8)
        p.disc(1.6, 23.4, "e0a030", over=True, power=1.4)


@piece("props/lantern")
def lantern(p):
    p.disc(3.4, 6, "c42a24", bevel=1.4)
    p.disc(1.8, 8, "ff6a4a", light=.9, over=True)
    p.disc(1.0, 9, "2a2a2e", bevel=.4)


@piece("props/wreath")
def wreath(p):
    p.ring(4.2, 3.4, 3, "2f5a2c", bevel=1.4)
    for k in range(10):
        a = math.radians(k * 36 + 10)
        dot(p, 4.2 * math.cos(a), 4.2 * math.sin(a), .9, 4, ("c42a24", "f0ece0", "e8c030")[k % 3], bevel=.4, power=1.6)


@piece("props/taxi_sign")
def taxi_sign(p):
    p.disc(10.3, 6, "1c1c1e", bevel=1.2)
    for k in range(14):
        a = math.radians(k * 360 / 14 + 8)
        with p.at(9.5 * math.cos(a), 9.5 * math.sin(a), k * 360 / 14 + 8 + 90):
            p.box(2.4, 1.1, 6.4, "f0b020", over=True, bevel=.2, power=1.6)
    p.disc(8.6, 6.6, "f0e8d0", over=True, bevel=1)


TAXI = ["###..#..#.#.#", ".#..#.#.#.#.#", ".#..###..#..#", ".#..#.#.#.#.#", ".#..#.#.#.#.#"]


def post_taxi(img):
    a = np.asarray(img).copy()
    h, w = a.shape[:2]
    x0, y0 = (w - len(TAXI[0]) + 1) // 2, (h - 5 + 1) // 2
    for j, row in enumerate(TAXI):
        for i, ch in enumerate(row):
            if ch == "#":
                a[y0 + j, x0 + i] = (28, 26, 30, 255)
    return Image.fromarray(a, "RGBA")


@piece("props/barber_pole")
def barber_pole(p):
    p.disc(4.6, 20, "f0ece4", bevel=2)
    for k in range(3):
        a = math.radians(k * 120 - 90)
        with p.at(2.6 * math.cos(a), 2.6 * math.sin(a), k * 120):
            p.box(1.8, 3.4, 20.6, RED if k != 2 else "2f4fa0", over=True, bevel=.4, power=1.4)
    p.disc(1.4, 22, "e8e2d0", bevel=.6)


@piece("props/pushcart")
def pushcart(p):
    for y in (-10.4, 10.4):
        slab(p, 0, y, 8, 2.6, 8, "1c1c20", r=.8, bevel=.8)
    for y in (-3, 3):
        p.line(12, y, 18.6, y, 1.0, 9, "6a4a2a", bevel=.4)
    with p.at(-1.6, 0):
        p.box(29, 19.4, 10, "8a6a3a", r=1, bevel=1)
        p.box(26, 17, 13, "7a8a62", r=3, bevel=3, drop=2)
        for x in (-7, 0, 7):
            p.line(x, -8, x - .6, 8, .8, 13.4, "5a6a4a", over=True, bevel=.2, power=1.2)


@piece("props/roadblock")
def roadblock(p):
    for x in (-27, 27):
        p.line(x - 3, -6, x + 3, 6, 1.4, 6, "7a4a2a", bevel=.4)
        p.line(x + 3, -6, x - 3, 6, 1.4, 6, "7a4a2a", bevel=.4)
    stripes(p, -33.4, 34.8, 0, 4.4, 10)
    dot(p, 0, 0, 2.2, 12, "ff8a3a", light=.95, power=1.4)


def stripes(p, x0, x1, y, h, z):
    with p.at((x0 + x1) / 2, y):
        p.box(x1 - x0, h, z, "f0ece4", bevel=.5)
        for x in np.arange(x0 - (x0 + x1) / 2, (x1 - x0) / 2, 5.2):
            p.poly([(x, -h / 2), (x + 2.6, -h / 2), (x + 2.6 - h * .6, h / 2), (x - h * .6, h / 2)], z + .1, "c42a24", over=True, bevel=.2, power=1.2)


@piece("props/barricade")
def barricade(p):
    for x in (-34, 34):
        p.line(x - 3, -7.4, x + 3, 7.4, 1.6, 6, "7a4a2a", bevel=.4)
        p.line(x + 3, -7.4, x - 3, 7.4, 1.6, 6, "7a4a2a", bevel=.4)
    stripes(p, -44.2, 44.2, 0, 6.8, 10)
    slab(p, 0, 0, 33.4, 7.8, 10.6, "3a3a3e", bevel=.3)
    slab(p, 0, 0, 31, 5.4, 10.8, "f0ece4", bevel=.2)


@piece("props/works_ladder")
def works_ladder(p):
    for y in (-3.2, 3.2):
        p.line(-16, y, 16.4, y, 1.6, 6, "c8a060", bevel=.5)
    for k in range(9):
        x = -14.4 + k * 3.6
        p.line(x, -3.2, x, 3.2, 1.0, 5.6, "b89050", bevel=.3)


@piece("props/headstone")
def headstone(p):
    stone_face(p, 17, 11, "9a9ea0", seed=1)


@piece("props/headstone_b")
def headstone_b(p):
    stone_face(p, 15.4, 10.6, "6e747a", arch=False, shoulder=True, seed=2)


@piece("props/headstone_c")
def headstone_c(p):
    stone_face(p, 19, 8.6, "cfcfc6", arch=False, seed=3)


@piece("props/grave_cross")
def grave_cross(p):
    with p.at(0, 5.6):
        p.box(8, 4.2, 4, STONE_D, r=.6, bevel=.8)
        p.box(6, 3, 6, "a8aaa4", r=.4, bevel=.8)
    slab(p, 0, -1.6, 3.6, 12, 12, "e0e0d8", bevel=.6, light=.66)
    slab(p, 0, -2.4, 11, 3.6, 12, "e0e0d8", bevel=.6, light=.66)
    slab(p, 0, -7, 3.6, 1.2, 12.4, "f4f4ee", light=.95)
    for x in (-2.4, 2.4):
        dot(p, x, 7.4, .8, 6.4, MOSS, light=.55)


@piece("props/obelisk")
def obelisk(p):
    with p.at(.2, 13.6):
        p.box(14.4, 6.6, 4, STONE_D, r=.6, bevel=1)
    with p.at(.2, 10.8):
        p.box(11.6, 6, 8, "9a9c98", r=.4, bevel=1, light=.62)
    p.poly([(-1.6, -13), (1.6, -13), (2.8, 8.2), (-2.8, 8.2)], 20, "8a8c8a", bevel=.6, light=.6)
    p.poly([(-1.6, -13), (-.2, -13), (-.8, 8.2), (-2.8, 8.2)], 20.2, STONE_L, bevel=.4, over=True, light=.9)
    p.poly([(0, -16.4), (1.6, -13), (-1.6, -13)], 22, STONE_L, bevel=.3, over=True, light=.97)
    for y in (10, 12):
        p.line(-3.4, y, 3.4, y, .7, 8.4, "4b4e4e", over=True, bevel=.1, power=1.5, light=.5)


@piece("props/stall_a")
def stall_a(p):
    stall(p, "b8302c")


@piece("props/stall_b")
def stall_b(p):
    stall(p, "2a7a46")


def stall(p, colour):
    for k in range(4):
        with p.at(-25.2 + k * 16.8, 17.2):
            p.box(13, 7.6, 8, "6a4a2a", bevel=.6)
            p.disc(4.6, 9, ("8a9a3a", "d8a830", "8a9a3a", "7aa040")[k] if colour == "b8302c" else ("d8a830", "8a9a3a", "d8a830", "7aa040")[k], ry=2.6, bevel=1.6)
    with p.at(0, -3.6):
        p.box(70.6, 33.4, 20, "ece6d6", r=.8, bevel=1.2)
        for k in range(8):
            slab(p, -31 + k * 8.9, 0, 4.4, 33, 20.2, colour, bevel=.4)
        slab(p, 0, -15.8, 70.6, 1.6, 21, "d8d0bc", bevel=.3)


@piece("props/flowerbed")
def flowerbed(p):
    p.disc(25.2, 5, "c8c6c0", ry=24.2, bevel=1.4)
    p.disc(22.6, 4, "2a2018", ry=21.6, over=True, bevel=.8)
    rnd = random.Random(31)
    for k in range(56):
        a, r = rnd.uniform(0, 6.283), 12.5 * math.sqrt(rnd.random())
        x, y = -1 + r * math.cos(a), -1.6 + r * math.sin(a) * .95
        dot(p, x, y, rnd.uniform(1.4, 2.2), 7 + rnd.uniform(0, 2), rnd.choice(("2f6a2c", "3f7a36", "4a8a3e")), bevel=1.2)
    for k in range(18):
        a, r = rnd.uniform(0, 6.283), 11.5 * math.sqrt(rnd.random())
        dot(p, -1 + r * math.cos(a), -1.6 + r * math.sin(a), .8, 10, rnd.choice(("e89a30", "e8c030", "c84a7a", "d8482a")), power=1.8)


# ================================================================== output

def frame(spec):
    w, h = spec["display_size"]
    return round(w / ART + 2), round(h / ART + 2)


POST = {"props/taxi_sign": post_taxi}


def render(kind, specs):
    f, scale, ground, outline = PIECES[kind]
    aw, ah = frame(specs[kind])
    p = Prop(aw, ah, seed=len(kind), scale=scale)
    f(p)
    img = p.pixel(ground, outline)
    if kind in POST:
        img = POST[kind](img)
    return bleed(img), p


import u009_pieces  # noqa: E402
u009_pieces.register(piece, crate_at)
import u010_pieces  # noqa: E402
u010_pieces.register(piece)
import u0105_pieces  # noqa: E402
u0105_pieces.register(piece)
import u011_pieces  # noqa: E402
u011_pieces.register(piece)
import u015_pieces  # noqa: E402
u015_pieces.register(piece)


def low_priority():
    if os.name == "nt":
        try:
            import ctypes
            k = ctypes.windll.kernel32
            k.SetPriorityClass(k.GetCurrentProcess(), 0x4000)      # below normal: the desktop is shared
        except Exception:
            pass


def main():
    low_priority()
    args = sys.argv[1:]
    specs = json.load(open(os.path.join(RES, "Data", "specs.json"), encoding="utf-8"))
    wanted = [k for k in PIECES if not args or k in args or k.split("/")[1] in args]
    for kind in wanted:
        img, p = render(kind, specs)
        path = os.path.join(OUT, kind + ".png")
        os.makedirs(os.path.dirname(path), exist_ok=True)
        img.save(path, optimize=True)
        print(kind.split("/")[1], end=" ", flush=True)
    print()
    # the list covers every piece on disk, so drawing a few never drops the rest
    kinds = {}
    for kind in PIECES:
        path = os.path.join(OUT, kind + ".png")
        if os.path.exists(path):
            kinds[kind] = list(Image.open(path).size)
    lines = [f'  "{k}": [{w}, {h}]' for k, (w, h) in sorted(kinds.items())]
    with open(os.path.join(RES, "Data", "px_props.json"), "w", encoding="utf-8", newline="\n") as f:
        f.write('{\n "art_pixel": %s,\n "kinds": {\n%s\n }\n}\n' % (round(ART, 7), ",\n".join(lines)))


if __name__ == "__main__":
    main()
