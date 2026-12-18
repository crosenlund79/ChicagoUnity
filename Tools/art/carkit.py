"""The drawing kit for the hybrid cars (Tools/art/hybrid_cars.py), ported from ChicagoVisualLab v0.3.1
(Tools/art/propkit.py, paint_people.py and make_cars.py), keeping only what the pixel finish needs.

A car is drawn from simple shapes into a height field with a material for every sample, six samples to an art pixel. Each
art pixel then takes the material that fills most of it (small telling parts count for more), and that material's colour
from a five-step ramp by the light falling on it from the upper left of the screen. The light stays put whichever way the
car points, which is why every direction is drawn for itself.

Sizes are map pixels at the lab's 100 % (Data/vehicles.json), x along the car to the nose, y to its right, 0, 0 its middle.
"""
import colorsys
import contextlib
import ctypes
import math
import os
import sys

import numpy as np
from PIL import Image

ART = 600 / 540            # map pixels to an art pixel
OVER = 6                   # samples to an art pixel
RES = OVER / ART           # samples to a map pixel
KEY = np.array([-0.55, -0.835, 1.35]) / math.sqrt(0.55 ** 2 + 0.835 ** 2 + 1.35 ** 2)
P = ART                    # one art pixel: lines lie half a pixel off the middle, so they fill one row and not parts of two

CHROME, LENS, LAMP, TYRE, WHITE = "8e96a2", "efe0ae", "b8262a", "17171b", "dcd8cc"
GLASS, GLASS_L, GLASS_D, SEAM = "5b8aa6", "a9d2e2", "2b4258", "17130f"
BRASS, AMBER, SLAT = "b8933a", "e0a13a", "4a4e58"


def low_priority():
    """Below normal priority: the machine is shared, and this is never urgent."""
    if sys.platform == "win32":
        ctypes.windll.kernel32.SetPriorityClass(ctypes.windll.kernel32.GetCurrentProcess(), 0x4000)
    else:
        os.nice(10)


# ------------------------------------------------------------------ colour and the pixel vote (paint_people.py)


