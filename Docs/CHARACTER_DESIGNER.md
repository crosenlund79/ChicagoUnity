# MC001: Character and costume designer (experiment)

Branch `experiment/character-designer` (MC001.1; it goes on from `experiment/modular-characters`), not merged. A program of its own beside the game: it starts nothing of the campaign and touches
no save. How the figures work is in [MODULAR_CHARACTERS.md](MODULAR_CHARACTERS.md).

![The designer](img/mc001/designer.png)

## Using it

- **Left:** who, what there is to wear, and what is worn, outermost first. *Shown/hidden* hides a garment without taking it off, *x* takes
  it off. *Uncover* hides what lies over the garment picked; *Show all* brings it back.
- **Right:** the garment picked, the same controls for every layer. `<` and `>` change its style (the button between them lists all the
  styles at the left). Below that its materials (cloth, trim, buttons, buckle), each with a colour, RGBA (0 to 255), opacity, smoothness,
  sheen, material, texture and pattern of its own. Trimmings follow the cloth's opacity until they get one of their own. *Reset garment*
  brings back what the wardrobe has.
- **Underneath** there are separate layers, each chosen by itself: the **base layer** (next to the body, three styles), the underlayer
  (slips, camisoles, undershirts), the lower underlayer (briefs, bloomers, drawers), brassiere, corset or girdle, stockings or socks,
  garters. Ready-made outfits leave the base layer as it was chosen.

  ![The underlayers, front and back](img/mc001/designer_underlayers.png)

- A garment taken off, or changed for another style, comes back as it looked when it was last worn.
- **Middle:** drag to turn and tilt, wheel to zoom, right button to move up and down. Keys: 1 to 5 the characters, Space pause, F5 reload files.
- **Below:** views, idle, walk, sit, three lights, a random outfit, saving, loading, export and import.

## Files

Everything is in the folder `Configurations` beside the program (if that cannot be written to: in the user's
`AppData\LocalLow\...\Chicago 1932 - Character Designer MC001\Configurations`). In the Editor it is always the second.

| Place | What |
| --- | --- |
| `Characters/*.json`, `Outfits/*.json` | What was saved. A file put here shows up in *Load* at once |
| `Import/*.json` | Files for *Import*; characters, outfits or a whole collection. *Import* also takes the clipboard |
| `Export/` | Where *Export* writes (and it copies the text to the clipboard) |
| `Fabrics.json` | The fabric presets; change them or add your own |

**To bring a design in:** put the file in `Import` and press *Import*, or copy its text and press *Import*, *From the clipboard*. Nothing
saved is ever replaced by an import: another design with the same id is kept beside it as `id-2`.

**To change one by hand:** load it, edit the file, press *Reload files* (F5). Nothing is compiled. A file only needs what differs:

```json
{
  "format": "chicago1932.character",
  "name": "Miss Cole",
  "basedOn": "woman",
  "garments": [
    { "garment": "silk_slip" },
    { "garment": "day_dress", "price": 12.5,
      "materials": [ { "channel": "cloth", "rgba": [40, 70, 110, 255], "fabric": "silk", "smoothness": 50, "sheen": 60, "pattern": "dots" } ] },
    { "garment": "heels" }
  ]
}
```

- `basedOn`: `mercer`, `rourke`, `man`, `woman` or `bird`. An outfit has `"format": "chicago1932.outfit"` and `"body": "man"` or `"woman"`.
- `garment`: the id shown under the garment's name on the right. Ids do not change.
- `smoothness`, `sheen`: 0 to 100. The fourth number of `rgba` is the garment's opacity; what a sheer fabric lets through comes on top. `"visible": false` hides a garment.
- `fabric` says how the sheen behaves and how much the cloth lets through by itself; the preset's smoothness, sheen and texture are set
  when its button is pressed, so a file gives them itself.
- `version`: 2 now. Files of the first designer (1, or no number) are read as they looked: they get the fitted base layer in place of the
  old linen, which was part of the body, and their thin fabrics keep their thinness. Saving writes them as 2.
- What is missing from the wardrobe or does not fit is left out, and named at the bottom. A broken file changes nothing.
- For later, read by nothing: `description`, `occupations`, `maySpawn`, `spawnWeight`, and a garment's `price`.

## How it is made

- `Assets/Chicago/Characters/Designer/`: the stage (`CharacterDesigner`, on the testing room's), the controls, the files, the checks.
  Scene `Scenes/CharacterDesigner.unity`, which is not in the game's build settings.
- **Materials** belong to one garment of one figure. The assets and everybody else stay as they are.
- **See-through cloth** is drawn from the inside out; each garment first writes its depth, so it is one layer however many pieces it is
  sewn from. It stops hiding what is under it, and its shadow gets thinner. An opaque garment still hides it, which prevents clipping.
  What is drawn is the garment's opacity times what its material lets through.
- **Fabrics** are in the figures' own shader: silk shines along its threads, satin reflects, velvet catches light at its edges, lace has
  holes. The render pipeline was not touched.

  ![Cotton, wool, linen, silk, satin, lace, sheer, velvet and leather, in the three lights](img/mc001/designer_fabrics.png)

- **The figures are dressmaker's forms** from under the arms to the hips: a plain shape with a seam, always solid. It is the body, not a
  garment; its colour and material can be changed (*Body*, *form*). It shows when the base layer is taken off, hidden or thin.

  ![Thin silk over satin, lace under satin, and others, from both sides](img/mc001/designer_through.png)


## Building and checking

`Chicago.Characters.EditorTools.CharacterRoomBuild.DesignerWindows` (batch, with `-roomOut FOLDER`), or the menu *Chicago, Characters*.
The program checks itself with `-roomtest FOLDER -designs FOLDER`: report and pictures go into the folder, exit code 0 is good.

## Limits

- Stylised figures: cloth does not fold, hands have no fingers, and thin gaps or touching layers can show where many underlayers are
  worn together or in a deep sitting pose.
- One garment in each layer: a corset or a girdle, a slip or a camisole. Accessories: any number.
- A few kinds have one style only: sock suspenders, the garter belt and small accessories.
- A body's build (height, girth, face) cannot be changed here. Five characters, no new ones from nothing.
