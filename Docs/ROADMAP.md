# Chicago, 1932 in Unity: where it stands

Reference: the Godot game (DudeThatsMyCar, `claude/chicago-good-night-build`, commit `4e0a402`), never changed.
Faithful first, better second.

## In U001 (Riverside Ward)

| Area | Godot | Unity U001 |
|---|---|---|
| Streets, buildings, props, collisions | whole ward | same geometry and art |
| Camera, lighting, rain, fog, wet road, noir | yes | same, measured against Godot frames |
| Danny: walk, run, aim, baked 10 degree / 90 % art | yes | same |
| Driving | `CarModel`, 8 vehicles | same model (fixed drive within 0.01 px of Godot) |
| Car damage in layers, smoke, fire | Danny's sedan and one per district | intact look only |
| Traffic, crowd by hour, dodging, fleeing | yes | same rules |
| Combat | .45 and Thompson | .45 |
| Rooms | all | Copper Owl, Sal's, Danny's flat, Novak's, Lindqvist Hardware |
| Talk and trade | all contacts | Augie, Sal, Rourke, Eddie and others in the open rooms |
| Rye trade, Rourke's cut, protection | yes | yes |
| Sleep, clock, weather | yes | yes |
| Save / load, menus, options | yes | 3 slots and an autosave (its own file format) |
| Police, wanted level, arrests | yes | no |
| Missions, rumours, taxi and delivery work | yes | no |
| City map (M), condition screen (C) | yes | no |
| Other districts | yes | no |

## U001.5: performance

The whole ward lives in the background; only what is near Danny has bodies. Same rules, art and saves. Numbers,
reasons, limits and developer tools: `Docs/PERFORMANCE.md`.

## Next, in order (proposed)

1. **U002** Whatever the U001 playtest turns up; layered car damage; the closed Riverside rooms.
2. **U003** Police: patrols, witnesses, wanted level, arrest; the Thompson.
3. **U004** Missions, rumours, deliveries and taxi work; condition screen.
4. **U005** The other districts, streamed, with the city map.

## Building and checking

- Editor: Unity 6000.7.0f1, scene `Assets/Chicago/Scenes/Riverside.unity`, menu or batch method
  `Chicago.EditorTools.ChicagoBuild.Windows`; output in `Builds/Chicago1932/` (not in git).
- `Chicago1932.exe -screen-fullscreen 0 -smoke <folder>` plays the game through its own controls and writes
  `report.txt` and screenshots there. Add `views` for the pictures only. Its saves stay in that folder.
- Your own sounds: `custom/audio/<same name>.wav|ogg|mp3` beside the exe, for example
  `custom/audio/weapons/pistol_shot.wav`. The names are the paths under `Assets/Chicago/Resources/Audio`.

## Code

`Simulation` holds the rules and knows nothing of the scene. `Game` holds the world, actors, vehicles, sound,
story, UI and saves. `Shaders` and `Game/World` draw it. Layout, vehicles and prices are data in `Resources/Data`.
