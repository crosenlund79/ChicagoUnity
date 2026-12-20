# MC001: Modular characters (experiment)

Branch `experiment/modular-characters`, local only, from `cb3def9` (U011). An experiment beside the game: nothing in the campaign
uses it, no game file was changed for it, and no save is read or written.

**What it is:** people put together at run time from a body, a head, hair and separate pieces of clothing, which can be put on, taken
off, recoloured and swapped while the game runs. A testing room shows five of them. The same figures can be drawn as the game's own
pixel sheets, so an outfit made here can end up in the city.

The costume designer built on this (fabrics, see-through cloth, 30 more garments, designs as JSON files) has its own short guide:
[CHARACTER_DESIGNER.md](CHARACTER_DESIGNER.md).

(MC001.1: the linen that covered the trunk is a garment now, the base layer, `Slot.BaseLayer`; everybody wears one unless it is taken off.)

![The five characters](img/mc001/line_up.png)

- [1. How people are made in the game today](#1-how-people-are-made-in-the-game-today)
- [2. How the modular system is built](#2-how-the-modular-system-is-built)
- [3. Where things are](#3-where-things-are)
- [4. Adding clothing](#4-adding-clothing)
- [5. Outfits](#5-outfits)
- [6. Models made outside Unity](#6-models-made-outside-unity)
- [7. Changing clothes from C#](#7-changing-clothes-from-c)
- [8. What can be set in the Inspector](#8-what-can-be-set-in-the-inspector)
- [9. The testing room](#9-the-testing-room)
- [10. Building and checking](#10-building-and-checking)
- [11. Limits](#11-limits)

## 1. How people are made in the game today

What MC001 found in U011 (the figures are U008.5's; nothing about them changed since).

| Question | Finding |
| --- | --- |
| What is on the screen? | Flat pictures. `Person.cs` shows one cell of a pixel sheet with a `SpriteRenderer`. There is no mesh, skeleton or Animator in the game. |
| Where do the sheets come from? | An Editor-only baker: `Editor/Baker/FigureRig.cs` builds a figure of simple solids on joints, `PixelBaker.cs` photographs it straight down, `Tools/art/pixel_people.py` turns that into pixel art. |
| Sheets per person | Main (16 directions x 10 poses: standing, 8 steps, seated; 48 x 54), and for some `_aim`, `_tommy` (60 x 60) and `_down` (72 x 72). |
| Is clothing separate? | No. The baker reads one `Outfit` record per person and draws coat, trousers and hat as the body. The trunk **is** the coat: there is nothing beneath it. In the game it is fused into the pixels. |
| Shared skeleton? | Yes, in the baker: every figure has the same joints and the same pose functions. The game itself has none. |
| Proportions | Four numbers per person in the baker: height, girth, woman, child. Fixed once baked. |
| Colours and materials | Hex colours per outfit, with a weave (tweed, chalk stripe, herringbone). Fixed once baked. |
| Hair, hats, accessories | Choices in the same record (hair style, hat kind, scarf, glasses, handbag). Not separable afterwards. |
| Who is who | Danny Mercer is the sheet `mercer`, Rourke is `boss`. People in the street draw from a list (`gent_a`, `lady_b` and so on); 20 of the 49 figures are recolourings of others. The Bird (`bird`), who sings at the Copper Owl, is the named woman with a figure of her own. |
| Animations | Standing, walking, seated, aiming (standing and walking), the Thompson, lying. Running is the walk played faster. Gestures are a tilt of the picture. There is no reaching, standing up or turning. |

So clothing could not be changed in the game as it is: every change means a new bake in the Editor. But the baker already had a common
set of joints, poses and measures. MC001 moves that to run time and takes the clothes off it.

## 2. How the modular system is built

```
CharacterDefinition        who: height, girth, skin, hair colour, head, hair, default outfit
        |
ModularCharacter           the figure: 16 joints, and what it wears
   Root > Hips > Chest > Head, LeftUpperArm > LeftForearm > LeftHand, ...
        |
   WornItem (one per piece)    ClothingItem + its colour changes
        |
   WornPart (its pieces)       one mesh on one joint, in one Region, in one colour channel
```

- **Slots.** Base body, head, hair, facial hair, hat, eyewear, underlayers, socks or stockings, shirt, trousers, skirt, dress,
  neckwear, waistcoat, jacket, coat, shoes, gloves, accessories. One item per slot; accessories take any number.
- **Never empty:** base body, head and underlayers. Somebody undressed completely stands in a union suit or a slip. The body's trunk
  is a tailor's dummy in linen, never skin.
- **Never touched by an outfit:** base body, head, hair, facial hair, height and girth. That is what keeps a person the same person.
- **Layers.** Each item says which regions it *covers*; what lies under those regions is not drawn. A shirt under a coat exists (its
  cuffs, collar and front show) but its sleeves are not drawn inside the coat's.
- **Lying on the body.** Lapels, ties, belts and straps are pieces of the body's own surface, a few millimetres out (`BodyShape`).
- **Skirts and coats** are made anew for each pose round the legs (`Drape`), so a knee does not come through when somebody runs or sits.
- **Colours.** An item has named channels (`cloth`, `buttons`, `band`). `skin` and `hair` always take the person's own colour.

| File (`Assets/Chicago/Characters/`) | What it does |
| --- | --- |
| `Runtime/ModularCharacter.cs` | The component and the API |
| `Runtime/ClothingItem.cs`, `OutfitPreset.cs`, `CharacterDefinition.cs`, `WardrobeCatalog.cs` | The four kinds of asset |
| `Runtime/Slots.cs` | Slots, regions, joints, the order of the layers |
| `Runtime/Cut.cs`, `Tailor.cs`, `Tailor.Cuts.cs` | The built-in cuts and how they are made |
| `Runtime/BodyShape.cs`, `Measures.cs`, `Drape.cs`, `Solid.cs` | The body's surface, its sizes, hanging cloth, solids |
| `Runtime/FigurePose.cs`, `FigureMotion.cs` | Poses and motions |
| `Runtime/PixelFigure.cs` | Draws a figure as the game's pixel sheets |
| `Room/` | The testing room, its controls and its checks |
| `Editor/` | Making the first assets, keeping the catalogue, the scene and the build |

## 3. Where things are

Everything that describes people and clothes is a ScriptableObject under `Assets/Chicago/Characters/Data/`:

| Folder | Asset | Holds |
| --- | --- | --- |
| `Items/` | `ClothingItem` | One piece: slot, whom it fits, cut, colours, parts, models, what it covers |
| `Outfits/` | `OutfitPreset` | A list of items, each with its own colours if wanted |
| `Characters/` | `CharacterDefinition` | A person |
| `External/` | models | Files made outside Unity |
| `Wardrobe.asset` | `WardrobeCatalog` | The lists of all of them. Kept complete by itself; never edit it by hand |

The catalogue is referred to by the scene and is not in a `Resources` folder, so the campaign's build does not contain it. (The code
is compiled into it, as all of the project's is; nothing there calls it.)

`Editor/WardrobeSeed.cs` made the first assets. From then on **the assets count**, not that table:
*Chicago > Characters > Add missing wardrobe assets* only adds what is missing. *Start the wardrobe over* puts MC001's values back.

## 4. Adding clothing

No code is needed for the first two ways.

**A. A variant of something there is.** Duplicate an item (Ctrl+D), then change **Id** (it must be unique), **Title**, and what
should differ: colours, weave, length, sleeves. It appears in the room the next time you press Play.

**B. From simple parts.** *Create > Chicago > Characters > Clothing item*, **Cut** = `None`, and fill in **Parts**: a shape, its size, the
joint it hangs on, its place (metres from the joint, forward is +Z) and its colour channel. *Mirrored* makes the other side too.
Example: `Items/carnation.asset`.

**C. A new cut, in code.** For something the parts cannot do:

1. Add a name at the **end** of the enum in `Runtime/Cut.cs` (the assets store its number).
2. Make it in `Tailor.Cuts.cs`. `Lay` puts a piece on the body's surface, `Stick` a thing on its front, `Add` a solid on a joint,
   `Hang` a skirt:

```csharp
case Cut.Cravat:
    Lay("cravat", Region.Front, C("cloth"),
        m.Shape.PatchX("cravat", m.Neck - .12f, m.Neck, y => (-.03f, .03f), .007f));
    Stick("pin", Region.Front, C("metal"), Ball(.006f), 0, m.Neck - .06f, .009f);
    break;
```

3. Make an item with that cut and with the channels it uses (`cloth`, `metal`).

**Check these every time**

| Field | Why |
| --- | --- |
| **Covers** | The regions of the layers below that this hides. Too few: the shirt shows through the coat. Too many: holes. Copy it from a similar item. |
| **Displaces** | Slots that must be empty for it. A dress displaces shirt, skirt, trousers and waistcoat. |
| **Fits** | Man, Woman or both. `Equip` refuses the rest. |

The Console names anything wrong with an asset when the catalogue is rebuilt: an id used twice, a missing model, a channel that
does not exist.

## 5. Outfits

**Make one:** *Create > Chicago > Characters > Outfit*, give it an **Id** and **Title**, say whom it **Fits**, and list its **Items**. Under an item, an
**Override** changes one channel's colour, weave or material for this outfit only; the item itself stays as it is.

**Change one:** edit that list. Nothing else refers to its contents.

**Give it to somebody:** set **Default Outfit** on the character's asset. That is also what *Reset* goes back to.

An outfit replaces everything worn except who the person is. A slot it does not mention ends up empty, except the underlayer, which
stays.

What there is: for men ![Men's outfits](img/mc001/outfits_men.png) and for women ![Women's outfits](img/mc001/outfits_women.png)

## 6. Models made outside Unity

Blender, Maya or a shop's model: anything Unity imports. Purchased packages must not be committed (the repository is public).

1. Put the file in `Data/External/`. One unit is a metre.
2. Make a clothing item with **Cut** = `None` and add the model under **Prefabs**.
3. Choose the **Joint** it hangs on, and its position and rotation from there.
4. **Channel**: name one of the item's channels to colour the model through the wardrobe, or leave it empty to keep the model's own
   materials.

The example is `Items/top_hat.asset` with `External/top_hat.obj`: on the joint `Head`, 7 cm up.

**A garment with bones** (a skinned mesh): tick **Follow Bones**. Its bones are matched to the figure's joints *by name*, so call them
`Root`, `Hips`, `Chest`, `Head`, `LeftUpperArm`, `LeftForearm`, `LeftHand`, `LeftThigh`, `LeftShin`, `LeftFoot` and the same with
`Right`. Model it in the rest pose (arms straight down). An unknown bone is named in the Console.

Models may bring their own materials. The pixel sheets then use that material's base colour, not its texture.

## 7. Changing clothes from C#

Everything is in `Chicago.Characters`. Your asmdef needs a reference to `Chicago.Characters`.

**Make a character**

```csharp
using Chicago.Characters;
using UnityEngine;

public class Wardrobe : MonoBehaviour
{
    [SerializeField] WardrobeCatalog catalog;      // Data/Wardrobe.asset
    ModularCharacter danny;

    void Start()
    {
        danny = new GameObject("Danny").AddComponent<ModularCharacter>();
        danny.Setup(catalog, catalog.Character("mercer"));          // in the default outfit
        danny.gameObject.AddComponent<FigureMotion>().motion = Movement.Walking;
    }
}
```

**Put on, take off, replace**

```csharp
danny.Equip("overcoat");             // by id; whatever was in the slot comes off
danny.Equip(someClothingItem);       // or by asset
danny.Unequip(Slot.Hat);             // a slot
danny.Unequip("scarf");              // one of several accessories
bool hat = danny.Worn(Slot.Hat) != null;
bool scarf = danny.Wears("scarf");
```

`Equip` returns false if there is no such item or it does not fit. `Unequip` returns false for the slots that are never empty.

**Colours, weave, material**

```csharp
danny.SetColour(Slot.Hat, "band", new Color(.6f, .1f, .1f));
danny.SetColour("overcoat", "cloth", Color.grey);
danny.SetPattern("overcoat", "cloth", "herringbone");   // Weave.Names lists them
danny.SetMaterial("overcoat", "cloth", myMaterial);      // a material of your own
danny.ClearChanges("overcoat");                          // the item's own colours again
```

These change this figure only, never the asset and never another figure of the same person.

**Outfits**

```csharp
danny.Apply("policeman");            // a disguise
danny.ResetAppearance();             // the default outfit, and any hair or beard put back
```

**Several changes at once** (made once, and `Changed` is raised once):

```csharp
danny.Batch(() =>
{
    danny.Unequip(Slot.Coat);
    danny.Equip("shirt_rolled");
    danny.Equip("braces");
});
```

**When something happens in the game**

```csharp
void OnEnable()  => danny.Changed += Redraw;
void OnDisable() => danny.Changed -= Redraw;

void OnEnterClub()  { before = danny.Capture(); danny.Apply("formal"); }
void OnLeaveClub()  { danny.Restore(before); }
Appearance before;
```

**Remember it.** `Capture()` gives an `Appearance` that goes through `JsonUtility`. MC001 does not write it into the campaign's saves.

```csharp
string json = JsonUtility.ToJson(danny.Capture());
danny.Restore(JsonUtility.FromJson<Appearance>(json));
```

A material of your own (`SetMaterial`) is not in it; the rest is.

**Hang something on a joint, hold a pose**

```csharp
lantern.SetParent(danny.Socket(FigureJoint.RightHand), false);

var pose = new FigurePose();
Poses.Sit(pose, danny.PoseBody);
danny.SetPose(pose);                 // without a FigureMotion, or with it switched off
```

**As the game's pixel people**

```csharp
using var pixels = new PixelFigure(catalog);
Texture2D sheet = pixels.Bake(danny, PixelFigure.Main);   // 16 directions x 10 poses, laid out as Resources/Art/px/people/mercer.png
```

A main sheet takes about a quarter of a second here, so bake when clothes change, not every frame.

## 8. What can be set in the Inspector

**Clothing item**

| Field | Meaning |
| --- | --- |
| Id, Title | Id: unique, for code and saves. Title: for people |
| Slot, Fits | Where it goes, and on whom |
| Cut | A built-in pattern, or `None` for parts and models only |
| Settings | Length and flare of a skirt or coat (metres), sleeves, collar, double-breasted, belt, brass buttons, fur cuffs, size of a hat or jaw |
| Channels | Named colours with roughness, metal, a weave, and a material if it should not be drawn by ours |
| Parts | Simple solids on joints |
| Prefabs | Imported models |
| Covers, Displaces | See [4](#4-adding-clothing) |
| Away When Hands Full | Not shown while both hands carry something (a handbag) |

**Outfit preset:** Id, Title, Fits, Items with Overrides (channel; colour; weave; material).

**Character:** Id, Title, Body, Height (1 = the standard figure), Girth, Skin, Hair Colour, Base Body, Head, Hair, Facial Hair,
Default Outfit, Shipped Sheet (the game's sheet to compare with; may be empty).

**On a figure in the scene:** `FigureMotion` has Motion and Paused. `ModularCharacter` is set up from code. **On the testing room:** the catalogue, the
camera, and Cast, who stands in it by id.

## 9. The testing room

![The testing room](img/mc001/room.png)

Scene `Assets/Chicago/Characters/Scenes/CharacterRoom.unity`, or *Chicago > Characters > Open the testing room* and Play.

| Where | What |
| --- | --- |
| Left | Who (keys 1 to 5), all side by side, outfits, reset (R), motions, pause (Space), three lights |
| Right | Every slot: `<` and `>` change it, `x` empties it, its name opens its colours. Accessories below: any number |
| Below that | The chosen item's channels, 24 colours, red-green-blue sliders, weave, and its own colours back |
| Bottom | Turn, camera height, distance. Or drag and use the wheel |
| Middle (can be hidden) | What each slot wears and changed, the joints with everything that hangs on them, and the figure as pixel art beside the game's own |

*Skirts as baked* shows coats as stiff as the game's sheets have them.

## 10. Building and checking

The room has a build of its own. It is in neither the game's scene list nor its build.

```powershell
# the Editor must be closed
Unity.exe -batchmode -quit -projectPath . -logFile room.log `
  -executeMethod Chicago.Characters.EditorTools.CharacterRoomBuild.Windows -roomOut C:/FrogBox/Builds/ChicagoUnity/ModularCharacters-MC001
```

The build's checks take about 12 seconds and need no display. They write `report.txt` and pictures, and exit with 0 or 1:

```powershell
Chicago1932-ModularCharacters.exe -batchmode -roomtest C:\some\folder
```

They cover every item and outfit on everybody it fits, reset and restore, independence of two figures, the same body in every outfit,
thighs and knees against the cloth in every motion, hidden layers, the imported hat, a skinned garment, the figures against the shipped sheets, what
changes cost, whether 300 random changes leave anything behind, whether guns, crate and glass are in the hands, and the room's controls,
pressed where the mouse would find them. Without `-batchmode` they also look at the window itself.

## 11. Limits

- **The game does not use any of this.** To do so, `Person` would need to take a sheet from `PixelFigure` instead of from `Resources`.
- **The figures are still simple solids.** They were meant to be seen from straight above, some 30 pixels tall. In the room they hold up
  at the distance of a whole figure; hands are mittens, faces do not move and there are no separate fingers.
- **The Thompson is held differently here than in the shipped sheets.** The baker's arms point straight ahead, some 65 cm apart, with the gun
  hanging between them; from above that passes. Living figures have both hands on it (`Poses.HoldThompson`); the sheets keep the old pose.
- **Arms are not checked against the body.** Only legs are kept inside the cloth. In wide gestures a sleeve can cross a coat's front.
- **No wind and no swing:** cloth follows the pose, not the movement before it.
- **Five characters, men and women only.** The baker's children are not carried over.
- **Each figure is many small meshes** (about 75 drawn, some 50 materials). Fine for a room, not for a crowd in the round. In the city the
  pixel sheet is one sprite, as now.
- **Running, reaching, standing up, turning and carrying are new** and have no sheets in the game.
