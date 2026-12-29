# Chicago, 1932 in Unity: where it stands

Reference: the Godot game (DudeThatsMyCar, `claude/chicago-good-night-build`, commit `4e0a402`), never changed.
Faithful first, better second.

## U015: The City Never Sleeps

Life that goes on without Mercer, and none of it a quest (`Docs/LIVING_CITY_U015.md`, `Docs/PLAYTEST_U015.md`).

- **Work** (`Simulation/Livelihood.cs`): nine kinds from twenty-odd people, asked for in talk, a line on the screen, pay that tires.
- **Debts** (`Simulation/Debts.cs`): four lenders, their callers, twelve customers; a night at a time, with or without him.
- **Encounters** (`Simulation/Encounters.cs`): eight things to come upon, rarely; what he saw can be sold, or told.
- **Houses that change** (`Simulation/Properties.cs`, `World/LotView.cs`): six of them, from standing to rubble to something else.
- **Tools**: a City Life section. `-smoke <folder> u015rules|u015lots|u015work|u015enc|u015look` checks it.

## U014: The Sound of Chicago

The effects made anew, sounds that have a place, and the cheat menu for everybody (`Docs/AUDIO.md`, `Docs/PLAYTEST_U014.md`).

- **178 new sounds** (417 recordings) from ElevenLabs for cars, blows, falls, shots, steps, doors, games, trains, work and menus.
  Music, voices and weather are the ones there were.
- **Steam Audio** (`Audio/Acoustics.cs`): direction, distance, what is behind a wall, and the echo of the place Danny is in.
- **Cars** (`Audio/CarAudio.cs`): four engines, each blended from five loops by revs and load; gears, damage, tyres, skids, pass-bys;
  collisions by strength and by what was struck. A driver kept standing sounds the horn.
- **People** (`Audio/BodyAudio.cs`): pain, dying, falls and steps by surface.
- **Volumes** for vehicles, weather and menus beside the ones there were, and a switch for headphones.
- **The journal** says where a job begins and where it goes on: who, building, floor, street, district, hours, how far; F tracks, M shows it.
- **The cheat menu** opens from Options and with F10 in every build. This is permanent (`CLAUDE.md`).
- `-smoke <folder> u014` checks it and records what the game sounds like.

## U013: Quest Framework & Journal

A quest system in data, a journal to follow it in, and eight pilot missions (`Docs/QUESTS.md`, `Docs/QUEST_CATALOGUE.md`, `Docs/PLAYTEST_U013.md`).

- **Quests** (`Resources/Data/quests.txt`, `Simulation/Quests.cs`): storylines, alternative prerequisites, steps (some optional, some done
  by themselves), several outcomes, windows, deadlines, repeatable jobs, greetings and headlines that follow. They build on U011's
  conditions and effects, which gained `or`, other quests and where Danny is. The older stories and jobs are untouched.
- **The validator** (`Simulation/QuestCheck.cs`): references, circles, unreachable and incompatible, dead ends, undocumented exclusions.
  It runs in the Editor on import, from the tools and before every build, which it can refuse.
- **The catalogue** (`Simulation/QuestBook.cs`, `Editor/QuestTools.cs`): words and Mermaid diagrams written from the same data.
- **The journal** (`UI/Journal.cs`): an open notebook. Active, completed and failed work by storyline; steps, people, places, known
  reward, chapters; tracking; to the atlas and back. All older work stands in it too.
- **Cards** (`UI/Hud.cs`) for new, next, settled and failed; the atlas marks every open place of a quest.
- **Eight pilots**, provisional: The Mercer Family, A Man of the People, Corruption Leech, Political Squeeze, two each.
- **Developer tools**: a Quests section. `-smoke <folder> u013` plays every quest to every outcome.

## U012: The People of Chicago

Morten's U011 notes, and the MC001 designer brought into the game (`Docs/PLAYTEST_U012.md`).

- **Bodies** (`Combat/Bodies.cs`, `Core/Game.Bodies.cs`): everybody killed leaves a body that stays where it fell, in the save too,
  until it is taken away. Witnesses scatter and one fetches the police. An officer comes to look, and two coroner's men carry the
  body off; at night the coroner takes what lies in the open. Danny can search a body once (cash, cartridges, things, hot if the body
  was found) and drag it to a trunk, the river, an ash can or barrel, or a grave. Whoever sees him calls the police. Drowned and
  binned bodies may be found later, and the heat rises.
- **A policeman killed** sets off a four-minute manhunt: every officer near comes, the squads are sent at once, and nobody looks the
  other way (`Law/Police.cs`).
- **The carjack**: Danny steps to the door, hauls the driver out and throws him down backwards. The driver rolls, gets up and runs
  (`Game.Crime.cs`, `Person.Tumble`).
- **Cars strike**: every moving car hurts whoever is in its road, by speed (trucks harder). Slow ones push (`Vehicles/Car.cs`, `Person.Bumped`).
- **Inventory** on I (`UI/InventoryScreen.cs`): money, guns, story things, goods with origin, value and heat, and throwing away.
- **The controls card** closes with Esc or a click, and comes back on F1 or from the pause menu.
- **The fallen** are drawn at 85 %, and the blood pools under the torso.
- **The Character Studio** (`Characters/Designer/Studio.cs`, opened over the title): create citizens with roles, frequency and
  on/off; give the named characters a new look and restore it; manage, import and export. Build and face (height, girth, shoulders,
  legs, head, jaw, nose, ears, brow) and 15 ready-made people go beyond MC001's five figures (`Characters/Runtime/Profiles.cs`).
- **3D to pixels** (`Game/Actors/Roster.cs`): citizens and named looks are drawn once by `PixelFigure` into the game's four sheets,
  cached as PNGs, and handed to `Art` as if shipped. Every figure chosen by its look may be a citizen. File format 3; U011 saves load.
- `-smoke <folder> u012` checks all of it.

## U011: The City Has a Price

- **57 new places**, 55 before, 112 now: `Docs/POI_U011.md` lists them and says what was counted. `Resources/Data/venues.txt` is the rooms,
  hours and people; `Game/Core/Venues.cs` puts them into houses that had nothing in them, before the streets are widened.
  `python Tools/city/venues.py out.png` draws them and checks doors, overlaps and reach; `Tools/city/signs.py` letters their roofs.
