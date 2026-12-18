"""U008: the city's crews and the street's damage, made here from noise and struck tones like U006's and U007's (nothing
recorded, nothing bought): a hydrant knocked off its stand (the crack and the gush) and the jet of water hissing on the
stones as a loop, a street lamp's glass going, a tow truck's chain paid out and its winch grinding, the repair gang's
wrench on a valve; for the burglar a jemmy in a door frame and a drawer pulled out; the cemetery at night (wind in the
trees, crickets) and the chapel (the hush of a stone room, a far organ chord) as loops without seams.

    python Tools/audio/u008_sounds.py      (needs numpy and ffmpeg)
"""
import os, subprocess, sys
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from u006_beds import RATE, rng, noise, band, lay, struck, burst

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Chicago/Resources/Audio")


def env(n, attack, release):
    t = np.arange(n) / RATE
    return np.minimum(1, t / max(attack, 1e-3)) * np.minimum(1, (n / RATE - t) / max(release, 1e-3))


def spray():
    """A jet of water on stone: broad hiss with a splashing flutter; loops."""
    n = RATE * 8
    t = np.arange(n) / RATE
    hiss = noise(n, band(900, 9000, 1.4)) * (.7 + .15 * np.sin(2 * np.pi * t / 2) + .08 * np.sin(2 * np.pi * t * 3.1))
    body = noise(n, band(120, 900)) * .45
    for k in range(120): lay(body, burst(.05 + rng.random() * .08, 300, 2500, 50) * (.15 + rng.random() * .2), rng.random() * 8)
    return hiss * .6 + body


def hydrant():
    """The stand cracks and the water comes all at once."""
    n = int(RATE * 3.2)
    x = np.zeros(n)
    lay(x, struck(.6, ((180, 1, 1), (410, .7, 1.6), (1260, .4, 2.6)), 6) * .8, 0)
    lay(x, burst(.12, 600, 7000, 40) * .9, 0)
    gush = noise(n, band(300, 8000, 1.3)) * np.minimum(1, np.arange(n) / RATE / .12) * np.exp(-np.arange(n) / RATE * .5)
    return x + gush * .6


def glass():
    """A lamp's glass: a crack, then bright pieces falling and tinkling on the stones."""
    n = int(RATE * 1.6)
    x = np.zeros(n)
    lay(x, burst(.08, 2000, 12000, 60), 0)
    lay(x, burst(.25, 400, 3000, 20) * .4, 0)
    for k in range(22):
        f = 2400 + rng.random() * 4200
        lay(x, struck(.25, ((f, 1, 1), (f * 2.3, .5, 1.8)), 18 + rng.random() * 14) * (.12 + rng.random() * .3), .05 + rng.random() ** 1.5 * 1.1)
    return x


def chain():
    """A chain paid out link by link and hooked on."""
    n = int(RATE * 2.2)
    x = np.zeros(n)
    at = 0.0
    while at < 1.7:
        f = 1500 + rng.random() * 1600
        lay(x, struck(.12, ((f, 1, 1), (f * 1.7, .6, 1.5), (f * 2.9, .3, 2.2)), 35) * (.3 + rng.random() * .4), at)
        at += .04 + rng.random() * .07
    lay(x, struck(.5, ((640, 1, 1), (1520, .6, 1.4)), 8) * .9, 1.8)
    return x


def winch():
    """A hand-cranked winch: ratchet clicks and the drum grinding as the chain takes the weight."""
    n = int(RATE * 5)
    t = np.arange(n) / RATE
    grind = noise(n, band(80, 700)) * (.4 + .25 * np.sin(2 * np.pi * t * 1.1) ** 2) * env(n, .3, .6)
    x = grind * .6
    for k in range(int(5 / .11)):
        lay(x, struck(.05, ((2600, 1, 1), (4100, .5, 1.5)), 70) * .35, k * .11 + rng.random() * .01)
    for at in (1.2, 2.6, 4.0): lay(x, struck(.6, ((190, 1, 1), (420, .5, 1.6)), 5) * .35, at)   # the truck's frame groaning
    return x


