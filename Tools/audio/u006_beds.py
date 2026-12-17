"""U006: the sounds of three floors, made here from noise and struck tones (nothing recorded, nothing borrowed): the Evening
Ledger's rotary press, its newsroom, and a boiler cellar. Each is a loop without a seam: everything wraps round its end.

    python Tools/audio/u006_beds.py      (needs numpy and ffmpeg)
"""
import os, subprocess
import numpy as np

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Chicago/Resources/Audio/ambience")
rng = np.random.default_rng(1932)


def noise(n, shape):
    """Noise whose spectrum is shape(frequency); it is periodic over n samples, so it loops."""
    f = np.fft.rfftfreq(n, 1 / RATE)
    x = np.fft.irfft(shape(f) * np.exp(2j * np.pi * rng.random(len(f))), n)
    return x / np.abs(x).max()


def band(lo, hi, steep=2.0):
    return lambda f: 1 / (1 + (lo / np.maximum(f, 1e-3)) ** (2 * steep)) / (1 + (f / hi) ** (2 * steep))


def lay(bed, sound, at, gain=1.0):
    """Adds a sound at a time; what runs past the end comes in at the beginning."""
    i = (int(at * RATE) + np.arange(len(sound))) % len(bed)
    np.add.at(bed, i, sound * gain)


def struck(seconds, partials, decay):
    t = np.arange(int(seconds * RATE)) / RATE
    return (1 - np.exp(-t * 900)) * sum(a * np.sin(2 * np.pi * f * t + rng.random() * 6.28) * np.exp(-t * d * decay) for f, a, d in partials)


def burst(seconds, lo, hi, decay):
    n = int(seconds * RATE)
    return noise(max(n, 512), band(lo, hi))[:n] * np.exp(-np.arange(n) / RATE * decay)


def press():
    seconds, beat = 9.0, 5.0                       # five turns of the cylinder a second
    n = int(seconds * RATE); t = np.arange(n) / RATE
    turn = .5 + .5 * np.cos(2 * np.pi * beat * t)
    bed = noise(n, band(28, 95)) * .55 + np.sin(2 * np.pi * 50 * t) * .05
    bed += noise(n, band(1800, 6500, 1.2)) * (.10 + .10 * turn ** 3)      # the web of paper running
    bed += noise(n, band(300, 900)) * (.10 + .12 * np.roll(turn, RATE // 20) ** 4)
    for k in range(int(seconds * beat)):
        at = k / beat
        lay(bed, struck(.16, [(62, 1, 1), (118, .5, 1.4), (233, .2, 2)], 26), at, .42 + .05 * rng.random())
        lay(bed, burst(.03, 900, 4200, 160), at + .1, .16 + .05 * rng.random())              # the folder's blade
        if k % 5 == 0: lay(bed, struck(.12, [(940, 1, 1), (1570, .5, 1.3), (2310, .3, 1.6)], 45), at + .05, .05)
    return bed


def typing():
    seconds = 26.0
    bed = noise(int(seconds * RATE), band(180, 900)) * .012
    for typist in range(5):
        near, speed, t = [.5, .34, .26, .2, .15][typist], 6.5 + 3 * rng.random(), rng.random() * 3
        tone = 1500 + 900 * rng.random()
        while t < seconds - 1.5:
            for _ in range(int(rng.integers(18, 46))):                       # a line
                hit = burst(.022, 1100, 6500, 240) + .5 * struck(.022, [(tone, 1, 1), (tone * 1.7, .5, 1)], 190)
                lay(bed, hit, t, near * (.55 + .45 * rng.random()))
                lay(bed, burst(.014, 250, 900, 260), t + .004, near * .5)
                t += (1 / speed) * (.6 + .8 * rng.random()) * (1 if rng.random() > .14 else 2.2)
                if t > seconds - 1.5: break
            else:
                if rng.random() < .7: lay(bed, struck(1.1, [(2637, 1, 1), (5310, .35, 1.8)], 4.5), t, near * .13)   # the bell
                slide = burst(.26, 700, 3800, 5) * np.linspace(.4, 1, int(.26 * RATE))
                lay(bed, slide, t + .3, near * .22); lay(bed, burst(.04, 300, 2200, 110), t + .56, near * .8)
                t += .9 + rng.random() * (.8 if rng.random() > .3 else 4)
    return bed


def boiler():
    seconds = 18.0
    n = int(seconds * RATE); t = np.arange(n) / RATE
    breath = 1 + .25 * np.sin(2 * np.pi * t * 3 / seconds) + .12 * np.sin(2 * np.pi * t * 7 / seconds)
    bed = noise(n, band(32, 150)) * .6 * breath + noise(n, band(2600, 9000, 1.0)) * .035 * breath
    for _ in range(95):                                                       # the fire
        lay(bed, burst(.012 + .02 * rng.random(), 500, 3500, 190), rng.random() * seconds, .05 + .12 * rng.random() ** 2)
    for at in (2.2, 2.75, 8.9, 13.1, 13.5, 13.95):                            # the pipes knock
        f = 330 + 60 * rng.random()
        lay(bed, struck(.5, [(f, 1, 1), (f * 2.76, .5, 1.6), (f * 5.4, .2, 2.4)], 13), at, .12 + .05 * rng.random())
    return bed


def main():
    for name, make, peak in (("press", press, .3), ("typing", typing, .7), ("boiler", boiler, .28)):
        x = make()
        x = np.tanh(x / np.abs(x).max() * 1.6)
        x = (x / np.abs(x).max() * peak * 32767).astype("<i2")
        path = os.path.join(OUT, name + ".ogg")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "4", path], input=x.tobytes(), check=True)
        seam = abs(int(x[0]) - int(x[-1])) / 32767
        print(f"{name}: {len(x) / RATE:.1f} s, {os.path.getsize(path) // 1024} KB, rms {np.sqrt(np.mean((x / 32767) ** 2)):.3f}, step at the seam {seam:.3f}")


if __name__ == "__main__": main()
