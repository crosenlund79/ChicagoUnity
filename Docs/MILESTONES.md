# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

None. The next one waits for the owner.

<!-- Template - copy above this comment when a milestone is approved:
### M001 - <title>
- Status: Approved (YYYY-MM-DD)
- Target version: 0.1.0
- Scope:
- Out of scope:
- Acceptance (owner tests):
- Build required: no | yes (Win64)
-->

## History

### U015 - The City Never Sleeps
- Status: Delivered (2026-12-30) as GitHub pre-release `u015`, branch `claude/chicago-unity-u015-city-never-sleeps` from the delivered U014 (`5b00817`).
- Scope: life that goes on without Danny and is no quest: everyday work, lenders and debts, encounters, houses that change, a City Life
  section in the Developer Tools (`Docs/LIVING_CITY_U015.md`).
- Out of scope: new ElevenLabs audio before 2 January 2027 (the owner); the two sounds already made are kept.
- Acceptance (owner tests): `Docs/PLAYTEST_U015.md`.
- Build required: yes (Win64), GitHub pre-release `u015`, `Chicago1932-U015-Windows.zip`.
- Put right after the first build (`dbd62cf`), in which much of this did not work: no house could change (they were looked up by the wrong
  id), the three new lenders and their callers had nothing to say, two debtors lived behind doors that aren't there, Rourke's round led to a
  man who isn't at the arcade, workmen stood in the concrete, a game saved in a yard loaded into the flat that had stood there, two places
  had no line in the atlas, and Rourke's goodbye fell off the panel when he had six answers.
- Verification, release build from `34c9d5c`, run without a display from the unzipped zip, started without `-dev`: compile and build
  passed. `u015rules` 12, `u015lots` 10, `u015work` 19, `u015enc` 9; `u014screens` 25, `u014cars` 4, `u014space` 11, `u014people` 5,
  `u013` 89, `u012` 44, `u011` 68, `u0105` 33, `u009` 92, `damage` 6: 427 checks, all passed. Checks with saves of older versions were
  skipped: none are on this machine; a save with U015's fields taken out loads. The other parts were not run. EditMode tests not run: there are none.
- Pictures were looked at; the game has not been seen in a window.
- **No human has played this build.**

