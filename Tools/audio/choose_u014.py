"""U014: ranks the takes the audition measured: python choose_u014.py <audition json>... ; score(name row) is used by master_u014.py too."""
import json, pathlib, runpy, sys

HERE = pathlib.Path(__file__).resolve().parent
PLAN = {p["name"]: p for p in runpy.run_path(str(HERE / "u014_plan.py"))["PLAN"]}


def score(p, m):
    s = m["clap"] - .5 * max(0, m["rival"] - m["clap"])
    if m["peak"] < -14: s -= .15 + .01 * (-14 - m["peak"])      # hardly there: noise would come up with it
    if p["loop"]:
        s -= .06 * max(0, m["wander"] - 1.2) + .05 * max(0, m["seam"] - 1.6) + .04 * max(0, m["drift"] - 1.5)
    else:
        if p["seconds"] <= 1.2: s -= .06 * max(0, m["events"] - 2)
        if m["low"] > .93 and not p["name"].startswith("vehicles/crash"): s -= .15   # all boom, nothing to hear on small speakers
        s -= .1 * max(0, m["lead"] - .15)
    return round(s, 3)


def ranked(name, rows):
    return sorted(rows, key=lambda m: -score(PLAN[name], m))


if __name__ == "__main__":
    heard = {}
    for f in sys.argv[1:]: heard.update(json.load(open(f)))
    for name, rows in heard.items():
        p = PLAN[name]; r = ranked(name, rows); best = [(m["take"], score(p, m)) for m in r]
        kept = best[:p["keep"]]; worst = min((s for _, s in kept), default=0)
        print(f"{'WEAK ' if worst < .25 else '     '}{name:32} {' '.join(f'{t}:{s:.2f}' for t, s in best)}  | " + " ".join(f"[pk{m['peak']} ev{m['events']} lo{m['low']} hi{m['high']}]" for m in r[:p["keep"]]))
