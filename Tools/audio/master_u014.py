"""U014: from the chosen takes to the game: python Tools/audio/master_u014.py   (after generate and audition; needs numpy, ffmpeg)

Single sounds: silence cut at both ends, 30 Hz high-pass, every variation of one sound brought to the same strength (loudest 50 ms),
peaks held under the plan's level by a limiter. Loops: levelled by loudness, the end cross-faded into the beginning so that the seam
is part of the sound. Mono for whatever has a place in the world, stereo for the beds. No sound is made here, only cut and levelled.
Writes Resources/Audio/<name>[_n].ogg, Resources/Data/sounds.txt (name and how many) and u014_chosen.json (which take became which).
"""
import json, multiprocessing, pathlib, re, subprocess
import numpy as np
from choose_u014 import PLAN, ranked, score

HERE = pathlib.Path(__file__).resolve().parent
OUT = HERE.parents[1] / "Assets/Chicago/Resources/Audio"
SR = 44100
# chosen by eye and measure over the ranking: broad sounds over ones that are all boom, whole ones over cut-off ones
PICK = {
    "fight/fall": [1, "101#1", "101#0", "101#3", 2], "fight/fall_indoors": [1, "101#0", "101#2", "101#3", 4],
    "fight/block": ["101#1", 3, "101#2", "101#0"], "vehicles/struck": [3], "house/door_upstairs": [1],
    **{"vehicles/engine/six_" + b: [101] for b in ("pull", "cruise", "fast")}, "ambience/tunnel": [101], "vehicles/roll": [201],
    # the six's own takes of these two are only a rumble: the other takes of the eight, which have an engine in them
    "vehicles/engine/six_idle": ["vehicles/engine/eight_idle:1"], "vehicles/engine/six_coast": ["vehicles/engine/eight_coast:2"],
    "weapons/thompson_shot": [204, 203, 201, 202],
    "vehicles/hit_post": [103, 102, 101], "vehicles/engine_rough": [102, 101],
}


def read(path, ch):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", str(ch), "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, ch).copy()


def env(x, ms):
    n = int(SR * ms / 1000); m = len(x) // n
    return np.sqrt((x[:m * n].reshape(m, n, -1) ** 2).mean((1, 2))) + 1e-9


def highpass(x, hz):
    f = np.fft.rfft(x, axis=0); w = np.fft.rfftfreq(len(x), 1 / SR)[:, None]
    return np.fft.irfft(f * (w ** 4 / (w ** 4 + hz ** 4)), len(x), axis=0).astype(np.float32)


def limit(x, ceiling):
    """A peak limiter that looks 3 ms ahead and lets go over 60 ms."""
    need = np.minimum(1, ceiling / (np.abs(x).max(1) + 1e-9)); n = int(.003 * SR)
    need = np.lib.stride_tricks.sliding_window_view(np.pad(need, (n, n), constant_values=1), 2 * n + 1).min(1)
    g, k, out = 1.0, 1 - np.exp(-1 / (.06 * SR)), np.empty(len(need))
    for i, v in enumerate(need): g = v if v < g else g + (v - g) * k; out[i] = g
    out = np.convolve(np.pad(out, n, mode="edge"), np.ones(2 * n + 1) / (2 * n + 1), "valid")
    return np.clip(x * out[:, None], -ceiling, ceiling).astype(np.float32)


def lufs(x):
    p = subprocess.run(["ffmpeg", "-hide_banner", "-f", "f32le", "-ar", str(SR), "-ac", str(x.shape[1]), "-i", "-", "-af", "ebur128=framelog=quiet", "-f", "null", "-"], input=np.concatenate([x] * 3 if len(x) < SR * 6 else [x]).astype(np.float32).tobytes(), capture_output=True)
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", p.stderr.decode())[-1])


def slices(p, n):
    from audition_u014 import cuts, read as read48
    f, k = n.split("#"); x = cuts(read48(HERE / "takes" / (p["name"].replace("/", "__") + f".{f}.mp3")))[int(k)]
    t = np.arange(int(len(x) * SR / 48000)) * 48000 / SR
    return np.interp(t, np.arange(len(x)), x).astype(np.float32)[:, None]


