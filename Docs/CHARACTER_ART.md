# Character art (U004)

## What was asked

Compare the existing baked figures with genuine 0° bakes from the original's character baker, and with a small
pixel-art experiment, for Danny, a policeman, a male and a female civilian, in a street, beside a car, under a streetlight
and indoors, walking and aiming. Then improve the production figures.

## The 0° bakes: not made

The baker is a Godot project (`tools/character_baker` in `DudeThatsMyCar`, `bake.gd` driving a 3D scene, `paint.py` for the
textures). Godot is cloud-only on this machine, so it cannot run here, and a 0° bake was **not** faked by rotating the
existing frames (each of the sheet's 16 directions is its own render; rotating one would show the light from the wrong
side). This stays on the backlog: a cloud session with Godot can bake the 0° set with the same script.

## The pixel-art experiment

`Tools/art/pixel_experiment.py` writes `Docs/art/u004_pixel_experiment.png`: each figure as the game draws it, beside the
same frame reduced to a third of its resolution with a 20-colour palette, no anti-aliasing and nearest-neighbour scaling,
on four backgrounds (asphalt, a red car's paint, a streetlight's pool and floorboards).

![Baked and pixel-art treatment](art/u004_pixel_experiment.png)

Findings:

- **The baked figures read better from above.** The hat brim, the shoulders and the hands are what tell a figure from its
  neighbour at the game's camera height. The pixel treatment loses the brim's roundness, the policeman's badge and the
  woman's fur collar, and the faces disappear.
- **The baked figures take the city's light.** Under the streetlight the baked shading follows the lamp. The pixel version
  goes flat and looks pasted on, and it would need its own lighting ramp per palette.
- **The pixel figures don't match the world.** Streets, cars and interiors are all baked or painted at the same
  resolution as the figures. Pixel people would need pixel streets.

Decision: **keep the baked 3D production style** (as the commission asked) and improve it.

## What was improved

- **Twenty recoloured variants** (`Tools/art/recolour_people.py`, contact sheet `Docs/art/u004_variants.png`): cloth is
  re-tinted toward a period colour (navy, brown, olive, camel, wine, teal, plum, emerald, rust, midnight blue) with each
  pixel's light and shade kept. Skin, white shirts and shadows are left alone, and the `_down` and `_aim` sheets get the
  same treatment so a figure looks the same lying down or aiming. Thirteen of them join the crowd lists in
  `appearances.json`, so each kind of passer-by now has 4 to 6 figures instead of 2 or 3.
- **No more twins among the named people.** Irv, Leon, Pratt, Moe, Red, Lucky Pete and the new Frankie Dunn each have
  their own variant. Before, Moe, Sal and Doc Pettibone all wore `whitecoat`, and Irv, Chu, Pratt and Leon all wore
  `clerk_a`. Sal (the barber) and Doc Pettibone keep their white coats, which suit their trades.
- **Stable small differences.** Every person has a build of ±5% and a skin and cloth tone of ±6%, taken from their seed, so
  the same passer-by looks the same each time they appear, and two people in the same figure look different.

![Variants (pairs: original, variant)](art/u004_variants.png)

## Gestures over the baked frames

The sheets hold standing, eight walking frames and sitting, in 16 directions. New frames need the baker, so U004 draws
gestures over the frames instead (`Person.Gestures`):

| Gesture | Where it is used |
| --- | --- |
| talk (sway and nod) | whoever Danny is talking to; patrons at the Owl and in the back rooms |
| drink (head back) | patrons, seated and standing |
| lean | Augie, Gus, Leo and the other people behind a counter, between customers |
| cheer / slump | the roulette regulars on a win or a loss |
| flinch, and a look toward the sound | everyone within about 360 px of a gunshot |
| recover (unsteady) | anyone getting up after being knocked down |
| cigarette (ember and smoke) | smokers indoors (about 3 in 10 patrons; never staff) |

On the street, smokers already had the crowd's cigarette glow (U002), which is kept, and flight, dodging and watching
come from `PedestrianBrain`.

## Not done (backlog)

- Genuine 0° bakes, and new baked frames for smoking, drinking, leaning, sitting at a bar, fleeing and celebrating. All
  need the baker, which needs Godot.
- The painted figures (the Bird and the singer) don't get the gestures.
