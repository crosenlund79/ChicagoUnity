"""U014: generates the takes for u014_plan.py with ElevenLabs Sound Effects.

  python Tools/audio/generate_u014.py --order 1                      one take more than is shipped
  python Tools/audio/generate_u014.py --retakes                      the plan's R lines
  python Tools/audio/generate_u014.py --only vehicles/gear --more 2  more of the same
The key is read from ELEVENLABS_API_KEY and is never printed. Takes go to Tools/audio/takes/ (not in git); every request is
logged with its cost in Tools/audio/u014_generation.jsonl. Stops at CAP credits, counted from the log. Never buys any.
"""
import argparse, concurrent.futures, json, os, pathlib, runpy, threading, time, urllib.error, urllib.request

HERE = pathlib.Path(__file__).resolve().parent
TAKES, LOG = HERE / "takes", HERE / "u014_generation.jsonl"
URL = "https://api.elevenlabs.io/v1/sound-generation?output_format=mp3_44100_192"
CAP = 19600
lock, stop = threading.Lock(), threading.Event()


def spent():
    return sum(json.loads(l)["credits"] for l in LOG.read_text("utf8").splitlines() if l) if LOG.exists() else 0


def take(p, n, key, pending):
    out = TAKES / (p["name"].replace("/", "__") + f".{n}.mp3")
    if out.exists() or stop.is_set(): return None
    want = round(p["seconds"] * 11 + 1)
    with lock:
        if spent() + pending[0] + want > CAP: stop.set(); return "cap"
        pending[0] += want
    body = dict(text=p["text"], duration_seconds=max(.5, p["seconds"]), prompt_influence=p["influence"], loop=p["loop"], model_id="eleven_text_to_sound_v2")
    try:
        for attempt in range(5):
            req = urllib.request.Request(URL, json.dumps(body).encode(), {"xi-api-key": key, "Content-Type": "application/json"})
            try:
                with urllib.request.urlopen(req, timeout=120) as r: data, cost = r.read(), int(r.headers.get("character-cost") or want)
                break
            except urllib.error.HTTPError as e:
                why = e.read().decode("utf8", "replace")[:300]
                if e.code in (429, 500, 502, 503) and attempt < 4: time.sleep(3 * (attempt + 1)); continue
                if e.code in (401, 402): stop.set()
                return f"{p['name']}: HTTP {e.code} {why}"
        out.write_bytes(data)
        with lock, LOG.open("a", encoding="utf8") as f:
            f.write(json.dumps(dict(name=p["name"], take=n, seconds=body["duration_seconds"], loop=p["loop"], influence=p["influence"], credits=cost, text=p["text"])) + "\n")
    except Exception as e:
        return f"{p['name']}: {type(e).__name__} {e}"
    finally:
        with lock: pending[0] -= want


def main():
    a = argparse.ArgumentParser(); a.add_argument("--order", type=int); a.add_argument("--only", default=""); a.add_argument("--more", type=int, default=0); a.add_argument("--retakes", action="store_true"); a.add_argument("--dry", action="store_true")
    a = a.parse_args(); key = os.environ.get("ELEVENLABS_API_KEY", "")
    if not key and not a.dry: raise SystemExit("ELEVENLABS_API_KEY is not set")
    TAKES.mkdir(exist_ok=True); names = set(filter(None, a.only.split(",")))
    jobs = []
    for p in runpy.run_path(str(HERE / "u014_plan.py"))["PLAN"]:
        if (names and p["name"] not in names) or (a.order and p["order"] != a.order): continue
        if a.retakes:   # numbered 101.., 201.. so that the log says which wording made which
            jobs += [({**p, **r}, 100 * (g + 1) + n + 1) for g, r in enumerate(p["retakes"]) for n in range(r["tries"])]
            continue
        have = len(list(TAKES.glob(p["name"].replace("/", "__") + ".*.mp3")))
        want = have + a.more if a.more else p["keep"] + 1
        jobs += [(p, n) for n in range(have + 1, want + 1)]
    print(f"{len(jobs)} takes, about {sum(round(p['seconds'] * 11) for p, _ in jobs)} credits; spent so far {spent()} of {CAP}", flush=True)
    if a.dry: return
    pending = [0]
    with concurrent.futures.ThreadPoolExecutor(5) as pool: bad = [x for x in pool.map(lambda j: take(*j, key, pending), jobs) if x]
    print(f"done; spent {spent()}; {len(bad)} failed", *sorted(set(bad))[:10], sep="\n")


main()
