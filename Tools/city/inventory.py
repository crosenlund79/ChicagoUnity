"""U011: writes Docs/POI_U011.md from Data/venues.txt and Data/affairs.txt.   python Tools/city/inventory.py"""
import os, re
import venues

DOC = os.path.join(venues.ROOT, "Docs", "POI_U011.md")
QUARTERS = [("riverside", "Riverside Ward"), ("halloran", "Halloran Square"), ("yards", "Riverfront Yards"), ("market", "Canal Market"), ("terrace", "Lincoln Terrace")]
BEFORE = {
    "riverside": ["The Copper Owl", "The Back Room (Augie's card room)", "The Gaming Room", "Sal's barber shop", "Novak's Grocery", "Lindqvist Hardware", "Marlowe Flats (Danny's home)", "Doc Pettibone's animal hospital", "Local 9's hall",
                  "Ald. Quilty's ward office", "Doyle's Garage", "The Back Number (speakeasy)", "The Starch Room (speakeasy)", "The Top Cushion (speakeasy)", "Hotel Marlowe"],
    "halloran": ["Ald. Doran's ward office", "City Hall", "The Regulars' Club", "The Evening Ledger", "St. Brendan's", "Halloran Drugs", "Kowalski Bakery", "Rosie's Cafe", "The Bijou (Mr. Feeney)"],
    "yards": ["North Branch Freight", "Dutch's Night Lunch", "Polk's yard", "Union Transit", "Keeler Cold Storage", "Solberg Storage", "The customs shed", "The Anchor", "Brennan Coal & Ice"],
    "market": ["Canal Market Hall", "The Golden Lantern", "Feld's pawnshop", "Hotel Bohemia", "Sokol Hall", "Canal Street Baths", "Rubin's", "Novotny's", "Dvorak's Bakery", "Market Street Garage", "St. Casimir's"],
    "terrace": ["The Belvedere", "Paradise Ballroom", "The Hothouse (speakeasy)", "Greenlawn Cemetery", "Chez Antoine", "The Silver Slipper", "The Lakeside florist", "The motor livery"],
    "under": ["The subway", "The sewers", "The freight tunnel"],
}
FOUND = {"map": "on every map from the start", "sign": "put on the map when Danny comes past its sign, hears of it or goes in", "word": "on no map until somebody tells him of it or he goes in"}


def names():
    out = {}
    for l in open(os.path.join(venues.DATA, "affairs.txt"), encoding="utf-8"):
        if l.startswith("= ") and not l.startswith("= +"):
            p = [x.strip() for x in l[2:].split("|")]; out[p[0]] = p[1]
    return out


def clock(s):
    a, b = map(float, s.split("-"))
    if b - a >= 24: return "always open"
    def t(h):
        h %= 24; m = round(h % 1 * 60); k = int(h)
        return "midnight" if k == 0 and not m else "noon" if k == 12 and not m else f"{(k - 1) % 12 + 1}{f':{m:02}' if m else ''} {'am' if k < 12 else 'pm'}"
    return f"{t(a)} to {t(b)}"


