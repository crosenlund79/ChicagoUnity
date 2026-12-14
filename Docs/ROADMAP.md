# Chicago, 1932 in Unity: where it stands

Reference: the Godot game (DudeThatsMyCar, `claude/chicago-good-night-build`, commit `4e0a402`), never changed.
Faithful first, better second.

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
| Car damage in layers, smoke, fire | yes | **no**: intact look only |
| Thompson and other weapons | yes | **no** |
| Gambling tables and slot machines | playable | **no**: furniture and people only |
| Doctor's and vet's treatment, wounds screen (C) | yes | **no** |
| Police, wanted level, arrests, envelopes for the law | yes | **no** |
| Missions, rumours, leads | yes | **no** |
| Taxi, delivery and freight work | yes | **no** |

## Known issues

- The roof sign of Dutch's Night Lunch has its first and last letters cut. The original Godot picture is the same.
- On Marlowe Avenue west of Halloran Avenue cars now and then wait for several seconds before they go on.

Purchased Asset Store packages never go into this repository while it is public; `.gitignore` names the two that were tried.

## Next, in order (proposed)

1. **U003** Whatever the U002 playtest turns up, then police: patrols, witnesses, wanted level, pursuit, arrest; the
   Thompson and layered car damage, which a pursuit needs.
2. **U004** Missions, rumours and contacts; taxi, delivery and freight work.
3. **U005** Gambling tables, treatment and the condition screen, the remaining room interactions.

## Building and checking

- Editor: Unity 6000.7.0f1, scene `Assets/Chicago/Scenes/Riverside.unity`, menu or batch method
  `Chicago.EditorTools.ChicagoBuild.Windows`; output in `Builds/Chicago1932/` (not in git).
- `Chicago1932.exe -screen-fullscreen 0 -smoke <folder>` plays the game through its own controls and writes
  `report.txt` and screenshots there. Add `views` for the pictures only, or `city` (borders, a drive through all five
  districts, saves), `rooms` (every door), `sights` (a picture of each place), `traffic`,
  `living` (the people and cars round a drive), `crowd` (fifty rounds of coming and going). Its saves stay in that folder.
- Your own sounds: `custom/audio/<same name>.wav|ogg|mp3` beside the exe, for example
  `custom/audio/weapons/pistol_shot.wav`. The names are the paths under `Assets/Chicago/Resources/Audio`.

## Code

`Simulation` holds the rules and knows nothing of the scene. `Game` holds the world, actors, vehicles, sound,
story, UI and saves. `Shaders` and `Game/World` draw it. Layout, vehicles and prices are data in `Resources/Data`.
