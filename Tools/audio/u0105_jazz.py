"""U010.5: what the four hidden rooms' bands play. Original tunes, written here: the changes, the heads and the way each
player improvises are this file's own, and every sound in them is made from sine waves and noise (nothing recorded,
nothing sampled, nothing bought). Each is several choruses long and loops without a seam.

    python Tools/audio/u0105_jazz.py [name ...]      (needs numpy and ffmpeg)
"""
import os, subprocess, sys
import numpy as np

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Chicago/Resources/Audio/music")
NOTES = {n: i for i, n in enumerate("C Db D Eb E F Gb G Ab A Bb B".split())}
KINDS = {"": (0, 4, 7, 9), "7": (0, 4, 7, 10), "m": (0, 3, 7, 10), "dim": (0, 3, 6, 9), "maj": (0, 4, 7, 11), "9": (0, 4, 10, 14)}


def chord(s):
    root = s[:2] if len(s) > 1 and s[1] == "b" else s[:1]
    return NOTES[root], KINDS[s[len(root):]]


def hz(m): return 440.0 * 2 ** ((m - 69) / 12)


class Tune:
    def __init__(self, bpm, bars, swing, seed):
        self.beat = 60 / bpm
        self.n = int(round(bars * 4 * self.beat * RATE))
        self.swing, self.rng = swing, np.random.default_rng(seed)
        self.bus = {}

    def at(self, bar, beat):
        """Where a beat falls; the offbeat eighth comes late, as it is played."""
        whole, part = divmod(beat, 1)
        if abs(part - .5) < .01: part = self.swing
        return (bar * 4 + whole + part) * self.beat

    def lay(self, bus, sound, when, gain):
        y = self.bus.setdefault(bus, np.zeros(self.n))
        i = int(when * RATE) % self.n
        k = min(len(sound), self.n - i)
        y[i:i + k] += sound[:k] * gain
        if k < len(sound): y[:len(sound) - k] += sound[k:][:self.n] * gain      # over the end and in again at the beginning

    def hum(self, t): return (1 + .004 * self.rng.standard_normal()) * t

    # ------------------------------------------------------------ the players

    def piano(self, m, when, length, vel):
        f, d = hz(m), min(2.6, length + .5)
        t = np.arange(int(d * RATE)) / RATE
        x = np.zeros_like(t)
        for k in range(1, 9):
            g = f * k * np.sqrt(1 + 4e-4 * k * k)
            if g > 9000: break
            x += np.sin(2 * np.pi * g * t + k) * np.exp(-t * (1.1 + .55 * k + f / 500)) / k ** (1.35 - .35 * vel) * (.55 if k == 7 else 1)
        x *= 1 - np.exp(-t * 700)
        x[:400] += self.rng.standard_normal(400) * np.linspace(.12, 0, 400) * vel
        rel = np.clip((length + .12 - t) / .12, 0, 1)
        self.lay("piano", x * rel, when + self.rng.normal(0, .004), vel * .3)

    def bass(self, m, when, length, vel=1.0):
        f, d = hz(m), min(1.6, length * 1.05)
        t = np.arange(int(d * RATE)) / RATE
        x = sum(np.sin(2 * np.pi * f * k * t) * a * np.exp(-t * q) for k, a, q in ((1, 1, 2.2), (2, .62, 3.2), (3, .3, 5), (4, .16, 7.5), (5, .08, 10)))
        x *= (1 - np.exp(-t * 260)) * np.clip((d - t) / .05, 0, 1)
        x[:900] += self.rng.standard_normal(900) * np.linspace(.1, 0, 900)
        self.lay("bass", x, when + self.rng.normal(0, .004), .46 * vel)

    def blown(self, bus, m, when, length, vel, odd, bright, breath, vib, scoop=.5, gain=.3):
        """A wind instrument: a steady row of harmonics that brightens as it is blown harder, a scoop into the note, vibrato as it is held."""
        n = int((length + .06) * RATE)
        t = np.arange(n) / RATE
        bend = -scoop * np.exp(-t * 28) + vib * np.clip((t - .16) * 4, 0, 1) * np.sin(2 * np.pi * 5.4 * t + self.rng.random() * 6)
        phase = 2 * np.pi * np.cumsum(hz(m) * 2 ** (bend / 12)) / RATE
        env = np.minimum(1, t / .028) * np.clip((length + .05 - t) / .06, 0, 1) * (.8 + .2 * np.exp(-t * 5))
        x = np.zeros(n)
        for k in range(1, 15):
            if hz(m) * k > 10000: break
            a = k ** (-bright) * (1 if not odd or k % 2 else .12)
            x += np.sin(k * phase) * a * env ** (1 + .22 * k * (1.3 - vel))
        hiss = np.convolve(self.rng.standard_normal(n), np.ones(5) / 5, "same")
        self.lay(bus, (x / 1.6 + hiss * breath * env), when + self.rng.normal(0, .006), vel * gain)

    def horn(self, who, m, when, length, vel):
        if who == "clarinet": self.blown("clarinet", m + 12, when, length, vel, True, 1.15, .016, .1, gain=.27)
        elif who == "trumpet": self.blown("trumpet", m + 10, when, length, vel, False, .95 - .25 * vel, .012, .2, gain=.17)
        else: self.blown("sax", m, when, length, vel, False, 1.05, .05, .22, .8, gain=.25)

    def ride(self, when, vel, short=False):
        n = int((.09 if short else .42) * RATE)
        t = np.arange(n) / RATE
        x = self.rng.standard_normal(n)
        x = np.diff(x, prepend=0) * .5 + sum(np.sin(2 * np.pi * f * t) for f in (3170, 4410, 5230, 6890)) * .12
        self.lay("drums", x * np.exp(-t * (44 if short else 11)), when, vel * .075)

    def brush(self, when, length, vel):
        n = int(length * RATE)
        x = np.convolve(self.rng.standard_normal(n), [.25, .5, .25], "same")
        self.lay("drums", x * np.sin(np.linspace(0, np.pi, n)) ** 1.5, when, vel * .07)

    def snare(self, when, vel):
        n = int(.16 * RATE); t = np.arange(n) / RATE
        self.lay("drums", self.rng.standard_normal(n) * np.exp(-t * 34) * .6 + np.sin(2 * np.pi * 190 * t) * np.exp(-t * 40), when, vel * .16)

    def kick(self, when, vel):
        n = int(.2 * RATE); t = np.arange(n) / RATE
        self.lay("drums", np.sin(2 * np.pi * (52 * t + 1.6 * (1 - np.exp(-t * 34)))) * np.exp(-t * 18), when, vel * .34)

    # ------------------------------------------------------------ how they play

    def rhythm(self, changes, bars, stride=False, brushes=False, push=1.0):
        """Bass walking toward the next chord, the piano's left hand, the drummer."""
        low = 41
        for b in range(bars):
            row = changes[b % len(changes)]
            after = chord(changes[(b + 1) % len(changes)][0])[0]
            for q in range(4):
                root, kind = chord(row[q * len(row) // 4])
                first = q % (4 // len(row)) == 0
                goal = root if first else (after if q == 3 else root + kind[self.rng.integers(1, 4)])
                m = 36 + goal % 12
                while m < low - 6: m += 12
                while m > low + 7: m -= 12
                m = min(max(m, 29), 52)
                if q == 3 and self.rng.random() < .55: m += 1 if self.rng.random() < .5 else -1       # a step from where it is going
                self.bass(m, self.at(b, q), self.beat * .92, 1.0 if q in (0, 2) else .9)
                low = m
                tones = [52 + (root + i - 52) % 12 for i in kind[1:]]
                if stride:
                    if q in (1, 3): [self.piano(x, self.at(b, q), self.beat * .4, .34) for x in tones]
                elif (q, b % 4) in ((1, 0), (3, 1), (0, 2), (2, 3), (3, 3), (1, 2)) or self.rng.random() < .18:
                    off = .5 if self.rng.random() < .6 else 0
                    [self.piano(x, self.at(b, q + off), self.beat * (.3 if off else .9), .32 + .1 * self.rng.random()) for x in tones]
                if brushes:
                    self.brush(self.at(b, q), self.beat * .9, .8 if q in (1, 3) else .5)
                    if q in (1, 3): self.ride(self.at(b, q), .55, True)
                else:
                    self.ride(self.at(b, q), .95 * push)
                    if q in (1, 3): self.ride(self.at(b, q + .5), .6 * push); self.ride(self.at(b, q), .8, True)
                    self.kick(self.at(b, q), .5)
            if not brushes and b % 8 == 7:
                for k in range(3): self.snare(self.at(b, 2 + k * .5), .5 + .2 * k)

    def solo(self, who, changes, start, bars, low, high, busy, vel, hold=.0):
        """A line over the changes: phrases of two bars or so with a breath between, chord notes where the beat is strong, steps between them, now and then a blue third."""
        m = (low + high) // 2
        bar, beat = start, float(self.rng.choice((0, .5, 1)))
        while bar < start + bars:
            length = self.rng.integers(5, 13) if self.rng.random() < busy else self.rng.integers(3, 7)
            way = self.rng.choice((-1, 1))
            for i in range(length):
                if bar >= start + bars: break
                row = changes[bar % len(changes)]
                root, kind = chord(row[int(beat) * len(row) // 4])
                tones = sorted({root % 12} | {(root + k) % 12 for k in kind})
                strong = abs(beat % 1) < .01
                if self.rng.random() < .25 or m > high - 3 or m < low + 3: way = -1 if m > (low + high) / 2 else 1
                step = m + way * int(self.rng.choice((1, 2, 2, 3)))
                if strong or i == length - 1:
                    near = [x for x in range(low, high + 1) if x % 12 in tones]
                    step = min(near, key=lambda x: abs(x - step) + (2.5 if x == m else 0) + self.rng.random())
                m = int(min(max(step, low), high))
                last = i == length - 1
                d = (float(self.rng.choice((1.5, 2, 2.5))) if last else 1.0 if self.rng.random() < .22 + hold else .5)
                self.play(who, m, self.at(bar, beat), d * self.beat * (.96 if last or d > .5 else .84), vel * (.86 + .14 * strong + .1 * self.rng.random()))
                beat += d
                while beat >= 4: beat -= 4; bar += 1
            beat += float(self.rng.choice((.5, 1, 1.5, 2)))
            while beat >= 4: beat -= 4; bar += 1

    def play(self, who, m, when, length, vel):
        if who == "piano":
            self.piano(m + 12, when, length, vel * .95)
            if self.rng.random() < .12: self.piano(m + 11, when - .035, .05, vel * .5)
        else: self.horn(who, m, when, length, vel)

    def head(self, who, melody, start, shift=0, vel=.8):
        """The tune itself: (bar, beat, note, beats)."""
        for bar, beat, m, d in melody: self.play(who, m + shift, self.at(start + bar, beat), d * self.beat * .93, vel)

    def mix(self, levels, room=.2, tail=1.1):
        dry = sum(self.bus[k] * g for k, g in levels.items() if k in self.bus)
        n = int(tail * RATE)
        ir = self.rng.standard_normal(n) * np.exp(-np.arange(n) / RATE * 5.2 / tail)
        ir = np.convolve(ir, np.ones(9) / 9, "same")
        ir /= np.sqrt((ir ** 2).sum())
        wet = np.fft.irfft(np.fft.rfft(dry) * np.fft.rfft(ir, self.n), self.n)      # the room goes round the loop's end too
        x = dry + wet * room
        x = np.fft.irfft(np.fft.rfft(x) * (1 / (1 + (np.fft.rfftfreq(self.n, 1 / RATE) / 8200) ** 4)), self.n)
        x /= np.sqrt((x ** 2).mean())
        return np.tanh(x * .2) / .9


# ---------------------------------------------------------------- the tunes

def back_number():
    """A slow blues in B flat for clarinet, piano and bass."""
    ch = [["Bb"], ["Eb9"], ["Bb"], ["Bb7"], ["Eb9"], ["Edim"], ["Bb"], ["G7"], ["Cm"], ["F7"], ["Bb", "G7"], ["Cm", "F7"]]
    t = Tune(82, 60, .64, 11)
    t.rhythm(ch, 60, brushes=True)
    call = [(0, 1, 62, .5), (0, 1.5, 65, .5), (0, 2, 67, 1), (0, 3, 65, .5), (0, 3.5, 61, .5), (1, 0, 62, 2.5), (2, 1, 62, .5), (2, 1.5, 65, .5), (2, 2, 70, 1), (2, 3, 68, .5), (2, 3.5, 67, .5), (3, 0, 65, 3)]
    tune = call + [(b + 4, q, m - (1 if m == 62 else 0), d) for b, q, m, d in call] + [(8, 0, 67, 1.5), (8, 1.5, 66, .5), (8, 2, 67, 1), (8, 3, 70, 1), (9, 0, 69, 1.5), (9, 1.5, 67, .5), (9, 2, 65, 2), (10, 0, 62, 1), (10, 1, 61, .5), (10, 1.5, 58, 2)]
    t.head("clarinet", tune, 0, vel=.75)
    t.solo("clarinet", ch, 12, 12, 56, 77, .5, .8, .15)
    t.solo("piano", ch, 24, 12, 55, 79, .6, .62)
    t.solo("clarinet", ch, 36, 12, 60, 82, .65, .9, .1)
    t.head("clarinet", tune, 48, vel=.8)
    t.solo("piano", ch, 48, 12, 62, 80, .2, .34)
    return t.mix(dict(piano=1.15, bass=.42, drums=1.2, clarinet=1.5), .26, 1.2)


def starch_room():
    """A fast one in F: two horns over a four-man rush."""
    a = [["F"], ["D7"], ["G7"], ["C7"], ["F"], ["Bb", "Bdim"], ["F", "D7"], ["G7", "C7"]]
    b = [["A7"], ["A7"], ["D7"], ["D7"], ["G7"], ["G7"], ["C7"], ["C7"]]
    ch = a + a + b + a
    t = Tune(184, 128, .62, 23)
    t.rhythm(ch, 128, stride=True)
    riff = [(0, .5, 65, .5), (0, 1, 69, .5), (0, 1.5, 72, 1), (0, 2.5, 69, .5), (0, 3, 72, 1), (1, .5, 66, .5), (1, 1, 69, .5), (1, 1.5, 72, 1.5), (2, .5, 65, .5), (2, 1, 67, .5), (2, 1.5, 71, 1), (2, 2.5, 67, .5), (2, 3, 71, 1), (3, .5, 70, .5), (3, 1, 67, .5), (3, 1.5, 64, 2),
            (4, 0, 65, 1), (4, 1, 69, 1), (4, 2, 72, 1.5), (5, 0, 74, 1), (5, 1, 70, 1), (5, 2, 74, .5), (5, 2.5, 71, 1), (6, 0, 72, 1), (6, 1, 69, .5), (6, 1.5, 66, 1.5), (7, 0, 65, .5), (7, .5, 67, .5), (7, 1, 64, 1)]
    for s in (0, 8, 24, 96, 104, 120):
        t.head("trumpet", riff, s, vel=.85)
        t.head("sax", [(b_, q, m - (3 if m % 12 in (0, 9, 2) else 4), d) for b_, q, m, d in riff], s, -5 if False else 0, .6)
    t.solo("sax", ch, 16, 8, 50, 70, .8, .85)
    t.solo("trumpet", ch, 32, 16, 57, 76, .75, .9)
    t.solo("piano", ch, 48, 16, 57, 81, .85, .7)
    t.solo("sax", ch, 64, 16, 48, 70, .85, .9)
    t.solo("trumpet", ch, 80, 16, 60, 79, .8, .95)
    t.solo("sax", ch, 80, 16, 50, 66, .25, .45, .2)
    t.solo("trumpet", ch, 112, 8, 60, 79, .8, .95)
    return t.mix(dict(piano=1.2, bass=.36, drums=1.1, trumpet=1.5, sax=1.5), .2, .9)


def top_cushion():
    """A medium swinger in A flat, for dancing: the band in section, then each in turn."""
    a = [["Ab", "F7"], ["Bbm", "Eb7"], ["Ab", "F7"], ["Bbm", "Eb7"], ["Ab", "Ab7"], ["Db", "Ddim"], ["Ab", "F7"], ["Bbm", "Eb7"]]
    b = [["C7"], ["C7"], ["F7"], ["F7"], ["Bb7"], ["Bb7"], ["Eb7"], ["Eb7"]]
    ch = a + a + b + a
    t = Tune(148, 96, .65, 37)
    t.rhythm(ch, 96)
    riff = [(0, 0, 68, 1), (0, 1.5, 72, .5), (0, 2, 69, 1), (0, 3.5, 72, .5), (1, 0, 73, 1.5), (1, 2, 70, .5), (1, 2.5, 67, 1), (2, 0, 68, 1), (2, 1.5, 72, .5), (2, 2, 75, 1), (2, 3.5, 72, .5), (3, 0, 73, .5), (3, .5, 70, .5), (3, 1, 67, 2),
            (4, 0, 72, 1), (4, 1.5, 75, .5), (4, 2, 78, 1.5), (5, 0, 77, 1), (5, 1.5, 73, .5), (5, 2, 74, 1.5), (6, 0, 75, .5), (6, .5, 72, .5), (6, 1, 68, 1), (6, 2, 69, 1), (7, 0, 70, .5), (7, .5, 72, .5), (7, 1, 68, 1.5)]
    for s in (0, 8, 24, 64, 72, 88):
        t.head("clarinet", riff, s, vel=.7); t.head("trumpet", [(b_, q, m - 4, d) for b_, q, m, d in riff], s, vel=.62); t.head("sax", [(b_, q, m - 9, d) for b_, q, m, d in riff], s, vel=.6)
    t.solo("clarinet", ch, 16, 8, 62, 84, .75, .85)
    t.solo("trumpet", ch, 32, 12, 58, 77, .65, .85)
    t.solo("sax", ch, 44, 12, 48, 70, .7, .85)
    t.solo("piano", ch, 56, 8, 58, 82, .8, .68)
    t.solo("clarinet", ch, 80, 8, 64, 86, .8, .9)
    return t.mix(dict(piano=1.2, bass=.38, drums=1.1, trumpet=1.35, sax=1.35, clarinet=1.3), .22, 1.0)


def hothouse():
    """Slow and polite, in E flat, for people who are talking."""
    ch = [["Eb"], ["Cm"], ["Fm"], ["Bb7"], ["Gm", "C7"], ["Fm", "Bb7"], ["Eb", "Edim"], ["Fm", "Bb7"], ["Eb"], ["Eb7"], ["Ab"], ["Abm"], ["Eb", "C7"], ["F7"], ["Fm", "Bb7"], ["Eb", "Bb7"]]
    t = Tune(88, 64, .6, 53)
    t.rhythm(ch, 64, brushes=True)
    tune = [(0, 0, 67, 1.5), (0, 1.5, 65, .5), (0, 2, 63, 1), (0, 3, 70, 1), (1, 0, 72, 3), (2, 0, 68, 1.5), (2, 1.5, 67, .5), (2, 2, 65, 1), (2, 3, 72, 1), (3, 0, 74, 3), (4, 0, 74, 1), (4, 1, 70, 1), (4, 2, 72, .5), (4, 2.5, 70, .5), (4, 3, 64, 1), (5, 0, 65, 2), (5, 2, 68, 1), (5, 3, 67, 1), (6, 0, 67, 2), (6, 2, 67, 1.5), (7, 0, 65, 1), (7, 1, 62, 2),
            (8, 0, 67, 1.5), (8, 1.5, 65, .5), (8, 2, 63, 1), (8, 3, 70, 1), (9, 0, 73, 3), (10, 0, 72, 1.5), (10, 1.5, 75, .5), (10, 2, 80, 2), (11, 0, 79, .5), (11, .5, 77, .5), (11, 1, 75, 2.5), (12, 0, 74, 1), (12, 1, 70, 1), (12, 2, 72, 1.5), (13, 0, 69, 1), (13, 1, 72, 1), (13, 2, 75, 1.5), (14, 0, 72, 1), (14, 1, 68, 1), (14, 2, 65, 1.5), (15, 0, 63, 2.5)]
    t.head("clarinet", tune, 0, -12 + 12, .62)
    t.solo("piano", ch, 16, 16, 58, 82, .45, .52, .2)
    t.solo("sax", ch, 32, 8, 50, 70, .4, .62, .3)
    t.solo("clarinet", ch, 40, 8, 60, 80, .4, .62, .3)
    t.head("sax", [(b, q, m - 7 + 7 - 12, d) for b, q, m, d in tune], 48, 0, .6)
    t.solo("piano", ch, 48, 16, 66, 84, .15, .3)
    return t.mix(dict(piano=1.2, bass=.45, drums=1.3, sax=1.6, clarinet=1.6), .32, 1.5)


def main():
    for make in (back_number, starch_room, top_cushion, hothouse):
        if sys.argv[1:] and make.__name__ not in sys.argv[1:]: continue
        x = make()
        x = (x / np.abs(x).max() * .84 * 32767).astype(np.int16)
        path = os.path.join(OUT, make.__name__ + ".ogg")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", path], input=x.tobytes(), check=True)
        r = x / 32767
        print(make.__name__, f"{len(x) / RATE:.1f} s", "rms %.1f dB" % (20 * np.log10(np.sqrt((r ** 2).mean()))))


if __name__ == "__main__": main()
