"""U010.5: what the cars were missing, made here from noise and struck tones like U006's to U009's (nothing recorded, nothing
bought): a starter turning over and the engine catching, the rough running of one that has been hit, tyres on dry stones and
on wet ones, brakes, a gear going in, metal being bent (three light knocks and three heavy ones, so no two in a row are the
same), bodywork dragged along a wall, and a car done for. And the telephones: the receiver, a nickel, the bell.

    python Tools/audio/u0105_cars.py      (needs numpy and ffmpeg)
"""
import os, subprocess, sys, wave
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from u006_beds import RATE, rng, noise, band, lay, struck, burst

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Chicago/Resources/Audio")


def put(x, sound, at, gain=1.0):
    i = int(at * RATE); k = min(len(sound), len(x) - i)
    if k > 0: x[i:i + k] += sound[:k] * gain


def panel(f, seconds, decay):
    """A sheet of body steel: many partials close together, out of tune with each other, the high ones soon gone."""
    t = np.arange(int(seconds * RATE)) / RATE
    x = np.zeros_like(t)
    for k in range(16):
        g = f * (1 + k * .61 + rng.random() * .5)
        x += np.sin(2 * np.pi * g * t * (1 - .03 * np.minimum(1, t * 4)) + rng.random() * 6) * np.exp(-t * decay * (1 + k * .35)) / (1 + k * .45)
    return x * (1 - np.exp(-t * 2500))


def shards(x, at, n, gain):
    for _ in range(n):
        f = 2300 + rng.random() * 4800
        put(x, struck(.2, ((f, 1, 1), (f * 2.2, .5, 1.7)), 20 + rng.random() * 16), at + rng.random() ** 1.6 * .8, gain * (.3 + .7 * rng.random()))


def knock(k):
    x = np.zeros(int(.55 * RATE))
    put(x, burst(.1, 70, 420, 34), 0, 1)
    put(x, panel(150 + 45 * k, .45, 13), .003, .34)
    put(x, burst(.05, 900, 5200, 70), 0, .5)
    put(x, panel(420 + 70 * k, .2, 26), .05 + .02 * k, .14)
    return x


def crash(k):
    x = np.zeros(int(1.7 * RATE))
    put(x, burst(.3, 30, 170, 13), 0, 1.5)
    put(x, burst(.16, 300, 6500, 24), 0, .9)
    put(x, panel(92 + 17 * k, 1.1, 6.5), .004, .55)
    # it goes on folding for a moment after it has hit
    at = .05
    for i in range(7 + k * 2):
        put(x, panel(190 + rng.random() * 420, .3, 19), at, .3 * (.5 + rng.random()) * np.exp(-at * 2.4))
        put(x, burst(.05, 500, 4200, 70), at, .3 * np.exp(-at * 3))
        at += .02 + rng.random() * .075
    shards(x, .06, 15 + 5 * k, .16)
    return x


def wreck():
    x = np.zeros(int(3.0 * RATE))
    put(x, burst(1.1, 22, 110, 3.6), 0, 2.2)
    put(x, burst(.5, 120, 2600, 8), 0, 1)
    put(x, crash(2), .02, .8); put(x, crash(0), .2, .45)
    put(x, burst(1.8, 200, 1500, 2.4), .12, .35)
    for at, f in ((.75, 330), (1.02, 500), (1.2, 410), (1.5, 620), (1.62, 560)): put(x, panel(f, .35, 15), at + rng.random() * .05, .2)       # pieces coming down
    shards(x, .3, 22, .12)
    return x


def starter():
    """The starter motor winding against the engine, five turns, and it catches."""
    x = np.zeros(int(1.5 * RATE)); t = np.arange(int(.95 * RATE)) / RATE
    turn = .5 + .5 * np.sin(2 * np.pi * 6.2 * t) ** 2
    whirr = sum(np.sin(2 * np.pi * np.cumsum(f * (.82 + .2 * turn)) / RATE) * a for f, a in ((176, .5), (352, .3), (705, .22), (1410, .1)))
    put(x, (whirr * .5 + noise(len(t), band(300, 2400)) * .3 * turn) * np.minimum(1, t / .04) * np.clip((.95 - t) / .05, 0, 1), 0, .5)
    for k in range(6): put(x, burst(.09, 40, 260, 34), .05 + k * .16, .55)
    for k in range(11): put(x, burst(.07, 45, 420, 38), .93 + k * .05 * (1 - k * .018), .85 - k * .03)
    return x


def rough():
    """Two seconds that go round: a cylinder that does not fire, a tappet knocking, something loose."""
    n = RATE * 2; x = np.zeros(n); fires = 32
    for k in range(fires):
        if k % 8 in (3, 6): lay(x, burst(.03, 1200, 5200, 120), k * 2 / fires, .24); continue
        lay(x, burst(.06, 45, 300, 42), k * 2 / fires + rng.random() * .006, .6 + .3 * rng.random())
        if k % 2: lay(x, struck(.05, ((1240, 1, 1), (2210, .6, 1.4), (3370, .3, 1.8)), 85), k * 2 / fires + .02, .16)
    for at in (.31, .92, 1.37, 1.81): lay(x, panel(520, .1, 44), at, .1)
    return x + noise(n, band(500, 3000)) * .05


