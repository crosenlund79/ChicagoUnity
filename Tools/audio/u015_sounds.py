"""U015: the building sites and the encounters, with ElevenLabs Sound Effects.   python Tools/audio/u015_sounds.py [--dry] [--only name=takes,...]

Makes what is missing (mono, trimmed, levelled, all but silence cut from both ends) and adds each name and its count to Data/sounds.txt.
Requests and their cost are logged in u015_generation.jsonl. The key (ELEVENLABS_API_KEY) is never printed. Never buys any credits: stops if the balance doesn't cover it.
Where a sound is missing the game plays an older recording that comes near it (Game.Living: Near)."""
import concurrent.futures, json, os, pathlib, subprocess, sys, threading, urllib.error, urllib.request
HERE = pathlib.Path(__file__).resolve().parent; RES = HERE.parents[1] / "Assets/Chicago/Resources"; LOG = HERE / "u015_generation.jsonl"
DRY = "close recording, dry, no reverb, no music, no voices"
PLAN = {   # name: how many, seconds, what
    "site/hammer": (3, 2.0, "A carpenter hammering a nail into a timber beam on a building site, four quick steady hammer blows, " + DRY),
    "site/saw": (2, 3.0, "A hand saw cutting through a wooden plank, slow even strokes, " + DRY),
    "site/rubble": (2, 3.0, "A shovel scraping up broken bricks and rubble and tipping them on a heap, 1930s demolition by hand, " + DRY),
    "site/mixer": (1, 10.0, "A 1930s petrol-engined concrete mixer turning, chugging small engine, wet gravel tumbling in a steel drum, steady, " + DRY),
    "encounter/whimper": (3, 3.4, "A frightened grown man whimpering quietly through his nose, muffled, trembling breath, in pain, no words, close and dry, no music"),
    "encounter/pour": (2, 4.5, "Wet concrete shovelled from a wheelbarrow into a wooden form, heavy wet slap and scrape, " + DRY),
    "encounter/envelope": (2, 1.2, "A thick paper envelope of banknotes handed over and tucked inside a coat, soft paper rustle, " + DRY),
    "encounter/drag": (2, 3.0, "A heavy limp body dragged along a pavement by two men, shoe toes scraping on stone, cloth, " + DRY),
    "street/knock": (2, 1.4, "Three firm knuckle knocks on a wooden front door, " + DRY),
}
lock = threading.Lock()


def make(job):
    name, i, seconds, text = job; out = RES / "Audio" / (name + (f"_{i + 1}" if i else "") + ".ogg")
    body = dict(text=text, duration_seconds=seconds, prompt_influence=.45, model_id="eleven_text_to_sound_v2")
    req = urllib.request.Request("https://api.elevenlabs.io/v1/sound-generation?output_format=mp3_44100_192", json.dumps(body).encode(), {"xi-api-key": os.environ["ELEVENLABS_API_KEY"], "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=120) as r: data, cost = r.read(), int(r.headers.get("character-cost") or round(seconds * 11))
    except urllib.error.HTTPError as e: return f"{name}: HTTP {e.code} {e.read()[:200]}"
    out.parent.mkdir(parents=True, exist_ok=True); cut = "silenceremove=start_periods=1:start_threshold=-46dB:start_silence=0.01"
    f = f"highpass=f=40,{cut},areverse,{cut.replace('0.01', '0.08')},afade=t=in:d=0.08,areverse"
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", "-", "-ac", "1", "-ar", "44100", "-af", f, "-f", "wav", "-"], input=data, capture_output=True, check=True).stdout
    p = subprocess.run(["ffmpeg", "-hide_banner", "-i", "-", "-af", "volumedetect", "-f", "null", "-"], input=raw, capture_output=True, text=False).stderr.decode()
    peak, mean = (float(p.split(k + ": ")[1].split(" dB")[0]) for k in ("max_volume", "mean_volume"))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", "-", "-af", f"volume={-2 - peak:.2f}dB", "-c:a", "libvorbis", "-q:a", "6", str(out)], input=raw, check=True)
    with lock, LOG.open("a", encoding="utf8") as g: g.write(json.dumps(dict(name=out.stem, seconds=round((len(raw) - 78) / 88200, 2), peak=peak, mean=mean, credits=cost, text=text)) + "\n")
    print(f"  {out.stem}: {(len(raw) - 78) / 88200:.1f} s, peak {peak}, mean {mean}, {cost} credits")


jobs = [(n, i, s, t) for n, (k, s, t) in PLAN.items() for i in range(k) if not (RES / "Audio" / (n + (f"_{i + 1}" if i else "") + ".ogg")).exists()]
only = dict((o.split("=") + ["1"])[:2] for a in sys.argv if "=" in a for o in a.split(","))
if only: jobs = [j for j in jobs if j[0] in only and j[1] < int(only[j[0]])]
with urllib.request.urlopen(urllib.request.Request("https://api.elevenlabs.io/v1/user/subscription", headers={"xi-api-key": os.environ["ELEVENLABS_API_KEY"]}), timeout=60) as r: account = json.load(r)
left, need = account["character_limit"] - account["character_count"], sum(round(j[2] * 11 + 1) for j in jobs)
print("credits left", left, "needed", need)
if need > left and "--dry" not in sys.argv: raise SystemExit("not enough credits: nothing made")
print(len(jobs), "takes, about", sum(round(j[2] * 11) for j in jobs), "credits")
if "--dry" not in sys.argv:
    with concurrent.futures.ThreadPoolExecutor(4) as pool: print("failed:", [b for b in pool.map(make, jobs) if b])
    f = RES / "Data/sounds.txt"; raw = f.read_bytes(); nl = b"\r\n" if b"\r\n" in raw else b"\n"
    made = {n: len([i for i in range(9) if (RES / "Audio" / (n + (f"_{i + 1}" if i else "") + ".ogg")).exists()]) for n in PLAN}
    keep = [l for l in raw.decode().splitlines() if l.strip() and l.split()[0] not in PLAN]
    f.write_bytes(nl.join(l.encode() for l in keep + [f"{n} {k}" for n, k in made.items() if k]) + nl)