def single(p, x):
    x = highpass(x, 30); e = 20 * np.log10(env(x, 5)); top = e.max(); live = np.where(e > top - (46 if p["seconds"] > 1.2 else 40))[0]
    gaps = np.where(np.diff(live) > 16)[0]   # many takes end on a stray click after the sound has gone: leave it out
    if len(gaps) and (len(e) - live[gaps[-1] + 1]) < 18: live = live[:gaps[-1] + 1]
    a = max(0, live[0] - 1) * int(SR * .005); b = min(len(x), (live[-1] + 6) * int(SR * .005)); x = x[a:b]
    if p["start"]: x[:44] *= np.linspace(0, 1, 44)[:, None]
    else: n = int(.12 * SR); x[:n] *= np.linspace(0, 1, n)[:, None]
    n = min(len(x) // 3, int(SR * (.03 if p["seconds"] <= 1.2 else .15))); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None]
    ceiling = 10 ** (p["peak"] / 20)
    g = min(ceiling * 10 ** (-8.5 / 20) / env(x, 50).max() if len(x) > SR * .06 else 9e9, ceiling / np.abs(x).max() * 10 ** (5 / 20))
    return limit(x * g, ceiling)


def whistle(x, top):
    """Heard on the first tapes of the game: a thin whistle some takes have at 7 to 18 kHz, which a pitch that follows the revs turns into
    a siren. Narrow lines over 3 kHz are taken down to what lies round them, and the top is rolled off (an old engine, heard through its bonnet)."""
    from scipy.ndimage import median_filter, uniform_filter1d
    f = np.fft.rfft(x, axis=0); hz = np.fft.rfftfreq(len(x), 1 / SR); m = uniform_filter1d(np.abs(f).mean(1), max(3, int(12 * len(x) / SR))); w = int(500 * len(x) / SR) | 1
    s = max(1, w // 151); base = np.repeat(median_filter(m[::s], 151), s)[:len(m)]
    g = np.where(hz > 3000, np.minimum(1, 1.25 * base / (m + 1e-12)), 1) / np.sqrt(1 + (hz / top) ** 6)
    return np.fft.irfft(f * g[:, None], len(x), axis=0).astype(np.float32)


def loop(p, x):
    x = highpass(x, 28); n = int(SR * .35); k = np.linspace(0, np.pi / 2, n)[:, None]
    x[:n] = x[:n] * np.sin(k) + x[-n:] * np.cos(k); x = x[:-n]
    if p["name"].startswith(("vehicles/engine/", "vehicles/engine_rough", "vehicles/roll")): x = whistle(x, 5200 if "/engine" in p["name"] else 9000)
    return limit(x * 10 ** ((p["lufs"] - lufs(x)) / 20), 10 ** (-2 / 20))


def make(job):
    name, picks = job; p = PLAN[name]; (OUT / name).parent.mkdir(parents=True, exist_ok=True); bed = p["loop"] and name.startswith("ambience/")
    for old in OUT.glob(name + "_[0-9].ogg"): old.unlink()
    for i, t in enumerate(picks):
        source, t = t.split(":") if ":" in t else (name, t)
        x = slices(p, t) if "#" in t else read(HERE / "takes" / (source.replace("/", "__") + f".{t}.mp3"), 2 if bed else 1)
        x = loop(p, x) if p["loop"] else single(p, x)
        f = OUT / (name + (f"_{i + 1}" if i else "") + ".ogg"); f.with_suffix(".wav").unlink(missing_ok=True)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", str(x.shape[1]), "-i", "-", "-c:a", "libvorbis", "-q:a", "6", str(f)], input=x.tobytes(), check=True)


def main():
    heard = json.loads((HERE / "u014_audition.json").read_text()); chosen = {}
    for name, p in PLAN.items():
        rows = ranked(name, heard[name]); by = {str(m["take"]): m for m in rows}
        picks = [str(t) for t in PICK.get(name, [])] or [str(m["take"]) for m in rows if m["peak"] > -30][:p["keep"]]
        if name not in PICK and len(picks) > 2:   # a weak variation is worse than one fewer
            best = score(p, by[picks[0]]); picks = [t for i, t in enumerate(picks) if i < 2 or score(p, by[t]) > best - .3]
        chosen[name] = picks
    with multiprocessing.Pool(4) as pool: pool.map(make, chosen.items(), 4)
    (HERE / "u014_chosen.json").write_text(json.dumps(chosen, indent=0) + "\n")
    (OUT.parent / "Data/sounds.txt").write_text("".join(f"{n} {len(t)}\n" for n, t in chosen.items()), newline="\n")
    print(len(chosen), "sounds,", sum(map(len, chosen.values())), "files")


if __name__ == "__main__": main()
