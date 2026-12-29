"""U015: the voices of the lenders, their callers, the foreman and the people come upon in the street, with ElevenLabs text to speech.

  python Tools/voices/u015_voices.py --dry            what would be made, and the balance
  python Tools/voices/u015_voices.py --credits 5000   makes what is missing, never past that many characters

Pages come out of Data/affairs.txt and LivingTalk.cs (only what is said aloud is read; the file is named after the whole page, as Talk
looks it up); street lines out of Game.Encounters.cs and Game.Living.cs. Same model and processing as U004. The key is never printed."""
import argparse, concurrent.futures, json, os, re, tempfile, threading, urllib.error
HERE = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(HERE, "generate_u004.py"), encoding="utf-8").read().split("def rank(")[0], "u004", "exec"), globals())
LOG = os.path.join(HERE, "u015_generation_log.json")
GAME = os.path.join(ROOT, "Assets", "Chicago")
MODEL = "eleven_multilingual_v2"
VOICE = {"vi": "XrExE9yKIg1WjnnlVkGX", "ferdy": "cjVigY5qzO86Huf0OWal", "toth": "IGRoDkfYV2Frq7Ly0PRu", "imre": "bIHbv24MWmeRgasZH58o", "scalise": "JBFqnCBsd6RMkjVDRZzb", "ox": "N2lVS1w4EtoT3dr4eOWO", "foreman": "pqHfZKP75CvOlQylNhV4",
         "older": "pqHfZKP75CvOlQylNhV4", "one": "N2lVS1w4EtoT3dr4eOWO", "cop": "nPczCjzI2devNBz1zQrb", "bailiff": "CwhRBWXzGAHq8TQ4Fs17", "feet": "N2lVS1w4EtoT3dr4eOWO", "caller": "cjVigY5qzO86Huf0OWal", "keeper": "pqHfZKP75CvOlQylNhV4", "man": "iP95p4xoKVk53GoZ742B"}


def slug(text):
    return re.sub(r"[^a-z0-9]+", "_", text.lower()).strip("_")[:48].rstrip("_")


def said(page):
    """What is between the quotation marks, a breath where the page goes on about something else."""
    return " ... ".join(q.strip() for q in re.findall(r'"([^"]+)"', page))


def lines():
    out = {}
    def add(file, text, who):
        if text: out.setdefault(file, dict(file=file, text=text, who=who, voice=VOICE[who]))
    who = None
    for l in open(os.path.join(GAME, "Resources/Data/affairs.txt"), encoding="utf-8"):
        l = l.strip()
        if l.startswith("="): who = l[1:].split("|")[0].strip()
        elif l.startswith("*") and who in ("vi", "ferdy", "toth", "imre", "scalise", "ox"):
            for page in l.split("|", 1)[1].split(" // "): add(f"voice/job/{who}_{slug(page)}", said(page), who)
    talk = open(os.path.join(GAME, "Simulation/LivingTalk.cs"), encoding="utf-8").read()
    for page in re.findall(r'"((?:[^"\\]|\\.)*)"', talk[talk.index("Page Foreman("):]):
        page = page.replace('\\"', '"')
        if '"' in page: add("voice/job/foreman_" + slug(page), said(page), "foreman")
    street = "".join(open(os.path.join(GAME, "Game/Core", f), encoding="utf-8").read() for f in ("Game.Encounters.cs", "Game.Living.cs"))
    for role, text in re.findall(r'Aloud\((?:e\["(\w+)"\]|ox), "([^"]+)"\)', street): add("voice/street/" + slug(text), text, role or "ox")
    for text in ("Nobody said there'd be a man here. Move along, will you?", "That's a lot to be carrying about. I'll take half the weight.", "That looks heavy. Give it here."):
        assert text in street, text
        add("voice/street/" + slug(text), text, "man")
    return list(out.values())


def main():
    a = argparse.ArgumentParser(); a.add_argument("--credits", type=int, default=0); a.add_argument("--dry", action="store_true"); a = a.parse_args()
    todo = [l for l in lines() if not os.path.exists(os.path.join(AUDIO, l["file"] + ".ogg"))]
    before = usage(); need = sum(len(l["text"]) for l in todo)
    print("before", before, "| lines", len(todo), "| characters", need)
    if a.dry: [print("  ", l["who"], "|", l["text"][:110]) for l in todo]; return
    if need > a.credits or before["subscription_used"] + need > before["subscription_limit"]: raise SystemExit("that would pass the budget: nothing made")
    log = json.load(open(LOG, encoding="utf-8")) if os.path.exists(LOG) else []; lock = threading.Lock()
    def one(l):
        try: mp3, rid, count = tts(l["voice"], l["text"], MODEL)
        except urllib.error.HTTPError as e: return f"{l['file']}: refused {e.code}"
        with tempfile.TemporaryDirectory() as t:
            p = os.path.join(t, "line.mp3"); open(p, "wb").write(mp3); convert(p, os.path.join(AUDIO, l["file"] + ".ogg"))
        with lock: log.append({**l, "model": MODEL, "billed": int(count) if count.isdigit() else len(l["text"])})
    with concurrent.futures.ThreadPoolExecutor(4) as pool: bad = [b for b in pool.map(one, todo) if b]
    json.dump(log, open(LOG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print("made", len(todo) - len(bad), "| failed", bad[:5], "| after", usage())


main()
