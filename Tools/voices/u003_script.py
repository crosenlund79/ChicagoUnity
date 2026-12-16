"""U003: the lines to record for Rourke's Lindqvist job, Eddie's Thompson and the beat coppers, read straight from the
game's C# (Simulation/Jobs.cs, JobTalk.cs, Conversations.cs) so the file names match what Talk.VoiceOf looks for:
voice/job/<speaker>_<slug of the page text>. Writes Tools/voices/u003_lines.json. No network."""
import json, re, os
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SIM = os.path.join(ROOT, "Assets", "Chicago", "Simulation")
VOICES = {"rourke": "DiAI4FeM1yynN0W9Ems0", "eddie": "4GYbwpr5Ndt2VxEypJ9o", "cop": "nPczCjzI2devNBz1zQrb",
          # new to the port, cast from existing account voices (never cloned): see Docs/AUDIO.md
          "lindqvist": "osNiFqmi7q2bEwkw5Jz7", "lefty": "pNInz6obpgDQGcFmaJgB"}

def slug(text):
    out, gap = [], False
    for ch in text.lower():
        if "a" <= ch <= "z" or "0" <= ch <= "9":
            if gap and out: out.append("_")
            out.append(ch); gap = False
        else: gap = True
    s = "".join(out)
    return s[:48].rstrip("_") if len(s) > 48 else s

def unescape(s): return s.replace('\\"', '"')
def spoken(page):
    """What is said aloud: the quoted speech of a page that mixes narration in; stage directions in brackets dropped."""
    q = re.findall(r'"([^"]+)"', page)
    text = " ".join(q) if q else page
    return re.sub(r"\s*\([^)]*\)\s*$", "", text).strip()

lines, seen = [], set()
def add(who, page, tone=""):
    page = unescape(page)
    say = spoken(page)
    if not say: return
    f = "voice/job/%s_%s" % (who, slug(page))
    if f in seen: return
    seen.add(f)
    lines.append({"file": f, "role": who, "voice": VOICES[who], "page": page, "text": say, "tone": tone})

jobs = open(os.path.join(SIM, "Jobs.cs"), encoding="utf-8").read()
body = jobs[jobs.index("Lines = new()"):jobs.index("Answers = new()")]
for m in re.finditer(r'\["([a-z_]+)"\]\s*=\s*\("([a-z]+)",\s*"((?:[^"\\]|\\.)*)",\s*"((?:[^"\\]|\\.)*)"\)', body):
    add(m.group(2), m.group(4), m.group(3))
conv = open(os.path.join(SIM, "Conversations.cs"), encoding="utf-8").read()
a = conv.index('case "give_back":'); b = conv.index('case "ammo":', a)
for m in re.finditer(r'P\("eddie", \$?"((?:[^"\\]|\\.)*)"', conv[a:b]):
    add("eddie", m.group(1).replace("{D(back)}", "$4.00"))
talk = open(os.path.join(SIM, "JobTalk.cs"), encoding="utf-8").read()
for m in re.finditer(r'\$?"((?:[^"\\]|\\.)*\\"(?:[^"\\]|\\.)*)"', talk[talk.index("Page Beat("):]):
    add("cop", m.group(1))
json.dump({"model": "eleven_multilingual_v2", "lines": lines}, open(os.path.join(ROOT, "Tools", "voices", "u003_lines.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
from collections import Counter
c = Counter()
for l in lines: c[l["role"]] += len(l["text"])
print(len(lines), "lines", dict(c), "characters", sum(c.values()))
