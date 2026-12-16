"""U003: record Tools/voices/u003_lines.json with ElevenLabs text to speech (the original's tools/voices/generate_lines.py,
same model, same processing): one request per line to the voice named in the script, MP3 44.1 kHz, converted with ffmpeg
to mono OGG 44.1 kHz, silence trimmed at both ends, peaks at -3 dBFS, into Assets/Chicago/Resources/Audio/<file>.ogg.

  python -I Tools/voices/generate_u003.py --credits 4900

The key is read from the environment (ELEVENLABS_API_KEY, or the Windows user environment) and never printed or logged.
Usage is read before the first request (GET /v1/user/subscription and /v1/usage/character-stats) and the characters each
request was billed (the response's character-count header) are added up; generation stops before the next line could
pass --credits, and stops at once if usage cannot be measured. Each line made is logged in Tools/voices/u003_generation_log.json."""
import argparse, json, os, subprocess, sys, tempfile, time, urllib.request, urllib.error

API = "https://api.elevenlabs.io"
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
AUDIO = os.path.join(ROOT, "Assets", "Chicago", "Resources", "Audio")
LOG = os.path.join(ROOT, "Tools", "voices", "u003_generation_log.json")
ORDER = ["rourke", "lindqvist", "lefty", "eddie", "cop_arrest", "cop"]
ARREST = ("That'll do", "Sensible", "Get lost", "Bribing an officer", "Not tonight, Mercer")
SKIP = {"voice/job/eddie_you_want_something_that_ll_make_a_noise_or_somet"}   # recorded already (voice/eddie_sales)

def key():
    k = os.environ.get("ELEVENLABS_API_KEY", "")
    if not k:
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as h: k = winreg.QueryValueEx(h, "ELEVENLABS_API_KEY")[0]
    return k

def get(path):
    req = urllib.request.Request(API + path, headers={"xi-api-key": key(), "Accept": "application/json"})
    with urllib.request.urlopen(req, timeout=60) as r: return json.load(r)

def usage():
    s = get("/v1/user/subscription")
    now = int(time.time())
    d = get("/v1/usage/character-stats?start_unix=%d000&end_unix=%d000" % (now - 2 * 86400, now))
    return {"subscription_used": s["character_count"], "subscription_limit": s["character_limit"],
            "last_two_days": int(round(sum(float(x) for x in d["usage"]["All"])))}

def tts(voice, text, model):
    body = json.dumps({"text": text, "model_id": model}).encode()
    req = urllib.request.Request(API + "/v1/text-to-speech/%s?output_format=mp3_44100_128" % voice, data=body, method="POST",
        headers={"xi-api-key": key(), "Content-Type": "application/json", "Accept": "audio/mpeg"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return r.read(), r.headers.get("request-id", ""), r.headers.get("x-character-count", "")

def convert(mp3, ogg):
    os.makedirs(os.path.dirname(ogg), exist_ok=True)
    peak = subprocess.run(["ffmpeg", "-hide_banner", "-i", mp3, "-af", "volumedetect", "-f", "null", "-"], capture_output=True, text=True).stderr
    mx = -3.0
    for line in peak.splitlines():
        if "max_volume:" in line: mx = float(line.split("max_volume:")[1].split("dB")[0])
    gain = max(-12.0, min(12.0, -3.0 - mx))
    trim = ("silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.05,"
            "areverse,silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.12,areverse")
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", mp3, "-af", "%s,volume=%.2fdB" % (trim, gain),
        "-ac", "1", "-ar", "44100", "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
    return gain

def rank(l):
    role = "cop_arrest" if l["role"] == "cop" and l["text"].startswith(ARREST) else l["role"]
    return ORDER.index(role)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--credits", type=int, required=True)
    ap.add_argument("--dry", action="store_true")
    a = ap.parse_args()
    script = json.load(open(os.path.join(ROOT, "Tools", "voices", "u003_lines.json"), encoding="utf-8"))
    log = json.load(open(LOG, encoding="utf-8")) if os.path.exists(LOG) else {"model": script["model"], "lines": [], "runs": []}
    todo = [l for l in sorted(script["lines"], key=rank) if l["file"] not in SKIP and not os.path.exists(os.path.join(AUDIO, l["file"] + ".ogg"))]
    try: before = usage()
    except Exception as e: print("usage could not be measured, nothing generated:", type(e).__name__); return 2
    print("before:", before, "| lines to make:", len(todo), "| characters:", sum(len(l["text"]) for l in todo))
    if a.dry: return 0
    billed, made = 0, 0
    for l in todo:
        n = len(l["text"])
        if billed + n > a.credits: print("stopping: the next line would pass the budget"); break
        try: mp3, rid, count = tts(l["voice"], l["text"], script["model"])
        except urllib.error.HTTPError as e: print("request refused:", e.code, l["file"]); break
        cost = int(count) if count.isdigit() else n
        billed += cost
        with tempfile.TemporaryDirectory() as t:
            p = os.path.join(t, "line.mp3"); open(p, "wb").write(mp3)
            gain = convert(p, os.path.join(AUDIO, l["file"] + ".ogg"))
        log["lines"].append({"file": l["file"], "text": l["text"], "page": l["page"], "role": l["role"], "voice": l["voice"], "model": script["model"],
            "characters": n, "billed": cost, "request_id": rid, "gain_db": round(gain, 2), "made": time.strftime("%Y-%m-%d %H:%M UTC", time.gmtime())})
        made += 1
    try: after = usage()
    except Exception: after = None
    log["runs"].append({"before": before, "after": after, "lines": made, "billed": billed, "time": time.strftime("%Y-%m-%d %H:%M UTC", time.gmtime())})
    json.dump(log, open(LOG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print("made", made, "lines, billed", billed, "| after:", after)
    return 0

sys.exit(main())
