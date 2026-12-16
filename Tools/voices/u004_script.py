"""U004: builds Tools/voices/u004_lines.json - the lines worth a voice in U004, in priority order, each with the exact
voice ID it is cast to (the project's own voices, or ElevenLabs' premade library; never another project's voices).

    python -I Tools/voices/u004_script.py

The file names follow the game's lookups: poker table talk voice/poker/<line id> (PokerTalk.AudioName); Leo's calls
voice/gaming/<id>; newsboys voice/news/<slug>; street scenes, onlookers and the Owl's host voice/street/<slug>; Doc
Pettibone and the beat copper voice/job/<speaker>_<slug> (Talk.VoiceOf). <slug> is Talk.Slug."""
import json, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SIM = os.path.join(ROOT, "Assets", "Chicago", "Simulation")

V = {  # cast: exact voice IDs
    "irv": "pqHfZKP75CvOlQylNhV4",      # Bill - wise, mature (the careful old man)
    "red": "N2lVS1w4EtoT3dr4eOWO",      # Callum - husky (the docker with a temper)
    "pete": "iP95p4xoKVk53GoZ742B",     # Chris - charming (Lucky Pete)
    "moe": "CwhRBWXzGAHq8TQ4Fs17",      # Roger - laid-back (Moe's dry remarks)
    "frankie": "cjVigY5qzO86Huf0OWal",  # Eric - smooth (Frankie Dunn)
    "leo": "IGRoDkfYV2Frq7Ly0PRu",      # Maxim - accented English (Leo Varga, croupier)
    "newsboy": "bIHbv24MWmeRgasZH58o",  # Will - the original's newsboy voice
    "augie": "vdrfprs7rlxmbCHQ3A06",    # Augie (the project's own)
    "cop": "nPczCjzI2devNBz1zQrb",      # Brian - the beat copper, as U003
    "lefty": "pNInz6obpgDQGcFmaJgB",    # Adam - Lefty Moran, as U003
    "doc": "JBFqnCBsd6RMkjVDRZzb",      # George - warm storyteller (Doc Pettibone)
    "worker": "N2lVS1w4EtoT3dr4eOWO", "gent": "iP95p4xoKVk53GoZ742B", "old": "pqHfZKP75CvOlQylNhV4", "drunk": "CwhRBWXzGAHq8TQ4Fs17",
    "lady": "EXAVITQu4vr4xnSDxMaL", "older_lady": "XrExE9yKIg1WjnnlVkGX", "girl": "cgSgspJ2msm6clMCkdW9", "boy": "bIHbv24MWmeRgasZH58o",
}

def slug(text):
    out, gap = [], False
    for ch in text.lower():
        if "a" <= ch <= "z" or "0" <= ch <= "9":
            if gap and out: out.append("_")
            out.append(ch); gap = False
        else: gap = True
    s = "".join(out)
    return s[:48].rstrip("_") if len(s) > 48 else s

lines = []
def add(file, text, voice, role, prio):
    if any(l["file"] == file for l in lines): return
    lines.append({"file": file, "text": text, "voice": V[voice], "cast": voice, "role": role, "priority": prio})

# 1. the card table: every line PokerTalk can say
src = open(os.path.join(SIM, "PokerTalk.cs"), encoding="utf-8").read()
for lid, text in re.findall(r'new Line\("([a-z]+_[a-z]+_\d)", "([^"]+)"', src):
    add("voice/poker/" + lid, text, lid.split("_")[0], "poker", 1)
# 2. Leo at the wheel
add("voice/gaming/leo_bets", "Place your bets, ladies and gentlemen.", "leo", "croupier", 1)
add("voice/gaming/leo_nomore", "No more bets.", "leo", "croupier", 1)
# 3. Doc Pettibone (whole pages, as Talk.VoiceOf looks them up)
for t in ["Up on the table. Let's see what they did to you this time.",
          "There. The holes are closed. The scrapes you can sleep off - I'm not charging a man for a scraped knee.",
          "Hold still... there. All of it, head to foot. Same thing I tell a bulldog: no running for a week. You won't listen either.",
          "Lie down before you fall down. Now. Don't argue with me, I've put down bigger animals than you."]:
    add("voice/job/pettibone_" + slug(t), t, "doc", "medical", 2)
