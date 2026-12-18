"""U007: the sounds under the streets, made here from noise and struck tones like U006's (nothing recorded, nothing bought):
a brick sewer (water running in its channel, drips into it, the hollow of the vault), a tunnel (ventilation, a low hum
from the third rail's feeders, now and then a far-off clank), and a subway platform (the same tunnel's hum, a fan, and the
station's tiled echo of a crowd too far away to make out). Loops without seams.

    python Tools/audio/u007_beds.py      (needs numpy and ffmpeg)
"""
import os, subprocess, sys
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from u006_beds import RATE, OUT, rng, noise, band, lay, struck, burst


def echo(x, delays=((.061, .45), (.117, .3), (.193, .2), (.29, .12))):
    """A vault's echo: what is said comes back off the brick, wrapping round the loop's end."""
    y = x.copy()
    for d, g in delays: y += np.roll(x, int(d * RATE)) * g
    return y


def drip(pitch):
    t = np.arange(int(.35 * RATE)) / RATE
    f = pitch * (1 + 1.4 * np.exp(-t * 60))   # a drop's chirp: it falls in pitch as the bubble rings
    return np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * 26) * (1 - np.exp(-t * 3000))


def sewer():
    n = RATE * 24
    t = np.arange(n) / RATE
    water = noise(n, band(180, 2400)) * (.55 + .2 * np.sin(2 * np.pi * t / 6) + .1 * np.sin(2 * np.pi * t / 2.4))
    rumble = noise(n, band(25, 90)) * .5
    bed = water * .5 + rumble
    for k in range(26):
        lay(bed, drip(900 + rng.random() * 1400), rng.random() * 24, .25 + rng.random() * .35)
    bed = echo(bed)
    return bed


def tunnel():
    n = RATE * 30
    t = np.arange(n) / RATE
    air = noise(n, band(60, 700)) * (.6 + .25 * np.sin(2 * np.pi * t / 10))
    hum = sum(a * np.sin(2 * np.pi * f * t) for f, a in ((60, .22), (120, .12), (180, .05)))   # 60 cycles, from the feeders
    bed = air * .6 + hum
    for at in (7.3, 21.8):
        lay(bed, struck(1.6, ((310, 1, 1), (523, .6, 1.4), (1170, .3, 2.2)), 4.5) * .18, at)
        lay(bed, burst(.18, 300, 3000, 30) * .2, at + .02)
    return echo(bed, ((.21, .35), (.47, .22), (.83, .12)))


def station():
    n = RATE * 30
    t = np.arange(n) / RATE
    fan = noise(n, band(90, 900)) * .35 + sum(a * np.sin(2 * np.pi * f * t) for f, a in ((60, .15), (120, .07)))
    # a crowd too far down the tiles to make out: voice-band noise, swelling and falling
    crowd = noise(n, band(250, 1800, 3)) * (.35 + .25 * np.sin(2 * np.pi * t / 7.5) ** 2)
    bed = fan + crowd * .5
    for k in range(10):   # heels on tile
        at = rng.random() * 30
        for s in range(6): lay(bed, burst(.05, 1500, 7000, 90) * .18, at + s * .42)
    return echo(bed, ((.09, .4), (.17, .3), (.31, .2), (.55, .12)))


def main():
    for name, make in (("sewer", sewer), ("tunnel", tunnel), ("station", station)):
        x = make()
        x = (x / np.abs(x).max() * .8 * 32767).astype(np.int16)
        path = os.path.join(OUT, name + ".ogg")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", path], input=x.tobytes(), check=True)
        print(name, len(x) / RATE, "s")


if __name__ == "__main__": main()