def rgb_of(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def pale(hexa, k):
    return "".join(f"{min(255, int(int(hexa[i:i + 2], 16) * k)):02x}" for i in (0, 2, 4))


def ramp(hexa, metal=0.0):
    """Five steps from shadow to light. Shadows lean to blue and gain colour, lights lean to amber: the two lights of the city's nights."""
    h, s, v = colorsys.rgb_to_hsv(*rgb_of(hexa))
    v = max(v, 0.13)
    steps = []
    for k in ((0.44, 0.56, 0.82, 1.0, 1.2) if metal < 0.5 else (0.40, 0.60, 0.90, 1.25, 1.6)):
        cold, warm = max(0.0, 1 - k) * 0.42, max(0.0, k - 1) * 0.5
        r, g, b = colorsys.hsv_to_rgb(h, min(1, s * (1.0 + cold * 0.35)), min(1, v * k + (0.02 if k < 1 else 0.03)))
        r, g, b = r * (1 - cold * 0.55), g * (1 - cold * 0.28), b * (1 - cold * 0.05) + cold * 0.05
        r, g = r + warm * 0.10, g + warm * 0.06
        steps.append([min(1, x) * 255 for x in (r, g, b)])
    return np.array(steps, np.float32)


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


def bleed(a):
    """Colour under the clear pixels, so smooth filtering at a pixel's edge never pulls in black."""
    a = a.copy()
    known = a[..., 3] > 0
    for _ in range(2):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            near = shift(known.astype(np.int8), dx, dy) > 0
            take = near & ~known
            for c in range(3):
                a[..., c] = np.where(take, shift(a[..., c], dx, dy), a[..., c])
            known = known | take
    return a


# ------------------------------------------------------------------ shapes in a height field (propkit.py)


class Prop:
    def __init__(self, aw, ah, scale=1.0):
        # whole, even numbers of art pixels, so the middle of the picture is the corner between four of them
        self.aw, self.ah = aw, ah
        self.w, self.h = aw * ART, ah * ART
        sw, sh = aw * OVER, ah * OVER
        self.X, self.Y = np.meshgrid((np.arange(sw) + 0.5) / RES - self.w / 2, (np.arange(sh) + 0.5) / RES - self.h / 2)
        self.H = np.zeros((sh, sw), np.float32)
        self.M = np.zeros((sh, sw), np.int32)
        self.S = np.full((sh, sw), -1, np.float32)      # a fixed light, where a shape asks for one
        self.mats, self.info = {}, {}
        self.x, self.y = self.X / scale, self.Y / scale

    def mat(self, hexa, metal=0.0, power=1.0):
        key = (hexa, metal, power)
        if key not in self.mats:
            self.mats[key] = n = len(self.mats) + 1
            self.info[n] = key
        return self.mats[key]

    @contextlib.contextmanager
    def at(self, x=0, y=0, turn=0):
        """Draws the shapes inside moved and turned (degrees, clockwise on screen)."""
        was = self.x, self.y
        a = math.radians(turn)
        dx, dy = self.x - x, self.y - y
        self.x, self.y = dx * math.cos(a) + dy * math.sin(a), -dx * math.sin(a) + dy * math.cos(a)
        yield self
        self.x, self.y = was

    def put(self, d, z, hexa, bevel=1.0, drop=None, dome=None, metal=0.0, light=None, over=False, power=1.0):
        """d: distance to the edge (negative inside). The edge falls `drop` over `bevel`; a dome bulges instead."""
        inside = d <= 0
        if dome is not None:
            height = z + dome * np.sqrt(np.clip(1 - np.clip(1 + d / max(1e-3, bevel), 0, 1) ** 2, 0, 1))
        else:
            t = np.clip(-d / max(1e-3, bevel), 0, 1)
            height = z - (bevel * 0.8 if drop is None else drop) * (1 - t) ** 2
        hit = inside & ((height >= self.H - 0.01) | over)
        self.H[hit] = height[hit]
        self.M[hit] = self.mat(hexa, metal, power)
        self.S[hit] = -1 if light is None else light
        return hit

    def disc(self, r, z, hexa, ry=None, **k):
        ry = ry or r
        q = np.hypot(self.x / r, self.y / ry)
        return self.put((q - 1) * min(r, ry), z, hexa, **k)

    def ring(self, r, width, z, hexa, ry=None, **k):
        ry = ry or r
        q = (np.hypot(self.x / r, self.y / ry) - 1) * min(r, ry)
        return self.put(np.abs(q) - width / 2, z, hexa, **k)

    def box(self, w, h, z, hexa, r=0.0, **k):
        qx, qy = np.abs(self.x) - w / 2 + r, np.abs(self.y) - h / 2 + r
        return self.put(np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r, z, hexa, **k)

    def line(self, x0, y0, x1, y1, width, z, hexa, **k):
        dx, dy = x1 - x0, y1 - y0
        t = np.clip(((self.x - x0) * dx + (self.y - y0) * dy) / max(1e-6, dx * dx + dy * dy), 0, 1)
        return self.put(np.hypot(self.x - x0 - t * dx, self.y - y0 - t * dy) - width / 2, z, hexa, **k)

    def poly(self, points, z, hexa, **k):
        """Convex, clockwise on screen."""
        d = np.full(self.x.shape, -1e9, np.float32)
        for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
            n = math.hypot(bx - ax, by - ay)
            d = np.maximum(d, ((self.x - ax) * (by - ay) - (self.y - ay) * (bx - ax)) / n)
        return self.put(d, z, hexa, **k)

    def light(self):
        gy, gx = np.gradient(self.H, 1 / RES)
        gx, gy = np.clip(gx, -2.5, 2.5), np.clip(gy, -2.5, 2.5)
        s = (-gx * KEY[0] - gy * KEY[1] + KEY[2]) / np.sqrt(gx * gx + gy * gy + 1)
        return np.where(self.S >= 0, self.S, s)

    def shadow(self, reach=14, rise=1.9):
        """Where something nearer the light stands in its way."""
        dark = np.zeros(self.H.shape, bool)
        ux, uy = 0.55, 0.835
        for k in range(1, int(reach * RES), 2):
            dx, dy = round(ux * k), round(uy * k)
            dark |= shift(self.H, dx, dy) - k / RES * rise > self.H + 0.8
        return dark

    def pixel(self):
        """The pixel finish without outline or ground: the material of every art pixel and its colours."""
        m, l, z = vote(self.M, self.light(), self.H, {n: k[2] for n, k in self.info.items()})
        shade = self.shadow().reshape(self.ah, OVER, self.aw, OVER).mean((1, 3)) > 0.5
        on = m > 0
        step = np.digitize(l, (0.42, 0.66, 0.93)) + 1
        step = np.where(on & shade, np.maximum(step - 2, 1), step)
        out = np.zeros((self.ah, self.aw, 4), np.uint8)
        for n, k in self.info.items():
            hit = on & (m == n)
            if hit.any():
                out[hit, :3] = ramp(k[0], k[1])[np.clip(step[hit], 0, 4)].clip(0, 255)
                out[hit, 3] = 255
        return out, m


# ------------------------------------------------------------------ a car's shapes (make_cars.py)


class Car(Prop):
    """A prop with a car's shapes: long curved parts given by their two edges, and a note of which parts are details."""

    def __init__(self, turn, size, cell):
        self.size = size
        super().__init__(cell, cell, scale=size)
        self.details = set()
        self._enter = self.at(0, 0, turn)
        self._enter.__enter__()

    @contextlib.contextmanager
    def near(self, x0, y0, x1, y1):
        """Works only on the samples round this box (a car is hundreds of small strokes on a large sheet)."""
        x, y = self.x, self.y
        a, b, c, d = x[0, 1] - x[0, 0], x[1, 0] - x[0, 0], y[0, 1] - y[0, 0], y[1, 0] - y[0, 0]
        k = a * d - b * c
        at = [((d * (u - x[0, 0]) - b * (v - y[0, 0])) / k, (a * (v - y[0, 0]) - c * (u - x[0, 0])) / k) for u in (x0, x1) for v in (y0, y1)]
        js, ws = zip(*at)
        box = np.s_[max(0, int(min(ws)) - 3):max(0, int(max(ws)) + 4), max(0, int(min(js)) - 3):max(0, int(max(js)) + 4)]
        whole = self.x, self.y, self.H, self.M, self.S
        self.x, self.y, self.H, self.M, self.S = (f[box] for f in whole)
        yield
        self.x, self.y, self.H, self.M, self.S = whole

    def disc(self, r, z, hexa, ry=None, **k):
        with self.near(-r, -(ry or r), r, ry or r):
            return super().disc(r, z, hexa, ry=ry, **k)

    def ring(self, r, width, z, hexa, ry=None, **k):
        with self.near(-r - width * 2, -(ry or r) - width * 2, r + width * 2, (ry or r) + width * 2):
            return super().ring(r, width, z, hexa, ry=ry, **k)

    def box(self, w, h, z, hexa, r=0.0, **k):
        with self.near(-w / 2, -h / 2, w / 2, h / 2):
            return super().box(w, h, z, hexa, r=r, **k)

    def line(self, x0, y0, x1, y1, width, z, hexa, **k):
        with self.near(min(x0, x1) - width, min(y0, y1) - width, max(x0, x1) + width, max(y0, y1) + width):
            return super().line(x0, y0, x1, y1, width, z, hexa, **k)

    def poly(self, points, z, hexa, **k):
        xs, ys = zip(*points)
        with self.near(min(xs), min(ys), max(xs), max(ys)):
            return super().poly(points, z, hexa, **k)

    def snap(self, x):
        """The middle of the art pixel `x` falls in, for marks one pixel wide in a car drawn larger."""
        return x if self.size == 1 else (math.floor(x * self.size / P) + .5) * P / self.size

    def detail(self, hexa, metal=0.0, power=1.0):
        self.details.add(self.mat(hexa, metal, power))

    def loft(self, edge, z, crown, hexa, side=0, inner=None, detail=False, metal=0.0, power=1.0, over=False, light=None):
        """A long part: `edge` is its outline as (x, y) along the car; alone it is mirrored about the middle line, with
        `inner` it lies between the two on one `side`. It bulges by `crown` across its width."""
        ex, ey = zip(*edge)
        xs = [min(ex), max(ex)]
        reach = max(abs(v) for v in ey + (tuple(zip(*inner))[1] if inner else ()))
        with self.near(xs[0], -reach - 1, xs[1], reach + 1):
            if inner is None:
                hi = np.interp(self.x, ex, ey)
                lo, y = -hi, self.y
            else:
                ix, iy = zip(*inner)
                hi, lo, y = np.interp(self.x, ex, ey), np.interp(self.x, ix, iy), self.y * side
            wide = np.maximum(hi - lo, 1e-3)
            t = (y - lo) / wide * 2 - 1
            on = (np.abs(t) <= 1) & (self.x >= ex[0]) & (self.x <= ex[-1])
            height = z + crown * np.sqrt(np.clip(1 - .94 * t * t, 0, 1))
            run = np.minimum(self.x - ex[0], ex[-1] - self.x)
            height -= crown * .8 * np.clip(1 - run / 4.5, 0, 1) ** 2
            hit = on & ((height >= self.H - .01) | over)
            self.H[hit] = height[hit]
            self.M[hit] = self.mat(hexa, metal, power)
            self.S[hit] = -1 if light is None else light
        if detail:
            self.detail(hexa, metal, power)

    def quad(self, a, b, c, d, z, hexa, detail=True, **k):
        """Four corners, in either order."""
        pts = list(dict.fromkeys((a, b, c, d)))
        if sum((q[0] - p[0]) * (q[1] + p[1]) for p, q in zip(pts, pts[1:] + pts[:1])) > 0:
            pts.reverse()
        self.poly(pts, z, hexa, over=True, **k)
        if detail:
            self.detail(hexa, k.get("metal", 0.0), k.get("power", 1.0))

    def stroke(self, x0, y0, x1, y1, width, z, hexa, power=1.5, metal=0.0, detail=True, **k):
        self.line(x0, y0, x1, y1, width, z, hexa, over=True, bevel=k.pop("bevel", .25), power=power, metal=metal, **k)
        if detail:
            self.detail(hexa, metal, power)

    def curve(self, points, width, z, hexa, **k):
        """Strokes along a polyline."""
        for a, b in zip(points, points[1:]):
            self.stroke(*a, *b, width, z, hexa, **k)

    def spot(self, x, y, r, z, hexa, ry=None, metal=0.0, power=1.4, light=None, bevel=None, detail=True):
        with self.near(x - r, y - (ry or r), x + r, y + (ry or r)), self.at(x, y):
            self.disc(r, z, hexa, ry=ry, over=True, metal=metal, power=power, light=light, bevel=bevel or r)
        if detail:
            self.detail(hexa, metal, power)

    def hoop(self, x, y, r, width, z, hexa, ry=None, metal=0.0, power=1.4, detail=True):
        with self.near(x - r - width, y - (ry or r) - width, x + r + width, y + (ry or r) + width), self.at(x, y):
            self.ring(r, width, z, hexa, ry=ry, over=True, metal=metal, power=power, bevel=.3)
        if detail:
            self.detail(hexa, metal, power)

    def slab(self, x, y, w, h, z, hexa, r=0.0, detail=False, metal=0.0, power=1.0, **k):
        with self.near(x - w / 2, y - h / 2, x + w / 2, y + h / 2), self.at(x, y):
            self.box(w, h, z, hexa, r=r, over=True, metal=metal, power=power, **k)
        if detail:
            self.detail(hexa, metal, power)


def drawn(p, size):
    """One finished direction: only the details' pixels, with colour bled under the clear ones."""
    p.H *= size                 # a larger car is higher too: the same slopes, the same light
    img, m = p.pixel()
    img[~np.isin(m, list(p.details))] = 0
    return bleed(img)


def png(a, path):
    Image.fromarray(a, "RGBA").save(path, optimize=True)
