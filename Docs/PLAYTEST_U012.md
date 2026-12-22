# Playing Chicago, 1932: the U012 playtest

**Build:** [U012, The People of Chicago](https://github.com/crosenlund79/ChicagoUnity/releases/tag/u012).
Download `Chicago1932-U012-Windows.zip`, unzip it, run `Chicago 1932.exe`.

How to report and the general keys are in `PLAYTEST_U010.md`. This page covers what is new: Morten's U011 notes, then the
Character Studio. Older saves load, but copy one first. **Nobody has played this build yet.**

## 1. The city reacts (Morten's notes on U011)

| Note | What to try |
|---|---|
| Killing in public has consequences | Shoot somebody on a busy street. Those who saw it run, one of them fetches the police, and an officer comes to look. Shoot a policeman: every officer near hunts you for four minutes, and nobody looks away. |
| Bodies stay | Kill somebody, drive across town and come back: the body is still there. Once it is found, an officer comes, and later two coroner's men carry it off. At night the coroner collects what lies in the open. |
| Carjacking | Take a car with a driver in it. Danny steps to the door, pulls the driver out by the collar and throws him down backwards. The driver rolls, lies a moment, gets up and runs shouting for the police. Danny gets in afterwards. |
| Cars hurt people | Stand in the road. A car of the street knocks you down and hurts you; how badly depends on its speed and on whether it is a truck. Cars hit other people too, and a slow one only pushes. |
| Searching the dead | Walk up to a body and press E: "Search the body". Every body can be searched once. Cash goes into your money, cartridges into your spare rounds, and other things into your pockets. Items taken from a body that has been found are hot. |
| Getting rid of a body | Press E on a body and choose "Drag the body". While dragging you can put it in a car's trunk (at the back of the car), roll it into the river, stuff it in an ash can or barrel, or bury it in the cemetery. A body in a trunk stays there until you take it out again. Anyone who sees you calls the police. Drawing your gun or getting into a car makes Danny let go. |
| Inventory | **I** shows what Danny carries: money, guns and cartridges, things for the stories, and goods such as radios, with their value and whether they are hot. You can throw goods away from there. |
| Controls card | The card at the start closes with Esc or a click. Bring it back with F1, or with **Controls card** in the pause menu. |
| Bodies on the ground | Fallen people are drawn 15 % smaller, with the same proportions, and the blood pools under the torso. |

- Does the city's response feel fair? Is it too fast, too slow or too harsh?
- Did a body ever vanish when it shouldn't have?
- Is dragging too slow, or too easy?

## 2. The Character Studio

From the title, choose **Character Studio**. It has three pages, on the panel next to the figure. Dress the figure with the
designer's controls on the left and right.

- **Create citizen.** Start from a ready-made person. There are 15 of them (young or old, stout or lanky, office or dock), plus
  Mercer's, Rourke's and the Bird's builds. Give them a name and roles (Pedestrian, Worker, Dockworker, Clerk, Shopkeeper, Bartender,
  Croupier, Criminal, Police officer, Singer, Doctor or attendant). Set how often they turn up and whether they are switched on.
  Shape their build and face: height, build, shoulders, legs, head, jaw, nose, ears and brow. **Save citizen** draws their sprites
  straight away.
- **Named characters.** Pick Danny, Rourke, Augie or any of 29 others and dress them as you like. They keep everything else: name,
  words, voice, missions and friends. **Restore the original** gives back the picture they always had.
- **Manage.** Everything you have saved. You can edit, duplicate, delete (press twice to confirm), switch on or off, export one or
  all (to the Export folder and the clipboard), import from the Import folder, or paste from the clipboard.

**Back to the game** returns to the title. Citizens walk the streets in their roles, now and then, and never two of the same person at
once. A citizen in a role with a uniform wears it: police, workman, dock, bartender or croupier. In other roles they wear their own clothes.

The files are kept in `%USERPROFILE%\AppData\LocalLow\Chicago 1932\Chicago 1932\Characters`. Their drawn sprites are in `Cache` there.

- Did your citizens turn up where you expected? Too often, or too seldom?
- Did a citizen look like the figure you dressed? Check the face, the build and the colours.
- Did a named character's new look stay after you saved, quit and loaded again?

## 3. Not in this build

- A citizen's first sprites take about a second to draw. That happens on Save, or at the title after an update.
- Named characters who have no 3D figure of their own start from a generic man or woman.
- The city's crowds don't wear the studio's clothes unless they are a citizen you made: everybody else keeps the shipped sprites.
