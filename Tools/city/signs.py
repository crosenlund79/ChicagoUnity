"""U011: the painted roof lettering of the new places, and the old look's copies of their furniture.   python Tools/city/signs.py [sheet.png]"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path[:0] = [os.path.join(ROOT, "Tools", "art"), HERE]
import u006_pieces as u, u011_pieces as n, venues
from PIL import Image

ART, SPECS = os.path.join(ROOT, "Assets/Chicago/Resources/Art"), os.path.join(ROOT, "Assets/Chicago/Resources/Data/specs.json")
WORDS = {"funeral": "MORROW & DAUGHTER", "gym": "KEOGH'S GYM", "tailor": "T. WEIL", "boarding": "ROOMS", "kits": "KIT'S", "precinct": "POLICE", "arcade": "PENNY ARCADE", "zora": "MADAME ZORA", "league": "CLEAN GOVERNMENT", "fane": "O. FANE",
         "nightcourt": "NIGHT COURT", "bank": "MERCHANTS & DROVERS", "clarion": "THE CLARION", "relief": "RELIEF", "orpheus": "ORPHEUS", "moss": "BOOKS", "harmon": "HARMON WORKS", "dolls": "LITTLE LADY DOLLS", "produce": "PRODUCE", "palace": "MEN 25c",
         "marquis": "MARQUIS OIL", "oldlakes": "OLD LAKES", "tobin": "TOBIN HAULAGE", "unclaimed": "UNCLAIMED FREIGHT", "kitchen": "KITCHEN", "birds": "BIRDS", "smiling": "UMBRELLAS", "exchange": "COATS", "marionettes": "MARIONETTES", "abel": "CLOCKS",
         "samovar": "BLUE SAMOVAR", "lipski": "LIPSKA", "radio": "WLKC", "library": "LIBRARY", "ravenel": "RAVENEL", "aunt_vi": "MRS. AMORY", "toth": "FRIENDLY LOANS", "scalise": "SCALISE DENTAL"}

if __name__ == "__main__":
    specs = json.load(open(SPECS, encoding="utf-8")); made = []
    for v in venues.read():
        t = WORDS.get(v["id"])
        if not t: continue
        w = int(min(190, 20 + len(t) * 14)); k = "signs/v_" + v["id"]
        im = u.sign(t, w, 30, min(20, (w - 14) / len(t) / .66)); im.save(f"{ART}/{k}.png", optimize=True); made.append(im)
        specs[k] = dict(kind="sprite", template_size=[float(im.width), float(im.height)], display_size=[float(w), 30.0], notes=f"U011: {v['name']}, painted roof lettering.")
    for k in n.SIZES:
        im = Image.open(f"{ART}/px/interiors/{k}.png"); im.resize((im.width * 2, im.height * 2), 0).save(f"{ART}/interiors/{k}.png", optimize=True)
    with open(SPECS, "w", encoding="utf-8", newline="") as f: f.write(json.dumps(specs, separators=(",", ":")))
    if len(sys.argv) > 1:
        sheet, x, y = Image.new("RGB", (1300, 420), (70, 70, 70)), 0, 0
        for im in made:
            if x + im.width > 1300: x, y = 0, y + 56
            sheet.paste(im, (x, y), im); x += im.width + 8
        sheet.save(sys.argv[1])
