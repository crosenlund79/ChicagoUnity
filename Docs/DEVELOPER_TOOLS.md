# Developer Tools (U010.5)

A window for testing: every state of the game within reach without playing up to it.

## Starting it

> **Permanent requirement (Chris, U014), until Chris explicitly says otherwise:** every build has the complete cheat and developer menu,
> opened from **Options** and with **F10**, without `-dev` or any other switch. No milestone may remove it, hide it or cut down what it can do.
> `-smoke <folder> u014screens` checks it from an ordinary start.

- **Options > Cheats & developer tools** (Esc, Options), or
- **F10** while playing.

`-dev` is still there for work on the game itself. It only adds the overlay from the start, the label at the bottom right and a free frame rate:

- Command line, in the folder of the build: `"Chicago 1932.exe" -dev`
- Shortcut: right-click the exe > Create shortcut > Properties > add ` -dev` after the closing quote of **Target**.

`DEVELOPER MODE · F10` stands at the bottom right for as long as a game with `-dev` runs. The keys F3 to F12 below, F10 apart, work
with `-dev`, or once the window has been opened in this session, so that nobody presses them by accident.

## Keys

| Key | |
|---|---|
| **F10** | the Developer Tools window, open and closed (while playing, not on the title page or in a menu) |
| Esc | clears the search, then closes |
| Tab, Shift+Tab | next and previous section |
| Arrows, Enter | move between the buttons, press |
| / | search every section |
| F3 | the light overlay: frame rate, counts, incidents |
| F4 | the old painted look from the next start |
| F5, F6, F7 | steps of people round the view, cars, people in the ward |
| F8 | the background people by Burst or plain C# |
| F9, F11 | a drive-by crew after Danny; two crews at once |
| F12 | the night's incidents on the overlay |

F10 used to send a crew after a passer-by. That is now **Crime & Police > Drive-by at a passer-by**.

## Sections

| Section | What it does |
|---|---|
| Quick (always on top) | Heal, Add $100, Repair vehicle, Clear police, Teleport home, Set time 11 PM, Save test state |
| Player | heal, a wound, invulnerability, rested and sober, money ($10, $100, $1,000 or any amount), ammunition, the Thompson, rye |
| Vehicles | repair, damage, total or fetch Danny's car; Doyle's mechanic and tow truck; the city's tow truck; spawn any type; move a stuck car; every car near him with its owner and damage |
| World | hour, speed, weather, the city's incidents, street scenes, crowds and traffic, municipal jobs and crews, everything temporary back to ordinary |
| Travel | districts, landmarks, doors, interiors, subway, sewers, harbor, home; since U011 each new place by ward, and all of them onto the map or off it |
| Missions & Story | each job: where it stands, what it waits for, its own steps, a reset of that job only; the story's flags; since U011 each of the eight stories of the new places, to any of its steps |
| Quests | since U013: every quest by storyline, what it waits for and what is met; open the way, offer, start, do a step, choose an outcome, let it go by, go there, reset; the validator (`QUESTS.md`) |
| City Life | since U015: each encounter brought about, the houses that change set to any stage or moved on, every job taken, done or lost, the wear rested, a night for the debts, each debt put due, behind, disputed or paid (`LIVING_CITY_U015.md`) |
| Crime & Police | wanted level, heat, a squad car, coppers near, cases, witnesses, Danny's name, drive-bys and street fights, the gangs' relations |
| People | test people; everybody with a name: where they are, what they think of Danny, go there |
| Diagnostics | measurements, overlay, Burst, stress, look, memory, test state, a save written and read back, incidents |
| Help | this page, in short |

Every press answers at the bottom of the window: green for done, red with the reason when it could not be done.
Red buttons lose something and are asked for twice.

## Rules it keeps

- The world stands still while the window is open. Neither the mouse nor the keys reach the game.
- It uses the game's own cars, crews, coppers, jobs and doors. A vehicle it spawns is a vehicle like any other.
- **Saves.** Once a tool has changed the game, the autosave goes to a file of its own (`dev8.json`), so the player's
  `auto.json` stays as it was. Saves 1 to 3 can still be made from the pause menu, and then say "developer tools". The test
  state is `dev9.json`. Loading an ordinary save makes the game ordinary again.
- Spawned cars, test people, forced weather, speed, stress and invulnerability are never saved.

## Not there

- Stamina: the game has none. "Rested and sober" clears what there is (hours awake, drinks).
- Turning the clock back: an earlier hour is the next day's.

## For the programmer

`Testing/DevDesk.cs` lists the actions, `Testing/DevWindow.cs` draws them, `Core/Game.Dev.cs` and `Core/Game.DevStory.cs` do
them, `Testing/DevPanel.cs` starts it all, in every game. To add one: a method in `Game.Dev.cs` that returns what it did
(with `!` first when it could not), and a row in `DevDesk.cs`. `-smoke <folder> u0105` presses every one.
