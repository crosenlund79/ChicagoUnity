# Chicago, 1932 in Unity: where it stands

Reference: the Godot game (DudeThatsMyCar, `claude/chicago-good-night-build`, commit `4e0a402`), never changed.
Faithful first, better second.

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

## Feature parity after U002 (the whole city)

| Area | Godot | Unity U002 |
|---|---|---|
| Five districts in one connected world | yes, streamed | yes, streamed, no loading screens |
| Streets, buildings, alleys, bridges, river, props, signs, collisions | yes | same geometry and art |
| Camera, lighting, rain, fog, wet road, reflections, day and night, noir | yes | same |
| The El over Canal Market, trains and all | yes | yes |
| Danny: walk, run, aim, baked figures | yes | same |
| Driving | `CarModel`, 8 vehicles | same model |
| Parked cars in every district | yes | yes |
| Traffic, also between districts; crowd by place and hour | yes | same tables; people also walk across the borders |
| Combat | .45 and Thompson | .45 |
| Hand-made rooms | all | all |
| Ordinary rooms behind the doors, with opening hours, light switches, stairs | yes | yes |
| Talk | everybody | everybody in the rooms, plus Dutch and Feeney on the street; no mission or rumour lines |
| Rye trade, Rourke's cut, protection | yes | yes |
| Food, coffee, lodging talk and small purchases in the new districts | yes | yes |
| Sleep, clock, weather | yes | yes |
| City map (M): pan, zoom, districts, markers, Danny | yes | yes |
| Save / load, menus, options | yes | 3 slots and an autosave; U001.5 saves still load |
| Car damage in layers, smoke, fire | yes | yes since U002.5 (layered sedan; other cars smoke and darken) |
| Thompson and other weapons | yes | **no** |
| Gambling tables and slot machines | playable | **no**: furniture and people only |
| Doctor's and vet's treatment, wounds screen (C) | yes | **no** |
| Police, wanted level, arrests, envelopes for the law | yes | **no** |
| Missions, rumours, leads | yes | **no** |
| Taxi, delivery and freight work | yes | **no** |

## Known issues

- The roof sign of Dutch's Night Lunch has its first and last letters cut. The original Godot picture is the same.
- On Marlowe Avenue west of Halloran Avenue cars now and then wait for several seconds before they go on (U002;
  see the U002.5 report for the wide streets).
- U002.5: the characters are still the original's 10° bakes; true 0° overhead bakes need the Godot baker (BACKLOG).

Purchased Asset Store packages never go into this repository while it is public; `.gitignore` names the two that were tried.

## Next, in order (proposed)

1. **U003** Whatever the U002.5 playtest turns up, then police: patrols, witnesses (the incident record), wanted level,
   pursuit, arrest; the Thompson.
2. **U004** Missions, rumours and contacts; taxi, delivery and freight work.
3. **U005** Gambling tables, treatment and the condition screen, the remaining room interactions.

## Building and checking

- Editor: Unity 6000.7.0f1, scene `Assets/Chicago/Scenes/Riverside.unity`, menu or batch method
  `Chicago.EditorTools.ChicagoBuild.Windows`; output in `Builds/Chicago1932/` (not in git).
- `Chicago1932.exe -screen-fullscreen 0 -smoke <folder>` plays the game through its own controls and writes
  `report.txt` and screenshots there. Add `views` for the pictures only, or `city` (borders, a drive through all five
  districts, saves), `rooms` (every door), `sights` (a picture of each place), `traffic`,
  `living` (the people and cars round a drive), `crowd` (fifty rounds of coming and going), and since U002.5 `compare`
  (four street pictures; add `-narrow` for the original's widths), `damage` and `driveby`. Its saves stay in that folder.
- `-dev`: F9 a crew comes for Danny, F10 for somebody on the pavement, F11 two crews (one after a car), F12 the incidents.
- Your own sounds: `custom/audio/<same name>.wav|ogg|mp3` beside the exe, for example
  `custom/audio/weapons/pistol_shot.wav`. The names are the paths under `Assets/Chicago/Resources/Audio`.

## Code

`Simulation` holds the rules and knows nothing of the scene. `Game` holds the world, actors, vehicles, sound,
story, UI and saves. `Shaders` and `Game/World` draw it. Layout, vehicles and prices are data in `Resources/Data`.