def wrench():
    """A wrench on a valve: two turns, a knock."""
    n = int(RATE * 1.4)
    x = np.zeros(n)
    for at in (0, .45):
        lay(x, burst(.3, 200, 1800, 8) * env(int(.3 * RATE), .05, .1) * .5, at)
        lay(x, struck(.2, ((900, 1, 1), (2100, .5, 1.6)), 22) * .5, at + .28)
    lay(x, struck(.6, ((520, 1, 1), (1340, .6, 1.4), (2900, .25, 2)), 7) * .8, .95)
    return x


def pry():
    """A jemmy in a door frame: wood straining, then giving with a crack."""
    n = int(RATE * 1.8)
    t = np.arange(n) / RATE
    creak = np.sin(2 * np.pi * np.cumsum(140 + 60 * np.sin(2 * np.pi * t * 3) + 90 * t) / RATE) * noise(n, band(100, 900)) * 2
    x = creak * env(n, .2, .4) * .25
    lay(x, burst(.15, 400, 5000, 30) * .9, 1.25)
    lay(x, struck(.4, ((260, 1, 1), (690, .6, 1.5)), 9) * .6, 1.25)
    return x


def drawer():
    """A drawer pulled out, things in it shifting."""
    n = int(RATE * 1.1)
    x = noise(n, band(150, 2200)) * env(n, .05, .3) * np.exp(-np.arange(n) / RATE * 2) * .4
    for k in range(6): lay(x, struck(.15, ((1800 + rng.random() * 2500, 1, 1),), 30) * .15, .3 + rng.random() * .6)
    lay(x, struck(.3, ((340, 1, 1), (900, .4, 1.5)), 14) * .5, .8)
    return x


def cemetery():
    """Night among the graves: wind through bare trees, crickets near and far; loops."""
    n = RATE * 30
    t = np.arange(n) / RATE
    wind = noise(n, band(80, 900, 1.2)) * (.45 + .3 * np.sin(2 * np.pi * t / 15) ** 2 + .1 * np.sin(2 * np.pi * t / 4.3))
    leaves = noise(n, band(1800, 7000)) * (.08 + .1 * np.sin(2 * np.pi * t / 7.5) ** 4)
    bed = wind * .7 + leaves
    for k in range(3):   # crickets: a chirp of three pulses, repeated, a little out of step with each other
        f, period, gain, offset = 4300 + k * 450, .9 + k * .23, .06 / (k + 1), rng.random()
        at = offset
        while at < 29.5:
            for p in range(3): lay(bed, struck(.03, ((f, 1, 1),), 60) * gain, at + p * .045)
            at += period
    return bed


def chapel():
    """A stone chapel: the hush of the room, the street far off through the walls, an organ chord held low; loops."""
    n = RATE * 30
    t = np.arange(n) / RATE
    room = noise(n, band(40, 400)) * .25 + noise(n, band(400, 2500)) * .04
    swell = .5 + .5 * np.sin(2 * np.pi * t / 30 - np.pi / 2)
    organ = sum(a * np.sin(2 * np.pi * f * t) * (1 + .002 * np.sin(2 * np.pi * 5 * t)) for f, a in ((65.4, .3), (130.8, .22), (164.8, .12), (196.0, .14), (261.6, .06)))
    bed = room + organ * swell * .5
    return bed


def write(folder, name, x):
    os.makedirs(os.path.join(ROOT, folder), exist_ok=True)
    x = (x / np.abs(x).max() * .8 * 32767).astype(np.int16)
    path = os.path.join(ROOT, folder, name + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", path], input=x.tobytes(), check=True)
    print(folder + "/" + name, round(len(x) / RATE, 2), "s")


def main():
    for name, make in (("spray", spray), ("hydrant", hydrant), ("glass", glass), ("chain", chain), ("winch", winch), ("wrench", wrench)):
        write("works", name, make())
    for name, make in (("pry", pry), ("drawer", drawer)):
        write("crime", name, make())
    for name, make in (("cemetery", cemetery), ("chapel", chapel)):
        write("ambience", name, make())


if __name__ == "__main__": main()
