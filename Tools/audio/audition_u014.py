"""U014: listens to the takes: what each one measures and what it sounds like to a sound-and-text model (CLAP), ranked.

  <venv>/python Tools/audio/audition_u014.py <out.json> [--order N] [--part i/n] [--hub <model folder>]
Needs numpy, torch, transformers and ffmpeg. Measures: silence before the sound, separate events in it, loudness, how steady a
loop is and how its seam compares with the rest of it; CLAP: how well it fits `hear` in the plan, against music, talk, beeps and noise.
"""
import argparse, json, pathlib, runpy, subprocess, sys
import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
SR = 48000
AGAINST = ["music playing", "a person speaking words", "electronic beep or synthesizer", "white noise, static hiss", "silence, almost nothing"]


def read(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout
    return np.frombuffer(raw, np.float32).copy()


def cuts(x):
    """The single sounds of a session: from just before each onset to where it has died away or the next begins."""
    e = np.convolve(env(x), np.ones(3) / 3, "same"); top = e.max(); floor = max(np.percentile(e, 15), top - 55); on, out = [], []
    last = -99
    for i in range(1, len(e)):
        if e[i] > max(top - 20, floor + 10) and e[i] - e[max(0, i - 6):i].min() > 8 and i - last > 18: on.append(i); last = i
    for a, b in zip(on, on[1:] + [len(e)]):
        peak = e[a:min(b, a + 15)].max(); end = b - 3
        for j in range(a + 6, b - 3):
            if e[j] < max(peak - 38, floor + 3): end = j; break
        if end - a >= 8: out.append(x[max(0, a - 3) * 480:end * 480])
    return out


def env(x, ms=10):
    n = int(SR * ms / 1000); m = len(x) // n
    return 20 * np.log10(np.sqrt((x[:m * n].reshape(m, n) ** 2).mean(1)) + 1e-6)


def spectrum(x):
    n = 4096
    if len(x) < n: x = np.pad(x, (0, n - len(x)))
    f = np.abs(np.fft.rfft(np.lib.stride_tricks.sliding_window_view(x, n)[::1024] * np.hanning(n), axis=1)) ** 2
    hz = np.fft.rfftfreq(n, 1 / SR); edges = np.geomspace(40, 16000, 33)
    return np.stack([10 * np.log10(f[:, (hz >= a) & (hz < b)].sum(1) + 1e-9) for a, b in zip(edges[:-1], edges[1:])], 1)


def measure(x, loop):
    e = env(x); top = e.max(); live = np.where(e > top - 40)[0]
    m = dict(peak=round(float(20 * np.log10(np.abs(x).max() + 1e-9)), 1), lead=round(live[0] * .01, 2), end=round(live[-1] * .01 + .01, 2), rms=round(float(10 * np.log10((x ** 2).mean() + 1e-12)), 1))
    # separate events: peaks of the 10 ms envelope within 14 dB of the loudest, with a dip of 9 dB between them
    events, low, last = 0, 99.0, -99.0
    for v in np.convolve(e, np.ones(3) / 3, "same"):
        low = min(low, v)
        if v > top - 14 and (events == 0 or v - low > 9): events += 1; low = v
        elif v > top - 14: low = max(low, v - 9)
    m["events"] = events
    hz = np.fft.rfftfreq(len(x), 1 / SR); p = np.abs(np.fft.rfft(x)) ** 2; tot = p.sum() + 1e-12
    m["low"] = round(float(p[hz < 200].sum() / tot), 2); m["high"] = round(float(p[hz > 4000].sum() / tot), 2)
    if loop:
        s = spectrum(x); step = np.abs(np.diff(s, axis=0)).mean(1)
        m["seam"] = round(float(np.abs(s[-1] - s[0]).mean() / (step.mean() + 1e-6)), 2)
        r = env(x, 250); m["wander"] = round(float(r.std()), 2); m["drift"] = round(float(np.abs(s[:len(s) // 3].mean(0) - s[-len(s) // 3:].mean(0)).mean()), 2)
    return m


def main():
    a = argparse.ArgumentParser(); a.add_argument("out"); a.add_argument("--order", type=int); a.add_argument("--part", default="1/1"); a.add_argument("--only", default=""); a.add_argument("--threads", type=int, default=3)
    a = a.parse_args(); i, n = map(int, a.part.split("/"))
    import torch
    from transformers import ClapModel, ClapProcessor
    torch.set_num_threads(a.threads)
    model, proc = ClapModel.from_pretrained("laion/clap-htsat-unfused").eval(), ClapProcessor.from_pretrained("laion/clap-htsat-unfused")
    plan = runpy.run_path(str(HERE / "u014_plan.py"))["PLAN"]; only = set(filter(None, a.only.split(",")))
    plan = [p for p in plan if (not a.order or p["order"] == a.order) and (not only or p["name"] in only)][i - 1::n]
    out = {}
    with torch.no_grad():
        def text(t):
            f = model.get_text_features(**proc(text=t, return_tensors="pt", padding=True)); f = getattr(f, "pooler_output", f); return f / f.norm(dim=-1, keepdim=True)
        for p in plan:
            t = text([p["hear"]] + AGAINST); rows = []
            pieces = []
            for f in sorted((HERE / "takes").glob(p["name"].replace("/", "__") + ".*.mp3")):
                n = int(f.stem.split(".")[-1]); r = p["retakes"][n // 100 - 1] if n > 100 else None
                whole = read(f)
                pieces += [(f"{n}#{k}", c) for k, c in enumerate(cuts(whole))] if r and r["cut"] else [(n, whole)]
            for n, x in pieces:
                m = measure(x, p["loop"])
                y = x if len(x) > SR * 2 else np.tile(np.pad(x, (0, SR // 4)), 1)
                v = model.get_audio_features(**proc(audio=y, sampling_rate=SR, return_tensors="pt")); v = getattr(v, "pooler_output", v); v = v / v.norm(dim=-1, keepdim=True)
                sim = (v @ t.T)[0]; m.update(take=n, clap=round(float(sim[0]), 3), worst=AGAINST[int(sim[1:].argmax())], rival=round(float(sim[1:].max()), 3))
                rows.append(m)
            out[p["name"]] = rows
    pathlib.Path(a.out).write_text(json.dumps(out)); print(len(out), "sounds")


if __name__ == "__main__": main()