### U014 - The Sound of Chicago
- Status: Delivered (2026-12-24) as GitHub pre-release `u014`, branch `claude/chicago-unity-u014-sound-of-chicago` from the delivered U013 (`d114336`).
- Scope (the owner's brief of 2026-12-24): the cheat menu in Options and on F10 in every build, permanently; the journal says where a job
  begins and where it goes on; every inadequate effect made anew with ElevenLabs; Steam Audio; engines, collisions, bodies, interface
  sounds; volumes and mixing. Music, voices and weather kept.
- Out of scope: more story, new gameplay systems, buying credits.
- Acceptance (owner tests): `Docs/PLAYTEST_U014.md`.
- Build required: yes (Win64), GitHub pre-release `u014`, `Chicago1932-U014-Windows.zip`.
- Verification, release build from `92f66d2`, run without a display from the unzipped zip, started without `-dev`: compile and build
  passed; `u014space` 11, `u014cars` 4 and `u014screens` 25 all passed. On the build before it (`ad2fc3d`, which differs only in the
  speed of one nudge in the check): `u014onset` 2, `u014people` 5, `u013` 89, `u011` 68, `u009` 92, `u0105` 33, `damage` 6 all passed;
  `u012` 43 of 44: the check of the coroner's men fails, and fails the same way on the released U013. Checks with saves of older versions
  were skipped: none are on this machine. The other parts were not run. EditMode tests not run: there are none.
- The screen was locked: the game has not been seen in a window, and buttons were pressed by the check, not by a mouse.
- **No human has listened to or played this build.** The game's own output was recorded and judged by model, measurement and spectrogram.

### U013 - Quest Framework & Journal
- Status: Delivered (2026-12-23) as GitHub pre-release `u013`, branch `claude/chicago-unity-u013-quest-framework` from the delivered U012 (`9cad617`).
- Scope (the owner's brief of 2026-12-23): a data-driven quest framework that extends what is there; the journal redesigned; eight
  playable pilot missions over The Mercer Family, A Man of the People, Corruption Leech and Political Squeeze; a validator and
  developer controls; a catalogue and Mermaid diagrams generated from the data.
- Out of scope: the 85-mission catalogue (a design document), unrelated improvements, exhaustive unrelated testing.
- Acceptance (owner tests): `Docs/PLAYTEST_U013.md`.
- Build required: yes (Win64), GitHub pre-release `u013`, `Chicago1932-U013-Windows.zip`.
- Verification, release build from `e07b1f7`, run without a display from the unzipped zip: compile passed; build passed; `u013` 89 of 89
  (every quest to each of its 30 outcomes, 15 planted faults noticed by the validator, journal, cards, atlas, saves, developer
  buttons); regression `u009` 92 and `u0105` 33 all passed; `u011` 68 of 68 on the build before the last journal polish. The older-save
  checks in those three were skipped: no saves of those versions are on this machine. A U013 save with the quests taken out loaded.
  The other parts were not run. EditMode tests not run: there are none. No performance comparison was made.
- **No human playtest of this build has taken place** (`Docs/PLAYTEST_U013.md`). The missions' texts are provisional until Chris and Atlas have reviewed them.

### U012 - The People of Chicago
- Status: Delivered (2026-12-22) as GitHub pre-release `u012`, branch `claude/chicago-unity-u012-people-of-chicago` from the
  delivered U011 (`cb3def9`) with MC001.1 (`a73e6c1`) brought in; neither U011 nor `experiment/character-designer` was changed.
- Scope (the owner's brief of 2026-12-22): Morten's U011 notes (bodies that stay and have consequences, a policeman killed, the
  carjack throw, cars that hurt, searching the dead once, getting rid of bodies, an inventory, a controls card that closes and
  comes back, smaller fallen figures with the blood under the torso); the Character Studio on the title (create citizens with roles
  and frequency, the named characters' looks, manage, import, export), build and face beyond MC001's five figures, the 3D-to-pixel
  baker with a cache, saves.
- Verification on the Shadow PC, release build, in a window at 1600x900: compile passed; build passed; `u012` 44 of 44 (also on the final release build). Regression, on the build before the documents were committed (the same code):
  `u011` 68, `u008` 59, `u0105` 33, `u0105streets` 9, `u0105night` 42, `u010` 24, `u009` 92, `u0085` 23, `u007` 49, `u006` 65,
  `u005` 42 all passed. `u004` 31 passed and 3 failed, the same 3 that fail on the U011 release on this machine. The older-save checks (4 loads in `u011`, 5 in
  `u0105`, 4 in `u010`, 1 in `u009`) were skipped because no saves of those versions are on this machine. A U011-format save (the same file
  without bodies) loaded. EditMode tests not run: there are none. Performance: `-bench` on the U011 release and on U012, twice each,
  on the same machine: U012's median frame time is 1.4 % lower over all 26 scenes, which is within the noise (`Docs/PERFORMANCE.md`).
- **No human playtest of this build has taken place** (`Docs/PLAYTEST_U012.md`).
- Out of scope: merging to `main`, changes to other repositories, Unity or package upgrades.
- Build required: yes (Win64), GitHub pre-release `u012`, `Chicago1932-U012-Windows.zip`.


### MC001 - Modular Character System (experiment)
- Status: Delivered (2026-12-20), **local only**: branch `experiment/modular-characters` from the delivered U011 (`cb3def9`), neither
  pushed nor merged. Build passed; the testing room's own checks passed headless and in a window. EditMode tests not run: there are none.
- **No human has tried the room yet.**
- Scope (the owner's brief): people of separate body, head, hair and clothes that can be changed while the game runs; a testing room with
  Mercer, Rourke, a man, a woman and the Bird; a 1932 wardrobe; data in assets; a guide (`Docs/MODULAR_CHARACTERS.md`).
- Out of scope: the campaign, saves, a wardrobe in the game, pushing, releasing, merging.
- Build required: yes (Win64), `Chicago1932-ModularCharacters-MC001-Windows.zip`, kept locally.
- **MC001.1, every garment free to change** (the owner's third brief, 2026-12-20; branch `experiment/character-designer`, from
  `b3fe222`, pushed, not merged): the base layer that was locked to the body is a garment with three styles; every material of every
  garment, buckles and badges too, takes colour, opacity, material, texture and pattern; a style selector; 14 more garments, most of
  them underlayers; materials that differ more; older files still load. `Chicago1932-CharacterDesigner-MC001.1-Windows.zip`.
  Checks: the designer 41 of 41 (also in a window, from the unzipped zip), the older testing room 40 of 40.
  Not begun, by the brief: anything in the game itself. **No human has tried it yet.**
- Second part, the **costume designer** (the owner's second brief, delivered 2026-12-20, same branch, local only): every garment's colour,
  opacity, smoothness, sheen, texture, pattern and fabric by itself; foundation garments and underlayers; designs saved, exported and
  imported as JSON (`Docs/CHARACTER_DESIGNER.md`). Build passed: `Chicago1932-CharacterDesigner-MC001-Windows.zip`, kept locally. Its
  own checks and the testing room's passed. **No human has tried it yet.** Not begun, by the brief: designed characters in the city,
  professions, shops, a wardrobe for Danny, anything of the campaign.

### U011 - The City Has a Price
- Status: Delivered (2026-12-19) as GitHub pre-release `u011`, branch `claude/chicago-unity-u011-city-has-a-price` from the
  delivered U010.5 (`cd2f19e`), not merged; build `9b03b1b`. Build passed. All smoke parts passed on that build, 674 checks: `u011` 76,
  `u011doors1` to `4` 57, and the 541 of U010.5; `u008` ran three times. All without a display, the screen being locked. Frame rate in
  a window not measured. EditMode tests not run: there are none.
- **No human playtest of this build has taken place** (`Docs/PLAYTEST_U011.md`).
- Scope (the owner's brief of 2026-12-19): twice the places (55 before, 112 now, `Docs/POI_U011.md`), people with hours and ties,
  eight stories with consequences, a city that goes on by itself, the winter of 1932, a map that stays legible.
- Decided here, for the owner to confirm or change: night 1 is Friday, December 2, 1932; "Mayor Dunleavy" is a former mayor; the
  openings for Danny's mother, Kit Dolan, Eileen Rourke, Adele Winter, Corrigan and the Morrows are provisional, not canon.
- Out of scope: paid audio generation, changes to other repositories, Unity or package upgrades, merging to `main`.
- Build required: yes (Win64), GitHub pre-release `u011`, `Chicago1932-U011-Windows.zip`.

### U010.5 - Streets, Stories & Developer Tools
- Status: Delivered (2026-12-19) as GitHub pre-release `u0105`, branch `claude/chicago-unity-u0105-streets-and-tools` from the
  delivered U010 (`bc3f6ef`), not merged; build `cb0248d`. Build passed. All smoke parts passed on that build, 541 checks: `u0105`
  43, `u0105night` 42, `u0105streets` 9, `u0105doyle` 8, `u0105engine1` to `3` 6, `u010` 32, `u009` 94, `u008` 60, `u007` 49, `u006` 65,
  `u005` 42, `u0085` 23, the default run 39, `underworld` 21, `driveby` 8. `u008` ran 17 times, for the tow truck and the fire engine
  that could meet nose to nose. All without a display, the screen being locked. Frame rate in a window not measured, and the
  new sounds and tunes not listened to in play. EditMode tests not run: there are none.
- **No human playtest of this build has taken place** (`Docs/PLAYTEST_U0105.md`).
- Scope (the owner's brief of 2026-12-19): what E chooses; actions while seated; Doyle's mechanic, towing and repair; the fire
  engine's way home; damage fragments without changing the cars' size; vehicle sounds; a steady destination arrow; a zoom for the
  little map; hidden speakeasies; live jazz; telephone booths; the Developer Tools window (F10 with `-dev`).
- Out of scope: paid audio generation, changes to other repositories, Unity or package upgrades, merging to `main`.
- Build required: yes (Win64), GitHub pre-release `u0105`, `Chicago1932-U0105-Windows.zip`.

### U010 - The Reckoning
- Status: Delivered (2026-12-19) as GitHub pre-release `u010`, branch `claude/chicago-unity-u010-the-reckoning` from the
  delivered U009 (`0d52cb4`), not merged; build `6c0d2d9`. Build passed. Smoke on that build: `u010` 32/32, `u009` 94/94,
  `u008` 60/60 twice, the default run 39/39. On `ed12397`, the same but for the fire engine's reach: `u005` 42/42, `u006` 65/65,
  `u007` 49/49, `u0085` 23/23, `underworld` 21/21, `driveby` 8/8. All of these without a display, the screen being locked.
  Frame rate against U009 not measured. EditMode tests not run: there are none.
- Scope, revised by the owner on 2026-12-19: don't wait for playtest findings. Evaluate U001-U009 independently, correct
  genuine defects, improve cohesion, publish. People play it after the release (`Docs/PLAYTEST_U010.md`).
- **No human playtest has taken place.** Corrections come from reading the code, a simulation of 60 nights and the smoke runs.
- Out of scope: new systems or campaign, another change of art style, renaming, forcing a break with Rourke, paid voice
  credits without approval, merging to `main`.
- Build required: yes (Win64), GitHub pre-release `u010`, `Chicago1932-U010-Windows.zip`.

### U009 - The City Is Ours
- Status: Delivered (2026-12-19) as GitHub pre-release `u009`, branch `claude/chicago-unity-u009-city-is-ours` from the
  delivered U008.5 (`f1b6fb8`), not merged; build `0f5556d`. Compile check and build passed. Smoke `u009` 94/94 on that
  build, a save made by the released U008.5 build among it; the first run (92/94, build `e9ba55c`) found two freight trucks
  starting on one spot, fixed. EditMode tests not run: there are none.
- Scope: a working harbor at the Riverfront Yards (ships on schedules, cargo from ship to dock, warehouse, truck or rail,
  dockers, customs, security, explorable warehouses, the freight tunnel brought under the Yards); organized crime (four
  organizations with territory, businesses, money and relations; rackets; a territory layer on the map; small conflicts and
  agreements); the rise of Danny Mercer (influence, loyalty to Rourke or gradual independence, associates and what they are
  given to do, an organization page in the journal); harbor jobs; police on evidence only; saves from U005-U008.5.
- Out of scope: renaming the city; new paid voice recordings; changes to other repositories; Unity or package upgrades.
- Acceptance (owner tests): scenarios A-K of the U009 brief; the release notes of `u009`.
- Build required: yes (Win64), GitHub pre-release `u009`, `Chicago1932-U009-Windows.zip`.

### U008.5 - The Visual Overhaul
- Status: Delivered (2026-12-19) as GitHub pre-release `u0085`, branch `claude/chicago-unity-u0085-visual-overhaul` from the
  delivered U008, not merged; build `8ee58f0`. Reference: ChicagoVisualLab v0.3.1 (`bb13af9`), read only. Build passed. The
  first smoke run found the cars' details dead after a change of car size back to one seen before (a texture unloaded by
  hand); fixed. Smoke on an unlocked screen, all on `8ee58f0`: `u0085` 23/23, the default run 39 passed (2 sound checks
  skipped: muted), `u008` 60/60; no error logged in any.
- Scope: ChicagoVisualLab's approved look in the whole game: characters as true 0° overhead pixel art (VisualLab character
  mode 4: 49 figures re-baked with the lab's port of the original's baker, with aim, Thompson and lying-down sheets, the Bird
  her own), pixel furniture and props (124 kinds), hybrid cars (vehicle mode 8: painted body, pixel details in 32 directions
  with residual rotation, for the whole fleet), the painted buildings and ground kept; the camera's framing of VisualLab's
  zoom 0.9 (800 map pixels high on foot) and the player's own zoom; a look-ahead on the middle mouse button; keyboard and
  mouse controls that can be remapped and are kept; car scale 130-180 % of VisualLab's baseline (150 %, today's size, the
  default; drawing only); a developer-only switch back to the old look (`-oldlook`, F4 with `-dev`).
- Out of scope: renaming the city; new mechanics; changes to ChicagoVisualLab; changing collision or driving.
- Acceptance (owner tests): see the release notes of `u0085`.
- Build required: yes (Win64), GitHub pre-release `u0085`, `Chicago1932-U0085-Windows.zip`.

### U008 - The City Moves On
- Status: Delivered (2026-12-18) as GitHub pre-release `u008`, branch `claude/chicago-unity-u008-city-moves-on`, not merged;
  build `c448986`. Build passed. The first Unity run found the fire engine stuck behind the cars stopped behind a burning one,
  the chop shop's man shut in by a car left at the door, and joyriders that gave up a night when one start had no way to
  Danny; all fixed. Smoke on an unlocked screen: `u008` 60/60 on `c448986`; on `97c5d0e` (the same game, checks since
  tightened) the default run 39 passed (2 sound checks skipped: muted), `u007` 49/49, `u006` 65/65.
- Scope: municipal incidents with a reported-to-resolved lifecycle; tow trucks, fire engines and repair crews (visible near
  Danny, by the clock away from him); destructible hydrants and street lamps; the city's own trouble while Danny is away; cars
  to order for two chop shops; carjacking with a driver who gets out and runs; break-ins, a pawnbroker and a fence; a criminal
  reputation apart from heat; the Hotel Bohemia's relationships, consent and extortion; red arrows toward known police;
  manholes and dead ends on the map; Dorsey and Kessler Streets under the railway; joyriders; Greenlawn Cemetery and its chapel; saves.
- Out of scope: a new name for the city; new paid voice recordings; ChicagoVisualLab changes.
- Acceptance (owner tests): see the release notes of `u008`.
- Build required: yes (Win64), GitHub pre-release `u008`, `Chicago1932-U008-Windows.zip`.

### U007 - Beneath the Streets
- Status: Delivered (2026-12-18) as GitHub pre-release `u007`, branch `claude/chicago-unity-u007-beneath-the-streets`, not
  merged; build `8175c65`. Compile check and build passed. Smoke on `8175c65`, all with the screen locked: `u007` 47/49 (the
  two timed walks fail), `u006` 38/65, `u005` 41/42, `rooms` 3/5 and the default run 37/41. The U006 release fails the same
  timed checks on the same locked screen (`u006` the identical 27, `rooms` the same 2, the default run the same 4), so
  they are the lock, not U007; they need a run on an unlocked screen.
- Scope: sewers under Riverside, a freight tunnel under Halloran and Market, a subway with three stations and two trains that
  can be ridden, joined to cellars, the street and each other without teleporting; four smuggling runs from established
  contacts; a police book of places, vehicles and cases fed only by what was seen, with watches, checkpoints, roadblocks,
  stakeouts, raids and a sting; chases that follow Danny indoors, up stairs and down manholes; map, journal, sounds, saves.
- Out of scope: a city-wide network; a new name for the city; an economy; VisualLab styles.
- Acceptance (owner tests): the combined U006/U007 playtest, see the release notes of `u007`.
- Build required: yes (Win64), GitHub pre-release `u007`, `Chicago1932-U007-Windows.zip`.

### U006 - The Vertical City
- Status: Delivered (2026-12-18) as GitHub pre-release `u006`, branch `claude/chicago-unity-u006-vertical-city`, not merged;
  build `ff2ee30`. Compile check and build passed; smoke `u006` 65/65 and the default run (39 passed, 2 sound checks skipped:
  muted) on `ff2ee30`, `u005` 42/42 and `rooms`
  5/5 on `2fa19ff` (the same game; `ff2ee30` changes only the checks).
- Scope: a reusable system for buildings with floors; stairs that are walked, without a key; Danny's house as an apartment
  building with neighbours; the newspaper on three floors; the Hotel Bohemia on three floors; basements with places for
  later links underground; saves on every floor; one place for the city's name (the city will be renamed later).
- Out of scope: subway, sewers, smuggling routes and police surveillance (U007); a new name for the city; VisualLab styles.
- Acceptance (owner tests): see the release notes of `u006`.
- Build required: yes (Win64), GitHub pre-release `u006`, `Chicago1932-U006-Windows.zip`.

| ID | Title | Status | Version | Date | Notes |
| --- | --- | --- | --- | --- | --- |
| U001 | Riverside Ward playable in Unity | Delivered | - | 2026-12-13 | commit 8fc7119 |
| U001.5 | The whole ward lives in the background | Delivered | - | 2026-12-13 | commit 8a476a1 |
| U002 | The whole city, five connected districts | Delivered | - | 2026-12-14 | commit bbe0fca, branch `claude/chicago-unity-u002-full-city` |
| U002.5 | Streets of Chicago: wide streets, larger cars, car damage, drive-bys, crime record | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u0025-streets`; 0° character bakes not done (see ROADMAP) |
| U003 | The Underworld: police, arrests, the Thompson, car theft, six missions, the Journal | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u003-underworld`, pre-release `u003`; performance not measured (screen locked) |
| U004 | The Living City | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u004-living-city`, pre-release `u004` |
| U005 | Streets & Usability | Delivered | - | 2026-12-17 | branch `claude/chicago-unity-u005-streets-usability`, pre-release `u005` |
| U006 | The Vertical City | Delivered | - | 2026-12-18 | branch `claude/chicago-unity-u006-vertical-city`, pre-release `u006` |
| U007 | Beneath the Streets | Delivered | - | 2026-12-18 | branch `claude/chicago-unity-u007-beneath-the-streets`, pre-release `u007`; timed checks not run unlocked |
| U008 | The City Moves On | Delivered | - | 2026-12-18 | branch `claude/chicago-unity-u008-city-moves-on`, pre-release `u008` |
