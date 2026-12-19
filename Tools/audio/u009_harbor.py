"""U009: the harbor, made here from noise and struck tones like U006's to U008's (nothing recorded, nothing bought): a ship's
steam horn, a cargo winch, a bell buoy; two beds without seams: the working dock by day (engines idling, steam, chain and
wood on stone) and the shed or low bar at night (a big room's hush; a murmur under a tin ceiling).

    python Tools/audio/u009_harbor.py      (needs numpy and ffmpeg)
"""
import os, sys
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from u006_beds import RATE, rng, noise, band, lay, struck, burst
from u008_sounds import env, write


def ship_horn():
    """Two chimes of steam, low, with the breath before the note."""
    n = int(RATE * 4.6)
    t = np.arange(n) / RATE
    note = sum(a * np.sin(2 * np.pi * f * t + 1.2 * np.sin(2 * np.pi * f * t)) for f, a in ((87.3, 1), (110, .7), (174.6, .25)))
    breath = noise(n, band(200, 3000)) * .18
    return (note * .4 + breath) * env(n, .35, 1.3)


def winch():
    """Steam donkey: a chuffing engine winding a drum, pawl clicking."""
    n = int(RATE * 3.4)
    x = noise(n, band(60, 500)) * .12
    for k in range(17): lay(x, burst(.12, 250, 2600, 22) * .5, k * .19)
    for k in range(48): lay(x, struck(.05, ((820, 1, 1), (2100, .4, 2)), 60) * .16, .1 + k * .066)
    return x * env(n, .1, .5)


def buoy_bell():
    n = int(RATE * 5)
    x = np.zeros(n)
    for at, g in ((.05, .8), (1.15, .45), (2.6, .6)): lay(x, struck(2.2, ((622, 1, 1), (1244 * 1.19, .4, 1.5), (1870, .3, 2.2)), 1.8) * g, at)
    return x


def dock():
    n = RATE * 24
    t = np.arange(n) / RATE
    bed = noise(n, band(40, 260)) * (.35 + .06 * np.sin(2 * np.pi * t / 8)) + noise(n, band(900, 5000)) * (.03 + .05 * np.sin(np.pi * t / 12) ** 8)
    for k in range(11): lay(bed, struck(.35, ((300 + rng.random() * 500, 1, 1), (1500 + rng.random() * 900, .4, 2)), 14) * (.05 + rng.random() * .1), rng.random() * 23)
    for k in range(9): lay(bed, burst(.1, 90, 700, 35) * (.1 + rng.random() * .2), rng.random() * 23)
    return bed


def warehouse():
    n = RATE * 24
    t = np.arange(n) / RATE
    bed = noise(n, band(35, 220)) * .4 + noise(n, band(500, 2200)) * (.03 + .02 * np.sin(2 * np.pi * t / 12))
    for k in range(6): lay(bed, struck(.5, ((140 + rng.random() * 120, 1, 1), (420, .3, 2)), 9) * (.06 + rng.random() * .06), rng.random() * 23)
    return bed


if __name__ == "__main__":
    for name, make in (("ship_horn", ship_horn), ("winch", winch), ("buoy_bell", buoy_bell)): write("harbor", name, make())
    for name, make in (("dock", dock), ("warehouse", warehouse)): write("ambience", name, make())
