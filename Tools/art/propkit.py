"""Pixel-art props from simple shapes (ported from ChicagoVisualLab's Tools/art/propkit.py, its pixel treatment only).

A Prop is drawn from simple shapes into a height field with a material for every sample, then finished as pixel art:
five-step ramps per material, one-pixel shadows, a tinted dark outline, a hard ground shadow, no anti-aliasing.
The light is the figures': from the upper left of the screen. Sizes are map pixels, x right and y down, the origin in the
middle of the picture. One art pixel is ART map pixels.
"""
import colorsys
import contextlib
import math

import numpy as np
from PIL import Image

ART = 600 / 540            # map pixels to an art pixel
OVER = 6                   # samples to an art pixel
RES = OVER / ART           # samples to a map pixel
KEY = np.array([-0.55, -0.835, 1.35]) / math.sqrt(0.55 ** 2 + 0.835 ** 2 + 1.35 ** 2)


# ------------------------------------------------------------------ colour (from the lab's paint_people.py)

def rgb_of(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def ramp(hexa, metal=0.0):
    """Five steps from shadow to light. Shadows lean to blue and gain colour, lights lean to amber."""
    h, s, v = colorsys.rgb_to_hsv(*rgb_of(hexa))
    v = max(v, 0.13)                                   # black still needs room for a shadow
    steps = []
    for k in ((0.44, 0.56, 0.82, 1.0, 1.2) if metal < 0.5 else (0.40, 0.60, 0.90, 1.25, 1.6)):
        cold, warm = max(0.0, 1 - k) * 0.42, max(0.0, k - 1) * 0.5
        r, g, b = colorsys.hsv_to_rgb(h, min(1, s * (1.0 + cold * 0.35)), min(1, v * k + (0.02 if k < 1 else 0.03)))
        r, g, b = r * (1 - cold * 0.55), g * (1 - cold * 0.28), b * (1 - cold * 0.05) + cold * 0.05
        r, g = r + warm * 0.10, g + warm * 0.06
        steps.append([min(1, x) * 255 for x in (r, g, b)])
    return np.array(steps, np.float32)


def shift(a, dx, dy, fill=0):
    out = np.full_like(a, fill)
    h, w = a.shape
    if abs(dx) >= w or abs(dy) >= h:
        return out
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


def vote(number, light, height, weights):
    """Blocks of OVER x OVER samples to one art pixel: the winning material, its mean light, the mean height."""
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


# ------------------------------------------------------------------ the prop

class Prop:
    def __init__(self, aw, ah, seed=1, scale=1.0):
        """aw x ah art pixels; the shapes are drawn in map pixels about the middle, `scale` times their size."""
        self.aw, self.ah = int(aw), int(ah)
        self.w, self.h = self.aw * ART, self.ah * ART
        sw, sh = self.aw * OVER, self.ah * OVER
        self.X, self.Y = np.meshgrid((np.arange(sw) + 0.5) / RES - self.w / 2, (np.arange(sh) + 0.5) / RES - self.h / 2)
        self.H = np.zeros((sh, sw), np.float32)
        self.M = np.zeros((sh, sw), np.int32)
        self.S = np.full((sh, sw), -1, np.float32)      # a fixed light, where a shape asks for one
        self.mats, self.info = {}, {}
        self.scale = scale
        self.x, self.y = self.X / scale, self.Y / scale
        self.rng = np.random.default_rng(seed)

    def bead(self, x, y, z, hexa, n=2, **k):
        """A small round thing as a clean n x n block of art pixels, on the grid nearest (x, y). Top-level coordinates only."""
        s = self.scale
        off = 0.0 if n % 2 == 0 else 0.5
        gx = (math.floor((x * s + self.w / 2) / ART + 0.5 - off) + off) * ART - self.w / 2
        gy = (math.floor((y * s + self.h / 2) / ART + 0.5 - off) + off) * ART - self.h / 2
        with self.at(gx / s, gy / s):
            r = n * ART / s / 2 * 0.98
            return self.box(2 * r, 2 * r, z, hexa, r=r * (0.35 if n > 2 else 0.0), over=True, bevel=k.pop("bevel", r * 0.8), **k)

    def mat(self, hexa, metal=0.0, power=1.0):
        key = (hexa, metal, power)
        if key not in self.mats:
            self.mats[key] = n = len(self.mats) + 1
            self.info[n] = key
        return self.mats[key]

    @contextlib.contextmanager
    def at(self, x=0, y=0, turn=0, s=1.0):
        """Draws the shapes inside moved, turned (degrees, clockwise on screen) and `s` times their size."""
        was = self.x, self.y
        a = math.radians(turn)
        dx, dy = self.x - x, self.y - y
        self.x, self.y = (dx * math.cos(a) + dy * math.sin(a)) / s, (-dx * math.sin(a) + dy * math.cos(a)) / s
        yield self
        self.x, self.y = was

    # ---------------------------------------------------------------- shapes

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

    def arch(self, w, h, z, hexa, **k):
        """A slab's face: w wide, h tall, its foot at y 0, round at the top."""
        r = w / 2
        top = np.hypot(self.x, np.minimum(self.y + h - r, 0)) - r
        return self.put(np.maximum(top, self.y), z, hexa, **k)

    # ---------------------------------------------------------------- light

    def light(self):
        gy, gx = np.gradient(self.H, 1 / RES)
        gx, gy = np.clip(gx, -2.5, 2.5), np.clip(gy, -2.5, 2.5)
        s = (-gx * KEY[0] - gy * KEY[1] + KEY[2]) / np.sqrt(gx * gx + gy * gy + 1)
        return np.where(self.S >= 0, self.S, s)

    def shadow(self, reach=14, rise=1.9):
        """Where something nearer the light stands in its way (the ground's own shadow included)."""
        dark = np.zeros(self.H.shape, bool)
        ux, uy = 0.55, 0.835
        for k in range(1, int(reach * RES), 2):
            dx, dy = round(ux * k), round(uy * k)
            moved = shift(self.H, dx, dy)
            dark |= moved - k / RES * rise > self.H + 0.8
        return dark

    # ---------------------------------------------------------------- the finish

    def pixel(self, ground=True, outline=True):
        m, l, z = vote(self.M, self.light(), self.H, {n: k[2] for n, k in self.info.items()})
        shade = self.shadow().reshape(self.ah, OVER, self.aw, OVER).mean((1, 3)) > 0.5
        on = m > 0
        self.solid = on
        step = np.digitize(l, (0.42, 0.66, 0.93)) + 1
        step = np.where(on & shade, np.maximum(step - 2, 1), step)
        out = np.zeros((self.ah, self.aw, 4), np.uint8)
        if ground:
            out[~on & shade] = (8, 8, 20, 105)
        ramps = {n: ramp(k[0], k[1]) for n, k in self.info.items()}
        if outline:
            done = np.zeros(on.shape, bool)
            for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1)):
                near = shift(m, dx, dy)
                edge = ~on & (near > 0) & ~done
                for n, table in ramps.items():
                    hit = edge & (near == n)
                    if hit.any():
                        out[hit] = (*(table[0] * 0.42 + np.array([9, 9, 17])).astype(int), 255)
                done |= edge
        for n, table in ramps.items():
            hit = on & (m == n)
            if hit.any():
                out[hit, :3] = table[np.clip(step[hit], 0, 4)].clip(0, 255)
                out[hit, 3] = 255
        return Image.fromarray(out, "RGBA")


def bleed(img):
    """Colour under the clear pixels, so smooth filtering at a pixel's edge never pulls in black."""
    a = np.asarray(img).copy()
    known = a[..., 3] > 0
    for _ in range(2):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            near = shift(known.astype(int), dx, dy) > 0
            take = near & ~known
            for c in range(3):
                a[..., c] = np.where(take, shift(a[..., c], dx, dy), a[..., c])
            known = known | take
    return Image.fromarray(a, "RGBA")