- **The script** (`Resources/Data/affairs.txt`, `Simulation/Affairs.cs`): what the new people say, eight stories, what the city does by
  itself night after night, and the headlines. Conditions and effects use the ledgers that were there: memories, respect, heat,
  trust, weight, Mercer's influence. A story starts its clock when Danny has come into it and ends without him if he stays away.
- **Hours**: most places shut; people keep hours, and some keep them in two places.
- **The map** (`CityMap.cs`, `MapPlaces.cs`): five drawers in the index; new places show from near, or at any distance with their
  drawer out; places without a sign only when Danny knows of them. The little map follows the same rule.
- **The calendar**: night 1 is taken for Friday, December 2, 1932, so that the real winter's news falls on its days.
- `-smoke <folder> u011` (count, every talk, every story by every road, the paper, map, older saves) and `u011doors1` to `4` (in and out
  of each place on foot).

## U010.5: Streets, Stories & Developer Tools

- **E means what one would expect** (`Game.Interaction.cs`): work of the story first, then people, cars and doors, then things, and
  a seat last. Ctrl and the wheel (or Q) choose another; the choice holds while it is in reach. Seated, Danny can order, talk and play.
- **Doyle's** (`Simulation/Garage.cs`, `Game.Garage.cs`): a mechanic who drives out and mends Danny's car in the street, a tow
  truck for a wreck, a price by the damage, a tab with consequences. Always the same car, never a new one.
- **Telephones** (`Phones.cs`, `Game.Phones.cs`, `PhoneTalk.cs`): booths, walls and desks; whom to ring is a list that can grow.
- **The fire engine goes home** (`World/StreetWorks.cs`): it waits for a gap, backs out, goes round, and is never taken away in view.
- **The way** (`Guide.cs`, `Hud.cs`): the arrow points straight at the place, or at the stairs first. The little map has a zoom of its own.
- **Four hidden speakeasies** (`Speakeasies.cs`, `Game.Night.cs`, `NightTalk.cs`) and **bands that play** (`Interiors/Band.cs`),
  there and at the Copper Owl and the Paradise.
- **Cars**: smaller bits of glass and paint that fly the right way and lie a while (`CarFx.cs`); starter, gears, brakes, tyres, knocks,
  wrecks and fire to be heard (`CarAudio.cs`). The cars' size is unchanged.
- **Developer Tools**, F10 with `-dev`: `Docs/DEVELOPER_TOOLS.md`.
- `-smoke <folder> u0105`, `u0105streets` and `u0105night` check all this. With `-batchmode` (no display) the pictures are drawn
  into a texture (`SmokePicture.cs`). Older saves beside the run's folder are loaded, `u010-save.json` among them.

## U010: The Reckoning

No new systems; what U001-U009 have, put right where reading and running it showed a fault. No human playtest yet.

- Working for himself, Danny owes Rourke no nightly envelope (`Boss.Quits`); before, collectors emptied his pockets.
- Goods an associate puts away are kept at that place and can be asked for (`u9_b_fetch`); an associate let go leaves nothing
  hanging; hiring, dropped protection and returned freight can't be repeated in one night for influence or money.
- `Vehicles/CarRiders.cs`: who sits in a car. `Life/YardTrain.cs`: the freight train. `Tools/art/u010_pieces.py`: the harbor's
  trucks (`freight_truck`) and the yard engine.
- `-smoke <folder> u010` checks these and loads `u005-`, `u007-`, `u0085-` and `u009-save.json` lying beside the run's folder.

## U009: The City Is Ours

- The harbor: `Simulation/Harbor.cs` (ships, cargo, crates), `Game/Core/HarborMap.cs` (where it stands), `Game.Harbor.cs`
  (what one sees and does); floors from `Tools/map/harbor.py`, the tunnel's new end from `Tools/map/below.py`.
- Organizations, territory and businesses: `Organizations.cs`; on the street `Game.Turf.cs`; on the map (T) `CityMap.Turf.cs`.
- Danny's influence, people and standing with Rourke: `Mercer.cs`; their talk `HarborTalk.cs`; the journal's fourth page.
- `-smoke <folder> u009` plays scenarios A-K of the brief; it loads `u0085-save.json` when that lies beside the run's folder.

## U008.5: The Visual Overhaul

The look the owner chose in the visual lab (`crosenlund79/ChicagoVisualLab` v0.3.1, read only), in the whole game. Buildings,
roads, floors and the ground stay painted; the people, the furniture and small props, and the cars' small hard parts are pixel
art, all at the lab's scale (one art pixel = 600/540 map pixels). `Core/Visuals.cs` holds the look.

- **People** (`Editor/Baker/`, `Tools/art/pixel_people.py`, `Actors/Person.cs`): the lab's port of the original's figure baker,
  extended to every outfit of `bake.gd` and the game's recoloured figures, baked straight down (the lab's "character mode 4")
  and finished as the lab's pixel art: 49 figures, each with 10 poses (standing, 8 steps of a walk, seated) in 16 directions;
  the .45 held out (9 x 16) for the armed ones and the Thompson for Danny; lying down. The Bird has a figure of her own (she was
  the one painted figure). Everything drawn over the frames is as before: running, sitting, cards, carrying, stairs, the
  gestures, a smoker's cigarette, the two layers indoors.
- **Furniture and props** (`Tools/art/pixel_props.py`, `propkit.py`): 124 kinds, 94 indoors and 30 in the street, modelled
  part by part and drawn as the lab's pixel art over the painted silhouettes. Their places, collisions, seats and uses are
  the same data as before; the picture is drawn at its own art-pixel size, its outline just outside the old picture.
  Floors, stairs, doors, columns, pipes, signs with lettering and the large street structures stay painted.
- **Cars** (`Tools/art/hybrid_cars.py`, `carkit.py`, `Vehicles/CarDetails.cs`): the lab's hybrid (vehicle mode 8). The
  painted body turns smoothly as ever; over it a pixel sheet of the car's chrome, glass, lamps, tyres and signs in 32
  directions: the nearest is shown, kept a little past half way so it never flickers, and turned by what is left (the lab's
  turning). Every vehicle and paint has one. Damaged cars dim their details, burnt-out ones lose them.