# 4. the three beat-copper lines U003 left unrecorded (whole page text, quotes and all)
for t in ['"Much obliged. I\'m a little short-sighted at night."', '"Short this week? So\'s my eyesight, Mercer."', '"Next week it\'s a little more. Coal\'s gone up."']:
    add("voice/job/cop_" + slug(t), t.strip('"'), "cop", "cop", 2)
# 5. the newsboys' calls
news = open(os.path.join(SIM, "Newspaper.cs"), encoding="utf-8").read()
for call in sorted(set(re.findall(r'"((?:Extra|Paper)! [^"{}]+)"', news))):
    add("voice/news/" + slug(call), call, "newsboy", "newsboy", 3)
# 6. the Owl's host, and Lefty about his car
for t in ["Evening.", "What'll it be?", "The usual?", "Evening, folks. Table by the band?", "Coats on the rack, gents.", "Last call, folks. Drink up."]:
    add("voice/street/" + slug(t), t, "augie", "owl", 3)
for t in ["Hey! HEY! That's my car!", "That's my car, Mercer! You're a dead man!"]:
    add("voice/street/" + slug(t), t, "lefty", "lefty", 3)
# 7. onlookers
shouts = {"Fight! Fight!": "boy", "Hey! Somebody get a cop!": "lady", "Go on, give it to him!": "worker", "Ooh!": "girl", "Right in the kisser!": "gent",
          "Hit him back!": "worker", "That's the stuff!": "gent", "Down he goes!": "worker", "Somebody get a doctor.": "older_lady",
          "Get down!": "gent", "Somebody's shooting!": "lady", "Get inside!": "older_lady", "Somebody call an ambulance!": "lady",
          "They got him!": "boy", "What'd he do?": "girl"}
for t, who in shouts.items():
    add("voice/street/" + slug(t), t, who, "onlooker", 4)
# 8. street scenes: the calls that carry (vendors, the preacher, the drunk, the quarrel)
scene = {"Shine, mister? Nickel a shine!": "boy", "Shine 'em up! Best shine on the avenue!": "boy", "Carnations! Carnations for your best girl!": "older_lady",
         "A dime a bloom! Make her smile tonight!": "older_lady", "Brothers! The saloon is the devil's own parlour!": "old", "Says you, pal!": "worker",
         "Every bottle in this city is a widow's tear!": "old", "Then pour me a tear, preacher!": "worker", "Rags! Here, Rags!": "boy",
         "Find the lady, find the lady. Every one a winner.": "gent", "My wallet! Stop! Stop, thief!": "gent", "Mister? A dime for a cup of coffee?": "worker",
         "You said eight o'clock, Harold. Eight!": "lady", "The streetcar, Dot. The streetcar broke down.": "gent", "Dot! Dorothy, wait!": "gent",
         "Move along, you. No loitering on my beat.": "cop", "All right, Caruso. Home with you.": "cop", "That's thirty cents, mister.": "worker",
         "Thirty! For four blocks?": "gent", "This here's my corner!": "boy", "Says who?": "boy"}
for t, who in scene.items():
    add("voice/street/" + slug(t), t, who, "scene", 5)

json.dump({"model": "eleven_multilingual_v2", "lines": lines}, open(os.path.join(ROOT, "Tools", "voices", "u004_lines.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
total = sum(len(l["text"]) for l in lines)
print(len(lines), "lines,", total, "characters")
for p in sorted(set(l["priority"] for l in lines)): print(" priority", p, sum(len(l["text"]) for l in lines if l["priority"] == p), "characters")
