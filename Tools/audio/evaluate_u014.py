"""U014: judges the tapes the smoke run made of the running game (-smoke <folder> u014...): evaluate_u014.py <folder> <out.png>

What comes out of the loudspeakers, not the files that went in: loudness, clipping, sudden holes and jumps, how much of each octave
there is, how alike the two ears are - and what CLAP (a model that has learned sounds together with their descriptions) thinks it
hears, asked to choose between what ought to be there and what ought not. A picture of every tape's spectrum goes with it.
"""
import glob, json, os, sys
import numpy as np, soundfile as sf
import matplotlib; matplotlib.use("Agg")
import matplotlib.pyplot as plt

HEAR = {
    "room_street": "a gunshot outdoors in a city street", "room_club": "a gunshot in a small furnished room", "room_home": "a gunshot in a small room",
    "room_warehouse": "a gunshot echoing in a big empty warehouse", "room_cellar": "a gunshot in a stone cellar", "room_tunnel": "a gunshot echoing in a long tunnel",
    "room_sewer": "a gunshot echoing in a tunnel with dripping water", "room_station": "a gunshot echoing in a subway station",
    "drive_dry": "an old car engine accelerating and driving", "drive_wet": "an old car driving on a wet road in the rain",
    "hit_bump_wall": "a car bumping softly into something", "hit_hit_wall": "a car hitting a wall", "hit_crash_wall": "a loud car crash with metal and glass",
    "hit_bump_car": "a car bumping softly into another car", "hit_hit_car": "a car hitting another car, metal impact", "hit_crash_car": "a loud car crash with metal and glass",
    "hit_scrape_wall": "metal scraping along a wall", "fall_pavement": "a man screaming in pain and a body falling to the ground", "fall_woman": "a woman screaming in pain and a body falling to the ground",
    "fall_boards": "a man screaming and a body falling on a wooden floor", "gunfight": "pistol gunshots and a gun being reloaded", "fists": "punches, a fist fight with men grunting",
    "in_and_out": "footsteps, a door, and jazz music in a club", "street_noon": "a busy city street with cars and people by day", "street_evening": "a city street in the evening with old cars",
    "street_rain": "rain on a city street with cars passing", "screens": "soft clicks and paper pages turning",
}
WRONG = ["a synthesizer beeping", "electronic noise and static hiss", "a video game sound effect, 8-bit", "silence", "a modern sports car", "distorted, clipped audio"]


def main(folder, picture):
    tapes = sorted(p for p in glob.glob(folder + "/**/*.wav", recursive=True) if os.path.basename(p)[:-4] in HEAR)
    import torch
    from transformers import ClapModel, ClapProcessor
    from scipy.signal import resample_poly
    name = "laion/clap-htsat-unfused"
    model, proc = ClapModel.from_pretrained(name).eval(), ClapProcessor.from_pretrained(name)
    out, fig = {}, plt.figure(figsize=(20, 3 * ((len(tapes) + 3) // 4)))
    for i, p in enumerate(tapes):
        n = os.path.basename(p)[:-4]
        x, r = sf.read(p, always_2d=True)
        m = x.mean(1)
        f = r // 50
        lev = 20 * np.log10(np.sqrt((m[: len(m) // f * f].reshape(-1, f) ** 2).mean(1)) + 1e-6)
        jump = np.abs(np.diff(m)).max()
        spec = np.abs(np.fft.rfft(m)) ** 2
        hz = np.fft.rfftfreq(len(m), 1 / r)
        band = {k: round(10 * np.log10(spec[(hz >= a) & (hz < b)].sum() / spec.sum() + 1e-9), 1) for k, a, b in (("low", 20, 250), ("mid", 250, 2000), ("high", 2000, 8000), ("air", 8000, 20000))}
        texts = [HEAR[n]] + WRONG + [t for k, t in HEAR.items() if t != HEAR[n]]
        wave = resample_poly(m, 48000, r) if r != 48000 else m
        wave = wave / (np.abs(wave).max() + 1e-9) * .8
        with torch.no_grad():
            o = model(**proc(text=texts, audio=[wave], sampling_rate=48000, return_tensors="pt", padding=True))
        s = (o.audio_embeds @ o.text_embeds.T)[0].numpy()
        rank = 1 + int((s > s[0]).sum())
        best = [texts[k] for k in np.argsort(-s)[:3]]
        out[n] = dict(seconds=round(len(m) / r, 1), rms=round(10 * float(np.log10((x ** 2).mean() + 1e-10)), 1), peak=round(20 * float(np.log10(np.abs(x).max() + 1e-9)), 1), flat=int((np.abs(x) > .998).sum()),
                      quietest=round(float(np.percentile(lev, 2)), 1), loudest=round(float(lev.max()), 1), jump=round(float(jump), 2), ears=round(float(np.corrcoef(x[:, 0], x[:, 1])[0, 1]), 2), band=band,
                      clap=round(float(s[0]), 2), wrong=round(float(s[1:1 + len(WRONG)].max()), 2), rank=rank, heard=best)
        q = out[n]
        print(f"{n:18} {q['rms']:6} rms {q['peak']:6} pk  ears {q['ears']:5}  clap {q['clap']:5} (wrong {q['wrong']:5}) rank {rank:2}  {best[0]}")
        a = fig.add_subplot((len(tapes) + 3) // 4, 4, i + 1)
        a.specgram(m + 1e-9, NFFT=2048, Fs=r, noverlap=1536, vmin=-130, vmax=-40, cmap="magma"); a.set_ylim(0, 12000); a.set_title(n, fontsize=9)
    json.dump(out, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "u014_ingame.json"), "w"), indent=1)
    fig.tight_layout(); fig.savefig(picture, dpi=60)


main(sys.argv[1], sys.argv[2])