def main():
    all_, who = venues.read(), names()
    n, m = sum(map(len, BEFORE.values())), len(all_)
    o = [f"""# U011: places of interest

Made by `Tools/city/inventory.py` from the game's own data (`Resources/Data/venues.txt`, `Resources/Data/affairs.txt`). Change those and run it again.

## The count

| | Before (U010.5) | New in U011 | Now |
| --- | ---: | ---: | ---: |"""]
    for q, name in QUARTERS:
        k = sum(v["q"] == q for v in all_); o.append(f"| {name} | {len(BEFORE[q])} | {k} | {len(BEFORE[q]) + k} |")
    o += [f"| Under the streets | {len(BEFORE['under'])} | 0 | {len(BEFORE['under'])} |", f"| **Together** | **{n}** | **{m}** | **{n + m}** (+{100 * m / n:.1f} %) |", f"""
**What counts:** a place Danny can go into or use, with a purpose of its own: a service, a person worth talking to, work, a story, information, or something to do.

**What does not:** more floors of one building, ordinary flats, stair halls and nameless shops with stock talk, scenery, street lamps, telephone booths, manholes, police posts, shut doors, and the same place twice. The subway's stations, the sewers' and the tunnel's shafts count once for each network.

**The count before** is generous on purpose: where it was arguable (a shop with little to it, a church that is only open), it was counted, because a higher starting number makes doubling harder. A strict count would be nearer 40. None of the 55 was taken away or counted again; the ordinary rooms that the new places replaced were never in it.

The smoke run (`-smoke <folder> u011`, `u011doors1` to `4`) goes into every new place by its street door, checks that everybody in it can be reached and answers, and goes out again.

### The 55 from before
"""]
    for q, name in QUARTERS + [("under", "Under the streets")]: o.append(f"- **{name}:** {', '.join(BEFORE[q])}.")
    o.append("\n## The new places\n")
    for q, name in QUARTERS:
        o.append(f"### {name}\n")
        for v in (v for v in all_ if v["q"] == q):
            people = []
            for p in v["p"]:
                w = who.get(p[0][0].split("@")[0], p[0][0]); h = f" ({clock(p[1])})" if len(p) > 1 and p[1] else ""
                if w + h not in people: people.append(w + h)
            o += [f"**{v['name']}** (`{v['id']}`, {v['kind']})  ", f"{v['d']}", "",
                  f"- For: {v['w']}", f"- Open: {clock(v['hours'])}", f"- People: {', '.join(people) or 'nobody; it is a place to use'}", f"- Connections: {v['c']}", f"- Influence: {v['i']}", f"- Map: {FOUND[v['found']]}", ""]
    o.append("""## Stories that can be played now

Eight, each with a beginning, turns, more than one end, and an end of its own if Danny leaves it once it has begun. One he hasn't come into waits for him.

| Story | Begins with | Ways it can end |
| --- | --- | --- |
| Nobody's Handwriting | Ezra Morrow | Corrigan gives himself up; Sergeant Riley or Officer Hollis is told; the Clarion prints it; Danny takes Corrigan's fifty dollars; Morrow goes alone |
| The Price of a Ward | June Halloway | Strand is told and gives the money back; the Clarion prints it; it is sold to Alderman Quilty; the Clarion finds it alone |
| The Fifth Round | Packy Keogh | Joey fights; lies down; leaves town; nobody reaches him in time |
| Negatives | Adele Winter | The judge gets his plates; Silas Crane buys them; the judge resigns by himself. The plates are bought, taken or forced |
| Four Cuts | Rose Kowalczyk | Settled through Harmon, through Rose, or because no trucks came; broken at the gate, for a bribe, or because nobody stopped it |
| Queer Money | Avery Pike | The Treasury is told, with or without a word for the old man; his sister's papers are got back; Danny buys in; the Treasury finds it alone |
| Somebody Pays for the Coal | Sister Benedicta | The secret is kept, sold, or told to the one person who should know; it is never found out |
| The Widow's Note | Nell Dunphy | Krantz tears it up; Crane is squeezed or exposed; Danny pays; Danny is paid not to notice; she signs |

They touch each other: Krantz tears up the widow's note at once if Danny has kept his secret about the coal; a judge who got his plates back clears Danny's record; what Corrigan does decides whether he is ever met again; the strike's trucks can be stopped by Tobin, by money, by fear, or by Leon Sobczak's boxcar in the old freight yard.

Smaller ones: the bonus marcher's men, Whisper's letter to Duluth, Baby Lou's chance on the radio, the gold brick, the unclaimed boxes and the picture in one of them, the dolls for Toronto, the ventriloquist's legs, the line at the bank, the shopkeepers' vote, the canary and whom it is given to.

## Openings for later stories (not canon)

No approved material of the separate Chicago 1932 narrative project could be found on this machine, in the repositories or in the linked documents when this was made. So these people have a place, a manner, some hours and a beginning, and **nothing about their past is settled**. The talk only hints that there is something to tell.

| For | Who and where, for now | Left open |
| --- | --- | --- |
| The weird mortician | Ezra Morrow and Lenore, Morrow & Daughter; the morgue, Greenlawn | What he knew of Danny's father |
| The escort who is in love with Danny | Adele Winter: the chess club, Miss Hale's night school, No. 8 | How far it goes, and what she does after the certificate |
| The drunk, corrupt policeman | Det. Sgt. Corrigan: the precinct, the morgue, Kit's, the Woodshed | What comes after the badge |
| Danny's former girlfriend | Kit Dolan's shop on Pruitt Street | Why she left, what happened in Detroit, what she told his mother |
| Danny's mother | Margaret Mercer, her flat and the Kitchen | What his father did, what she promised not to say, the picture missing from the wall |
| Rourke's grown daughter | Eileen Rourke: the Van Doren relief fund, the Calumet Club | Whether anything comes of it. It is optional: not walking with her costs nothing |

## Fact and fiction

**The calendar.** The game's first night is a Friday. U011 takes it for **Friday, December 2, 1932**. That is this milestone's decision, made so that the winter's news can fall on its days.

**True** (reported in the game as news, talk or old newspapers; none of these people is met):

- Al Capone left Chicago from Dearborn Station on May 3, 1932, and entered the Atlanta penitentiary the next day.
- The House voted 272 to 144 for repeal on December 5, 1932, six votes short of two-thirds.
- Hunger marchers, about 3,000, paraded in Washington on December 6.
- France did not pay its war debt on December 15; Britain did.
- Frank Nitti was shot on December 19, 1932, by detectives of Mayor Cermak's detail, Harry Lang and Harry Miller. He lived. What happened in the room was disputed, and the game's paper says only what the police said first.
- A Greek court refused to send back Samuel Insull on December 27, 1932.
- Anton Cermak beat William Hale Thompson in April 1931. Eliot Ness worked for the Prohibition Bureau in Chicago. Chicago's teachers were paid in scrip or not at all. There were runs on Chicago's banks in June 1932. Veterans were driven out of Washington in July 1932. A doctor could prescribe a pint of whiskey every ten days.

**From general knowledge, not checked against a source for this milestone:** Johnny Torrio living in New York, Bugs Moran's decline after 1929, the price of Dean O'Banion's coffin, the number of unemployed in Chicago, Barney Ross as a coming fighter, the Supreme Court battles over Joyce's "Ulysses" still being before a judge, and Gus Winkler being looked for.

**Made up:** every place, every other person, every bank, newspaper, radio station and alderman in the game, and everything they do. The old city hall's "Mayor Dunleavy" is taken to be a former mayor whom people still call Mayor, since Cermak held the office in 1932.
""")
    text = "\n".join(o)
    text = text.replace("the Supreme Court battles over Joyce's \"Ulysses\" still being before a judge", "the court case over Joyce's \"Ulysses\"").replace("the old freight yard", "the freight yard")
    with open(DOC, "w", encoding="utf-8", newline="\n") as f: f.write(text.rstrip() + "\n")
    print(DOC, n, m, n + m)


if __name__ == "__main__": main()