def roll(wet):
    n = RATE * 3; t = np.arange(n) / RATE
    if not wet:
        x = noise(n, band(90, 1100, 1.3)) * .7 + noise(n, band(1500, 5000)) * .06
        for k in range(30): lay(x, burst(.03, 80, 600, 70), k * .1, .16 + .08 * rng.random())       # the setts going by under it
        return x
    return noise(n, band(1400, 9000, 1.2)) * (.5 + .08 * np.sin(2 * np.pi * t * 5 / 3)) + noise(n, band(120, 800)) * .3


def brakes():
    n = int(1.0 * RATE); t = np.arange(n) / RATE
    f = 1180 + 60 * np.sin(2 * np.pi * 7 * t) - 190 * t
    tone = sum(np.sin(k * 2 * np.pi * np.cumsum(f) / RATE) * a for k, a in ((1, .5), (2, .28), (3, .14), (5, .06)))
    return (tone * (.6 + .4 * np.sin(2 * np.pi * 31 * t)) * .4 + noise(n, band(700, 4200)) * .5) * np.minimum(1, t / .12) * np.clip((1 - t) / .35, 0, 1)


def gear():
    x = np.zeros(int(.22 * RATE))
    put(x, burst(.04, 160, 1200, 90), 0, .8); put(x, struck(.12, ((410, 1, 1), (870, .5, 1.4), (1660, .25, 2)), 44), .035, .5); put(x, burst(.05, 60, 300, 60), .04, .8)
    return x


def scrape():
    n = RATE * 2; t = np.arange(n) / RATE
    x = noise(n, band(700, 5200, 1.3)) * (.55 + .2 * np.sin(2 * np.pi * 8 * t) + .15 * np.sin(2 * np.pi * 13 * t))
    for f in (830, 1370, 2240, 3110): x += np.sin(2 * np.pi * round(f * 2) / 2 * t + 2.4 * np.sin(2 * np.pi * 11 * t)) * .07
    for k in range(24): lay(x, panel(300 + rng.random() * 500, .08, 50), rng.random() * 2, .12)
    return x


def lift():
    x = np.zeros(int(.8 * RATE))
    put(x, burst(.03, 700, 4500, 110), 0, .7); put(x, struck(.2, ((1900, 1, 1), (3100, .5, 1.5)), 24), .02, .14)
    t = np.arange(int(.6 * RATE)) / RATE                                # the line: a low hum and somebody else's crackle
    put(x, (np.sin(2 * np.pi * 133 * t) * .5 + np.sin(2 * np.pi * 400 * t) * .2) * np.minimum(1, t / .05) * np.clip((.6 - t) / .2, 0, 1), .18, .2)
    for _ in range(9): put(x, burst(.01, 1500, 6000, 260), .2 + rng.random() * .5, .2)
    return x


def coin():
    x = np.zeros(int(1.1 * RATE))
    for at, g in ((0, .6), (.11, .4), (.17, .3)): put(x, struck(.2, ((4100, 1, 1), (6600, .6, 1.4)), 26), at, g * .5)
    put(x, struck(.9, ((1480, 1, 1), (2960, .45, 1.5), (4330, .25, 2.1)), 4.2), .24, .6)                 # a nickel: the gong, once
    return x


def ring():
    x = np.zeros(int(2.0 * RATE))
    for k in range(26):
        put(x, struck(.5, ((1180 if k % 2 else 1420, 1, 1), (2890, .5, 1.6), (4650, .3, 2.4)), 9), k * .05, .35)
    return x


SOUNDS = {
    "vehicles/starter.ogg": starter, "vehicles/engine_rough.wav": rough, "vehicles/roll.wav": lambda: roll(False), "vehicles/roll_wet.wav": lambda: roll(True),
    "vehicles/brakes.ogg": brakes, "vehicles/gear.ogg": gear, "vehicles/scrape.wav": scrape, "vehicles/wreck.ogg": wreck,
    **{f"vehicles/knock_{k + 1}.ogg": (lambda k=k: knock(k)) for k in range(3)}, **{f"vehicles/crash_{k + 1}.ogg": (lambda k=k: crash(k)) for k in range(3)},
    "phone/lift.ogg": lift, "phone/coin.ogg": coin, "phone/ring.ogg": ring,
}


def main():
    for name, make in SOUNDS.items():
        x = make()
        x = (x / np.abs(x).max() * .84 * 32767).astype(np.int16)
        path = os.path.join(ROOT, name)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        if name.endswith(".wav"):
            with wave.open(path, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(x.tobytes())
        else: subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", path], input=x.tobytes(), check=True)
        r = x / 32767.0
        print(name, f"{len(x) / RATE:.2f} s", "rms %.1f dB" % (20 * np.log10(np.sqrt((r ** 2).mean()))))


if __name__ == "__main__": main()