- **Car size** (Options): 130, 140, 150 (the game's own, the default), 160, 170 or 180 % of the lab's baseline. Only the
  picture changes (body, details, lamps, shadow); the car's body in the world, its driving and its collisions do not.
  Only the chosen size's sheets are in memory.
- **Shaders** (`Chicago.hlsl`, `ChicagoSprite.shader`, `ChicagoWorld.shader`): pixel art keeps square, even pixels at any
  zoom and turn (each texel flat, only the screen pixel across a seam blends) and takes the light a whole art pixel at a time,
  in steps, as in the lab.
- **Camera** (`World/CityCamera.cs`): framed as the lab's zoom 0.9: on foot 800 map pixels high (it was 600), the car zooms
  in the same proportion (a car standing 0.84, at full speed 0.675). The two programs share the camera model (720 map pixels
  at zoom 1, the same eye height and map scale, the cars at 150 % of the lab's baseline), so the lab's 0.9 is the game's 0.9.
  The player's own zoom (wheel or = and -) goes from 0.7 to 1.45 times that and is kept. The interface is not scaled.
- **Look ahead**: hold the middle mouse button (or what the player puts it on, Ctrl for one) and the view leans toward the
  mouse: nothing near the middle of the screen, then more the further out, at most about a third of the view; let go and it
  comes back to Danny. On foot and driving; shooting goes on as usual. Indoors it reaches less far. It shows nothing that was
  hidden before: which floors and rooms are drawn still depends on where Danny is, and under the street the view keeps to his
  network.
- **Controls** (`Core/Bindings.cs`, Options > Controls): every action on two keys or mouse buttons of the player's choice:
  walking and driving, run, handbrake, shoot, interact, get in or out (its own key if wanted), the next thing in reach,
  reload, the other gun, map, journal, condition, the keys card, the menu, zoom in and out, look ahead. Click a key, press
  the new one (Esc leaves it, Delete empties it). Two actions share a key only where they are never wanted at the same time
  (run and handbrake on Shift is fine; E on both interact and get in is the default); otherwise the action that had the key
  takes the one it is replacing, and the page says so. Reset to defaults. Kept with the options in the player's settings,
  never in the saves; Esc always opens the menu. The keys card (F1) and the prompts show the player's keys.
- **The old look** for developers: start with `-oldlook`, or F4 on the developer panel (`-dev`) for the next start. The
  painted sheets, props and framing are all still there.

## U008: The City Moves On

The city goes on without Danny: its own trouble and its own crews, and new ways for Danny to make money on the wrong side of
the law. No new district; the city keeps its name (`CityIdentity.cs`).

- **Trouble in the street, and the city's crews** (`Simulation/Works.cs`, `Core/Game.Works.cs`, `World/StreetWorks.cs`,
  `World/Breakage.cs`): every incident is a job that goes reported, queued, dispatched, responding, resolved. Cars wrecked,
  broken down, abandoned (one Danny took and left) or burning; hydrants knocked over; street lamps knocked or shot out. Now and
  then the city has its own trouble out of Danny's sight: a breakdown, two cars meeting at a crossing, a lamp failing, an engine
  on fire (never more than three of its own at once, fewer in the small hours).
  - Two tow trucks, a fire station with one or two engines, two repair crews. A car shutting a crossing goes first. In sight
    the crews drive there, work and leave: the tow truck hitches the car and takes it; the firemen put the fire out (the flames
    die down) before the tow; the repair crew stops a spraying hydrant (the pavement dries) or mends a lamp (it flickers back on).
    Out of sight the same work is done by the clock. A job is never done twice, never left half done, and the city's queue
    does not grow. A fire engine held back by the cars stopped behind a burning one works from where it stands: its men run
    the hoses out on foot. A car left hard against a chop shop's door is looked over from where the man can get to.
  - Traffic slows, waits and goes round; people stop to watch, or keep clear of a fire or a spraying hydrant.
  - A parked car towed goes to the pound and is home in the morning; a car of the street's is taken to Doyle's Garage, where
    it stands in a bay the next day.
  - Clearing a car never clears what the police know about it (U007's book).
- **Cars to order** (`Simulation/Crime.cs`, `CrimeTalk.cs`, `Core/Game.Crime.cs`): Kaz (the Market Street Garage) and Leon (the
  freight shed) want a car now and then: a body, sometimes a colour, sometimes barely scratched, now and then a rare one, and
  only cars that are on the streets. Danny finds one, takes it, leaves it at their door; a man comes out and looks it over. The
  right car is paid for by its worth and its dents and goes off the street for good; a wrong one is turned away with the
  reason. A car seen being taken, a police car, or too many deliveries to one garage, and the police hear of the garage.
- **Carjacking:** E beside a car of the street's that is stopped or crawling. The driver gets out on whichever side is clear
  (the far door if Danny is at his), runs from Danny and shouts for the police; people near look round. He walks out of the
  door: nobody is teleported, whatever the car.
- **Break-ins:** a locked flat or house at night: Danny forces the door (a jemmy, a few seconds, and noise), then goes through
  wardrobes, drawers, mattresses and sideboards. Some homes have something worth taking, a poor one very little. Somebody at
  home, a neighbour who hears it, or a resident coming home reports it, and what was taken goes on the police list. A door
  forced once has a new lock for a week.
- **Selling:** Abe Feld, the pawnbroker, buys what is not on the police list, at a fair price; Stosh, Kaz's man in the freight
  tunnel, buys anything, for less. A thing sold is gone; nothing is sold twice.
- **His name** (`Reputation`): respect, fear and liking, kept apart from the police's heat and from any one person's view of
  him. Only what somebody saw counts; the same deed again counts for less; a man of some standing caught at small change loses
  by it.
- **The Hotel Bohemia** (`Bohemia`, `CrimeTalk.cs`): Lottie and Mae, each with her own warmth, trust, fear and memory of him.
  He talks with them; if he wants more he settles it with Madame Lavigne first (fifteen dollars), and the woman may still say
  no. Mae does not go up with a stranger. If she agrees, a fade to black and the clock moves on. Leaning on one of them for money
  is a separate thing and always worse: she pays the first time, frightened; a friendly history does not undo it; she will not
  go up with him again for a long while, settled or not (Madame refunds); Madame warns him, then bars him from upstairs, then
  from the house, and has friends at the precinct. Nothing he does there buys his way past a refusal.
- **Police arrows** (`Core/Game.Threats.cs`, `Hud.Threats`): small red arrows round Danny toward the police he knows are after
  him: a copper he has had on the screen in the last half minute, one close enough to hear, the squad car's siren behind him.
  Only while he is wanted or hunted; grouped when they lie the same way, fainter the farther; never toward a copper he has no
  way of knowing about, the plainclothesmen at their watch, or anybody on another floor or below the street.
- **The map:** every manhole that goes somewhere is a badge on the big map close in, by network, and can be chosen for the way
  hand; the manhole covers that are only iron in the road are not marked. Greenlawn is in the index. The printed atlas
  (`Tools/map/atlas.py`) shows Greenlawn with the burial ground's rows of small crosses and its chapel, and the two new
  bridges; its `layout.json` was brought up to date for these from the game's own rule for widening the streets (checked
  against every street and building of Riverside and the Terrace) until the game writes it again.
- **Dead ends on the map** (`UI/CityMap.cs`): every street end that runs into no other street, no bridge and not off the
  sheet has a red bar across it at every distance, with a line in the key.
- **Two more ways under the railway:** Dorsey and Kessler Streets ran into the embankment in sight of their own continuations,
  Dearing and Astor Streets. Both go under it now, on plate-girder bridges like Wharf Street's (`Core/Viaducts.cs`). The streets
  that end at the river, the canal or the city's edge are real ends and stay.
- **Joyriders** (`Core/Game.Joyride.cs`): on some dry nights, a cabriolet with its top down, two young men and two young women,
  laughing, calling out, singing, a radio going; it comes by where Danny can see it, and goes.
- **Greenlawn Cemetery and its chapel** (`Core/Cemetery.cs`, `Core/Game.Cemetery.cs`, `Tools/art/u008_cemetery.py`): a city
  block at the Terrace's western edge, railed, with gates and an arch, gravel walks, trees (thin where Danny walks under them),
  rows of headstones, crosses, ledgers, obelisks, an angel and a family mausoleum, benches and lamps. A groundskeeper by day,
  visitors at the graves, now and then a funeral at the gate; the stones can be read. Greenlawn Chapel has pews, an altar and
  candles, the sexton and a mourner, and the burial register; it is cut away like U006's buildings.
- **Sound and art:** reused first. New sounds made from noise and tones (`Tools/audio/u008_sounds.py`: the crews' bells, horns,
  winch and spray, a jemmy, a drawer, the cemetery and chapel beds); new art drawn by script (`Tools/art/u008_pieces.py`,
  `u008_cemetery.py`). No recordings were remade and no paid voice credits used.
- **Saves:** the open jobs and the cars waiting for them, broken lamps and hydrants, the orders, delivered and towed cars, what
  Danny carries, the burgled homes, his name and the Bohemia are kept; the crowds, the crews on the road and the joyriders are
  not. Saves from U005 to U007 load.

## U007: Beneath the Streets

Under the streets, from the three shut doors of U006. No new districts; the city and the game keep their names.

- **Three networks, not a city-wide maze** (`Tools/map/below.py` → `Resources/Data/below.json`, `Interiors/Below.cs`):
  - *The sewers under Riverside:* the steam main behind Marlowe Avenue (a manhole in the alley, an iron door from the Marlowe
    Flats' cellar, Old Ike sleeping by the pipes), the Wharf Street sewer with its water channel (manholes north and south), the
    outfall to the river at the end of Calloway (a grate and a manhole), the overflow chamber with its sluice and Mick Dunne of
    the Sanitary District, and a maintenance passage with an iron door to the subway's tail tracks.
  - *The freight tunnel:* from the Evening Ledger's cellar north to a shaft by Garrity's, south past Stosh's vault to the
    bricked-up arch under the Hotel Bohemia, with a branch to the subway's west tail tracks.
  - *The subway:* three stations, **Marlowe Avenue** (Riverside), **Halloran Square** and **Market Street**, each a hall on the
    street with a ticket booth, an agent and a turnstile, stairs down to a mezzanine and more stairs to an island platform.
    Two tunnels join them (Marlowe – Halloran through Kessler Street, Halloran – Market by Pruitt Street), each with an
    emergency ladder to the street.
- **Nothing teleports.** A flight joins a hall to its mezzanine as U006's stairs join floors; manholes are ladders with a cover in
  the street; iron doors and arches join a network to a cellar or to another network, and every way goes back. Under the street
  the rooms are kept 16000 px south of where they lie (`Below.Offset`), so the street's walls, cars, lights and rain never touch
  them and are not drawn; the map, the HUD, the people of the street and the guide use where they really are (`Below.Up`).
- **Trains** (`Life/Subway.cs`): two trains run the line back and forth, stop 15 s at each platform, and rumble the ground near
  them. Danny buys a token (5¢) from the agent or jumps the turnstile (a witnessed fare-dodge goes in the police's book), waits
  on the platform, boards at a door (E), rides through the tunnel and gets off at the next stop. Passengers wait, board and get
  off at Danny's station. A train kills whoever stands on its track.
- **Running goods** (`Simulation/Smuggling.cs`, `BelowTalk.cs`): four people give runs, each to a different buyer in a
  different district: Feeney's film cans of reefer to Bull Hanley at the Ledger; Kaz's morphine, collected from Stosh in the
  freight tunnel, for Abe Feld; Dutch's whisky behind the outfall grate for Augie at the Copper Owl (a crate in Danny's arms);
  Feld's suitcase of heroin for a man in a grey coat on the Marlowe Avenue platform. Quantities and pay vary by night; a run
  lapses if it is not done in two nights, and a lost one is remembered. The journal follows the run.
- **What the police know** (`Simulation/Intel.cs`): a book of places, vehicles and cases. It is filled only from what somebody
  saw: witnesses of an incident (and their description of the man and the car), plainclothesmen and checkpoints, a fare-dodge,
  goods found on Danny when he is taken in; and from other criminals' doings (Kaz's game, the Garrity shaft, the Bohemia's
  cellar, pickpockets). Suspicion at a place opens a case at night; a case names a suspect, who may be the wrong man; with
  evidence it goes from a watch to a stakeout to a raid, and quiet nights close it.
- **What the police do** (`Core/Game.Intel.cs`): three men a night, sent where the cases point: a plainclothesman watching a
  place or a manhole; a patrolman stopping cars (a car on the book, or a routine stop); a roadblock across a street where a
  flagged car was seen; a raid on a place at night, which shuts it till morning when evidence is found ("CLOSED BY ORDER OF
  THE POLICE"); a sting, when the police have Feld's buyer. Contacts say so when a man stands on their corner.
- **Chases go indoors and under the street** (`Law/Pursuit.cs`): every way Danny goes from one place to another is a step on
  his trail. A copper who was with him and saw him take it takes it after him (in at the door, up the stairs, down the
  manhole); one who did not may guess, and may guess wrong. A copper who loses him searches, then goes back out the way he
  came. A train that has pulled out cannot be followed. Coppers on another floor or level are not drawn and cannot see him.
- **Sound:** a sewer bed (running water, drips, the vault's echo), a tunnel bed (ventilation, the feeders' hum, a far-off clank)
  and a station bed (fan, tiled echo of a crowd), made from noise (`Tools/audio/u007_beds.py`); the boiler, the river, the
  el train and the railway's couplings reused. The street is muffled below ground as it was in U006's cellars.
- **Map:** the sewers dashed, the freight tunnel dotted, the subway's line and stations, the manholes; Danny's pin where he
  really is.

### A network under the street

`Tools/map/below.py` holds the plans: it draws them (`--draw <folder>`), checks that every place in every network can be walked to
from every other (through arches, doors and stairs), and writes `Resources/Data/below.json`. A network is rooms with a level,
like a building's floors, joined by arches; its doors to cellars and to the other networks are `links` paired in `doors`; its
manholes are links to `street` with a cover in the street (`hatches`). The tracks and the stations' stops are polylines in the
same file. A new tunnel is another call in that script.

## U006: The Vertical City

Buildings with floors. No new districts; the city, its districts and the game keep their names for now.

- **Stairs are walked.** A flight stands in the same place on the two floors it joins. Half way along it the floor he leaves
  fades into the one he goes to (0.3 s); neither Danny nor the view moves, and turning round brings the other floor back.
  From below a flight climbs into the light, from above it goes down into the dark; a sign floats at its open end. The HUD
  names the floor and shows it among the others (`B G 2 3`).
- **One floor at a time.** Only his floor is solid, lit and drawn; the ones next to it are got ready while he is in the
  building. Above the street the street lies dim round the house; round a basement there is earth, and no rain.
- **The Marlowe Flats** (Danny's house): lobby with mailboxes, the super's flat, 2nd floor with Danny's own flat and Mrs.
  Kowalczyk's, 3rd floor with Vincent Lupo's, a cellar with the boiler and the wash. Twelve more doors can be knocked at.
- **The Evening Ledger** (Halloran Square): press room and reception, newsroom, the editor's floor, the paper cellar.
- **The Hotel Bohemia:** the parlour floor as it was, two floors of rooms above it (two of them furnished and lived in), a wine
  cellar and laundry. Its activities and people are unchanged.
- **Twelve people on rounds** (`Interiors/Households.cs`): neighbours, a copy boy, a paper handler, a chambermaid, a porter.
  Where they are follows from the clock; they come and go by doors and stairs only, and a shot sends them behind one.
- **Under the street:** three shut ways (a steam main, the freight tunnel, a bricked-up arch) are data with a kind and a room to
  lead to (`LinkData`), empty until U007.
- **The city's name** is in one file, `Simulation/CityIdentity.cs`. Older texts that say Chicago are as they were.

### A building with floors

`Tools/map/storeys.py` holds the floor plans: it draws them, checks them (everything can be walked to with 3 px to spare, no round
goes through a wall) and writes `Resources/Data/storeys.json`, which `Core/Storeys.cs` puts into the districts at start. A floor is a room with a
`level`; `flights` join two floors, `voids` are parts of a floor that belong to another room, `quiet` are doors with somebody
behind them, `links` are ways on that are shut. Another building is another function in that script and needs no new code.

## U005: Streets & Usability

From the playtest by Chris and Morten (17 December 2026). No new districts, no change of style.

- **Who is in front of what:** people at tables, counters and chairs are drawn by where they stand (a seated man's legs
  go under the table); somebody lying down goes under a car that drives over him.
- **Pavements and railways:** corners are laid as corners in all five districts, the slabs keep their size; the El and
  the railroad bridge run on without gaps, with their supports. The trains are as they were.
- **Under the El, the bridge, awnings and trees** what hangs over Danny thins out round him (or his car) while he is there.
- **Rooms** (`Core/Refit.cs`): Madame's hotel, the Owl's back room (two more card tables) and the Owl are set out anew
  with more floor; shops are as they were. Stairs stand in sight of the door, with a sign over them.
- **The city map** is a printed street atlas, drawn by `Tools/map` (no scans). Larger badges by kind, a legend, an index of
  places; wheel, drag, click to choose, right-click for any spot, C the whole city, R Danny, X clear.
- **The way there:** a chosen place (or the job followed in the Journal) has an arrow, its name and the distance over the
  minimap, along the streets, on foot and driving, until he arrives. It is saved.
- **Facing:** without a gun Danny faces the way he walks and keeps it when he stands; with one he aims where he likes.
  Walking backwards from his aim, his steps go backwards. No split of the body at the waist: the figures are baked whole,
  and legs of one direction under a body of another do not join (tried on the sheets).
- **One list of what can be done here** (`Core/Game.Interaction.cs`) in place of a fixed order: faint rings on what is
  near, a bright one on what E would use; Q goes to the next when several are in reach; a click does the same with the
  gun away. Nothing works through a wall.
- **The police** (below).

### Why a wanted Danny was not arrested

Not one cause but seven, all found in the code. All but the lamp post (6) have a check in the `u005` smoke run:
1. An armed copper kept his shooting distance (100 to 290 px) even when Danny had put the gun away, so he never came near
   enough to take him. He now comes up once the gun has been out of sight for 2 s, and does not shoot.
2. "THE POLICE ARE LOOKING" (heat of 4 or more) was only words: no copper on his beat knew Danny. One who is near
   (170 px), sees him and faces him for 1.5 s now places the face; a "?" over his cap shows it coming.
3. A copper sent by a witness had no idea whom to look for. He now has the description, and knows Danny by it within 280 px.
   Sent by a sound only, he still knows nobody.
4. On his way back to the beat he ignored the very man he had lost.
5. Danny in a standing car was never taken. He is now had out of it.
6. A lamp post or a hydrant between them hid Danny.
7. With Danny round the corner of a house by the same crossing, the copper walked to the crossing and stayed there. He now
   finds a way on foot (`Law/Footpath.cs`), and goes round parked cars.

Still so, on purpose: nobody sees through walls, nobody knows Danny from afar or without being told, nobody grabs a man with
a gun in his hand, a running Danny is faster, and a copper who took his money lets him go.

## U004: The Living City

The city goes on whether Danny is there or not. Faithful where the original has it (the gambling, the Doc, Lefty's
speedster); new to the port where it had none.

- **The card game** (the original's Poker Night, M013): Texas Hold'em by its rules, ported whole. Blinds, raises with
  minimums, all-ins, side pots, split pots, the hand evaluator, and the AI's three styles playing on equity estimates
  (they never see Danny's cards). Irv, Red and Lucky Pete every night; the late man in the fifth chair is Moe on odd
  nights and **Frankie Dunn (new)** on even ones, so all five attitudes sit at the table: cautious, irritable, reckless,
  sarcastic, confident. **Manual pacing:** after every card player's action (and each street, the showdown, a silence
  after a big bet) the table waits for Space, showing who did what, with the chips and "the hand so far". Table talk
  from the original's taunts plus new lines (66, all recorded) for greetings, folds, raises, bluffs, wins, losses, a big
  pot lost, a bluff won, a losing streak, short stacks, Danny folding or winning big; chance, cooldowns, no one twice
  running. Three stakes; the record (net, hands, nights, big pots, each player's tally against Danny) is saved; a save
  at the table counts his chips; getting up mid-hand folds.
- **Leo's wheel and the machines** (M014 and M015): European roulette with every inside and outside bet, the layout,
  the wheel and ball, the regulars at the rail with their own bets and remarks, three paces, table limits. The Owl, the
  Bell and the Star with the original's strips and paytables, hold and re-spin, lever. With Danny elsewhere in the room
  the wheel keeps turning and the rail cheers and groans. The back rooms keep the Owl's hours (until four).
- **Doc Pettibone** (the original's vet): treatment priced by the wounds ($2 the visit, then by how bad each is), "the
  worst of it" cheaper, his own lines and a stray dog named in the market's hall. Wounds no longer heal in bed: sleep
  heals grazes, wounds wait for him and get worse each night left. The collapse at Doc's from U003 is kept: a field
  dressing that wants a proper visit.
- **Condition screen (C):** the original's body pieces, tinted by each region, what the wounds do (a limp, an unsteady
  hand, a swimming head) and what Doc would charge. It pauses the game.
- **Fistfights:** the original's dial and timing kept; now three to five exchanges (over when decided), a telegraph
  before each one, the man who is hit rocks back, dodges and blocks with their own sound, a knockdown for the loser,
  and onlookers who turn, flinch, shout and cheer.
- **The street reacts:** people near a fight, a shot, a crash or an arrest turn to look, flinch, and one of them says
  so (recorded). A gunshot in a club empties it.
- **Lefty's speedster** (M015): at his kerb; if he sees Danny take or drive it, or a copper's word reaches him, he goes
  for Danny on sight until it is back. A casebook sheet and talk when he knows.
- **Character presentation:** 20 recoloured variants of the baked figures. The crowd gets 4 to 6 figures per kind, and
  every named person who shared a figure now has their own (Irv, Red, Pete, Moe, Frankie, Leon, Pratt). Each person
  gets a stable build and tone, and gestures drawn over the baked frames (talk, drink, lean, cheer, slump, flinch,
  recover, dance), with cigarettes indoors. The 0° bakes could not be made (the baker needs Godot), and a pixel-art
  experiment kept the baked style: see `Docs/CHARACTER_ART.md`.
- **Nightlife:** the Owl, the Paradise, the Silver Slipper, the Golden Lantern, Chez Antoine and two lunchrooms fill and
  empty by the hour. Guests come in at the door, take a free stool or a table, drink, talk and smoke, dance when the
  band plays (at the Owl, when the Bird is in), and go home toward four. Augie greets some and calls last orders.
- **The talk going round:** Augie, Sal, Novak, Eddie, Lindqvist, the Bird, Feeney, Dutch, Leon, Walt and Quilty pass on
  what has reached them (`Rackets.Rumours`, along who talks to whom), once each, told as they heard it. Second-hand it is
  "I heard"; further off it grows (a sum gets bigger, a beating gets worse).
- **The evening paper** (the Evening Ledger, made up): its front page comes from the night's incidents and talk
  (drive-bys, shootings, a hit and run, arrests, the cafe, Lefty, a big game), with ordinary made-up city news when
  nothing happened. There is one at each district's newsstand (a nickel), and a newsboy calls the headline (recorded).
- **Street scenes:** sixteen small ones (a fare dispute, dropped parcels, a lost dog, a temperance man, a drunk after
  hours, a shoeshine boy, a flower seller, a pickpocket, three-card monte, a quarrel, newsboys squabbling, the night
  shift, a harmonica player, a copper moving a man along, two women passing on the talk, a man asking for a dime). They
  happen near Danny, suit the hour and the weather, end by themselves, and some can be stepped into. Whatever they pay
  is paid once, and nothing punishes walking past.
- **Things in rooms:** sit on a free chair, stool, bench or booth (grazes ease while sitting); a shot of rye at a bar
  (Dutch courage: the next fistfight that night has a wider lit arc); a pack of Luckies at a cigar store; the radio
  reads the evening's front page.
- **Audio:** 136 new lines and 2 fight effects within the 5,000-credit budget (4,166 by the per-request counts); the
  original's gaming sounds reused. See `Docs/AUDIO.md`.
- **Saves:** the gambling record, the machines, the wheel's history, what has been told, the paper bought, the scenes,
  Lefty's car, untreated nights and dressings. U003 saves load with all of it new.

## U003: The Underworld

Faithful where the original has it: the police force, the beat cops' brains and corruption, Rourke's Lindqvist job and
Lefty Moran, the fistfight, Eddie's Thompson, Rosie's cafe, Freight Doesn't Walk, Dutch's crate, the Bijou's reel,
After the Last Song, the casebook. New to the port where it had none, as design decisions:

- **Police.** One beat copper per district (Duffy, Kearney, Sobieski, Whitlock, Hagan) on the original's beats and
  posts, with its OfficerBrain (patrol, alerted, chase, search, return), sight (further by day, never through walls or
  doors) and hearing, the "!" and "?" over his cap, the whistle, his moods and posts spoken with the original's
  recordings. He knows only what he sees, hears or is told, never where Danny is by magic. Armed only after he has seen
  violence; then the original's marksman rules. Corruption as the original's: a dinner or a weekly arrangement, the
  honest one refuses, hidden heat cools by night.
- **New: witnesses and reports.** Every U002.5 incident with witnesses is reported after 12 to 30 seconds to the nearest
  district copper (the place, not Danny), unless he has been paid to look away; serious ones warm the precinct.
- **New: the squad car.** With the precinct warm, a reported shooting brings one car with two men (never more than one
  car, and not again for two minutes) to the place. It chases Danny's car while it sees it, then the men search on foot.
- **New: chases cross district lines.** An officer who loses sight for 12 s searches where he is, then goes back.
- **New: arrests.** A copper who knows Danny and gets a hand on him (on foot, gun away) arrests him. Go quietly (a night
  in the cells, a $10 fine, the Thompson and the rye taken, Rourke hears of it, the precinct cools), offer $10, or twist
  free and run (Esc does the same). The original had no arrests.
- **Wanted line** under the clock: the police are looking / a copper is after you / armed police are after you.
- **Danny down** (the original's): he comes to on Doc Pettibone's table an hour later, $5 lighter; the police stand down.
- **Cars.** A parked car taken the first time is a theft: witnesses shout, a copper who saw it comes, the precinct
  hears. E at a street car that is stopped or crawling pulls the driver out (carjacking); he runs for the police.
  Danny's car running somebody down in front of a copper brings him. Drive-bys and wrecks reach the police through the
  incident record; a crew's shots bring the nearest copper to look.
- **Eddie's Thompson** (the original's loan: $5 down, $4 back, 20 in the stick, 40 spare): 2 takes it in hand, Tab
  switches guns, hold to fire, it climbs (recoil), R reloads; its own figure, sound and casebook sheet. Not from a car.
- **Missions.** Rourke's Lindqvist job with Lefty Moran on his corner: talk, deal, threat, a fistfight on the original's
  dial, or the gun; report and reward, paid once (owed from the next envelope if Rourke's purse is short). Rosie's cafe;
  Freight Doesn't Walk; Dutch's crate and the Bijou's reel (ambient: they resolve without Danny); After the Last Song.
  All the original's words; every reward needs a state change first, so no reload or repeated answer pays twice.
- **Journal (J):** the casebook (active, available, completed; the original's sheets word for word), the people and what
  they remember of Danny, and the notebook (the police, arrangements, fines, the talk going round). F follows a case:
  it shows on the HUD, on the minimap (at the rim when off it) and on the city map.
- **Recorded lines.** 72 new lines for the job, Eddie's Thompson and the coppers (see `Docs/AUDIO.md`).
- **Saves.** All of the above is saved: heat, arrangements, jobs, rewards, memories, rumours, loans and their rounds,
  thefts, missions, the followed case, and a chase under way. U002.5 saves load with all of it unstarted.

## U002.5: Streets of Chicago (Morten's feedback)

Better, not only faithful: these depart from the original on purpose. `-narrow` on the command line starts the game with
the original's street widths and car sizes, for comparison.

- **Wide streets, larger cars.** Every street and avenue in all five districts is wider (streets 170 → 320 px, avenues
  230 → 420), pavements 46 → 120 px. The city is not scaled: buildings, rooms, doors and furniture keep their size and
  are only moved apart (`Game/Core/Widening.cs`, a warp of the original data as it loads). Lanes, crossings, parking bays,
  bridges, the El, crowd lanes, map and markers move with it. Cars are 1.5 times as long and wide, collisions, wheels
  and lamps alike, and their handling is scaled so they feel as heavy as before (speeds ×1.2, the turning circle with the
  size). Saves from U002 load; Danny and the cars are moved onto the wide streets.
- **Car damage, as the original's.** Four zones, four stages (dented, wrecked, totalled), the original's numbers; crashes
  and bullets; the original's layered sedan (Danny's, the Owl customer's and every other sedan) breaks part by part,
  loses doors, bonnet, bumpers, lamps and wheels, which fly off and slide; smoke, steam, fire, glass; a dead engine
  rolls on and the steering weakens; broken lamps go dark. Other cars darken and smoke. Parked cars' damage is saved;
  traffic cars that die stay where they stopped as wrecks for the night (saved too).
- **Drive-bys.** Danny draws the .45 at the wheel (1), aims with the mouse and fires (left click) out of his own window,
  or across the seat less well; never through the windscreen or the back. Speed, turning, the handbrake and knocks throw
  the shot. Armed crews (driver and gunman) come only when the game sends them: Danny has killed somebody in the street
  (once in four minutes at most), or a dev scenario (F9 to F11 with `-dev`). They find their mark through the streets,
  pass on the gunman's side and fire a few rounds, go round again, and get away; they give up when hurt, out of rounds or
  their car is shot up, and bail out of a car that dies. Shot at, they turn on whoever did it.
- **Incidents.** Every shooting, drive-by, wreck and person run down is written down: who, whom, weapon, car, place,
  district, time, shots, hits, how many saw it, what came of it (`Game/Combat/Incidents.cs`, saved). Nothing reads it
  yet: it is for the police and missions.
- **Traffic.** A car that stands in the lane (wrecked, parked badly, driver gone) is gone round by the other lane once it
  is clear, never at a crossing; the driver rejoins past it.
- **Pavements.** People keep to the right; queues at open doors in the evening, vendors and smokers at the kerb, more
  groups standing about, standing people against the wall so the middle stays free.

## Feature parity after U005

| Area | Godot | Unity |
|---|---|---|
| Five districts in one connected world | yes, streamed | yes, streamed, no loading screens |
| Streets, buildings, alleys, bridges, river, props, signs, collisions | yes | same geometry and art |
| Camera, lighting, rain, fog, wet road, reflections, day and night, noir | yes | same |
| The El over Canal Market, trains and all | yes | yes |
| Danny: walk, run, aim, baked figures | yes | same |
| Driving | `CarModel`, 8 vehicles | same model |
| Parked cars in every district | yes | yes |
| Traffic, also between districts; crowd by place and hour | yes | same tables; people also walk across the borders |
| Combat | .45 and Thompson | .45 and Thompson (U003) |
| Hand-made rooms | all | all |
| Ordinary rooms behind the doors, with opening hours, light switches, stairs | yes | yes |
| Talk | everybody | everybody, with the missions' and the police's lines; the talk going round is passed on (U004) |
| Rye trade, Rourke's cut, protection | yes | yes |
| Food, coffee, lodging talk and small purchases in the new districts | yes | yes |
| Sleep, clock, weather | yes | yes |
| City map (M): pan, zoom, districts, markers, Danny | yes | yes; since U005 a street atlas with an index, places to choose and the way there |
| Save / load, menus, options | yes | 3 slots and an autosave; U001.5 saves still load |
| Car damage in layers, smoke, fire | yes | yes since U002.5 (layered sedan; other cars smoke and darken) |
| Thompson | yes | yes (U003); no other weapons in either |
| Gambling tables and slot machines | playable | playable (U004): Hold'em with manual pacing, roulette, three machines |
| Doctor's and vet's treatment, wounds screen (C) | yes | yes (U004) |
| Police, witnesses, corruption | yes | yes (U003), plus reports from the incident record, a squad car, arrests and a wanted line |
| Missions, casebook, rumours | yes | the six missions and errands, Lefty's speedster and the Journal (J); rumours spoken (U004) |
| Delivery and freight work | yes | yes (U003: Dutch's crate, the Bijou's reel, the freight job). Taxi work does not exist in the original |

## Known issues

- The roof sign of Dutch's Night Lunch has its first and last letters cut. The original Godot picture is the same.
- On Marlowe Avenue west of Halloran Avenue cars now and then wait for several seconds before they go on (U002;
  see the U002.5 report for the wide streets).
- U008.5: the figures' cloth patterns (tweed, pinstripe, chalk, check, herringbone) do not show in the pixel art, as in the
  lab. Gestures are still drawn over the frames (no new gesture frames). The table games' and the map's own keys (Space, 1-4,
  arrows, R/C/X on the map) are fixed; the number keys stay Danny's pockets.
- The city has no cemetery, so the map shows none.
- U006: no floor above the third can be reached; the Belvedere keeps its one floor (its lift
  does not run). Residents step round Danny where there is room and otherwise wait for him; they do not step round each other. Who was shot in a house is gone till the evening.
- U007: only Danny rides the trains' cars (the waiting passengers board and are gone); the police cannot follow a train that
  has left. Coppers who follow Danny into a building or under the street are not drawn on other floors, and walk there only
  along the way he took. The sewers lie under part of Riverside only, and the subway has three stations.
- U003: the squad car's men and the cafe's emergency vehicles have no faces of their own; the emergency vehicles slide
  in as pictures without crews. The cafe film is captions over the film bars, without the original's camera moves.
- U003: frame rates in busy scenes were not measured: the screen was locked for the whole session, and a locked screen
  runs builds at about 3 fps.

Purchased Asset Store packages never go into this repository while it is public; `.gitignore` names the two that were tried.

## Next, in order (proposed)

1. Whatever people find when they play U011 (`Docs/PLAYTEST_U011.md`, with `Docs/PLAYTEST_U0105.md` and `Docs/PLAYTEST_U010.md`).
2. The city's new name, when it is decided (`Simulation/CityIdentity.cs`); new gesture frames from the baker (U008.5 brought
   it into this project); faces for the squad car's men and the emergency crews; the remaining room interactions (telephones, radios,
   the jukebox); more recorded lines for the street scenes and the people under it.

## Building and checking

- Editor: Unity 6000.7.0f1, scene `Assets/Chicago/Scenes/Riverside.unity`, menu or batch method
  `Chicago.EditorTools.ChicagoBuild.Windows`; output in `Builds/Chicago1932/` (not in git).
- `Chicago1932.exe -screen-fullscreen 0 -smoke <folder>` plays the game through its own controls and writes
  `report.txt` and screenshots there. Add `views` for the pictures only, or `city` (borders, a drive through all five
  districts, saves), `rooms` (every door), `sights` (a picture of each place), `traffic`,
  `living` (the people and cars round a drive), `crowd` (fifty rounds of coming and going), and since U002.5 `compare`
  (four street pictures; add `-narrow` for the original's widths), `damage` and `driveby`, `underworld` (U003), `u004`, and since U005 `u005` (facing, E, Q and clicks, the
  rooms, the police), `u005map` and `u005views`; `u006` walks every staircase, floor, save and resident, and `u007` goes under the streets (manholes, doors, stations, a train, the runs, the police's cases, a chase down a manhole, a save on a platform, frame times); `u008` the city's crews and crimes; `u0085` the new look (every figure, prop and car's details, the car sizes, turning, the framing, the zoom, the look ahead, the keys, pictures for the release, frame times). Its saves stay in that folder.
- `-dev`: F10 the Developer Tools (U010.5, `Docs/DEVELOPER_TOOLS.md`), F9 a crew comes for Danny, F11 two crews (one after a car), F12 the incidents.
  F4 (U008.5) the old painted look from the next start; `-oldlook` starts with it.
- The new look's art: `Chicago > Art > Bake pixel people (raw)` (or `-executeMethod Chicago.EditorTools.PixelBaker.Bake`,
  with graphics) then `python Tools/art/pixel_people.py`; `python Tools/art/pixel_props.py`; `python -B Tools/art/hybrid_cars.py --workers 2`.
- Your own sounds: `custom/audio/<same name>.wav|ogg|mp3` beside the exe, for example
  `custom/audio/weapons/pistol_shot.wav`. The names are the paths under `Assets/Chicago/Resources/Audio`.

## Code

`Simulation` holds the rules and knows nothing of the scene. `Game` holds the world, actors, vehicles, sound,
story, UI and saves. `Shaders` and `Game/World` draw it. Layout, vehicles and prices are data in `Resources/Data`.
