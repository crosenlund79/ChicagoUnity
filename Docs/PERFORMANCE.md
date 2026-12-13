# U001.5: performance and the living ward

## What changed

People and cars now exist at three levels. They change level only out of sight.

| Level | Who | What runs |
|---|---|---|
| Active | in view, and 90 px beyond | everything, 60 times a second, exactly as in U001 |
| Nearby | the band beyond that (people up to 480 px, cars up to 700 px) | same bodies and minds; people think 15 times a second |
| Background | the rest of the ward | numbers in arrays: lane, place, pace, pause; no scene objects, no physics |

Everyone in the ward exists all night. Someone Danny walks away from goes on along their street and can be met
again, with the same clothes and the same wounds. They go indoors and come out as the hour asks, at the density the
original's tables give. U001 invented its passers-by round the view and deleted them behind it.

| File | Does |
|---|---|
| `Simulation/Population.cs` | background people and cars: plain structs in native arrays, Burst jobs |
| `Game/Life/Residents.cs` | who is out, where and as what, by the original schedule tables |
| `Game/Life/Crowd.cs` | gives residents who come near a pooled body, and takes it back |
| `Game/Life/Traffic.cs` | the same for cars; a map of obstacles so drivers look only at what is ahead |
| `Game/World/Ground.cs` | a map of where nothing solid is near, so people on open pavement skip the physics |

Danny, named people, talk, trade, rooms, guns, driving and saves are untouched ordinary C#. So is the rendering:
profiling showed it was never the bottleneck. The save format did not change.

## Before and after

Core i5-12600K, 16 GB, RTX 3070 Ti, DX12, 1280x720, Ultra, Unity 6000.7.0f1, Mono, no vsync. Standalone release
builds of both versions running the same benchmark file back to back, 8 s a scene (20 s driving). One run each:
differences under about 5 % are noise.

| Scene | FPS | 99 % of frames under (ms) | Main thread (ms) | Street simulation (ms a step) | Drawing people (ms) | People / cars near | Background people |
|---|---|---|---|---|---|---|---|
| Normal, night, rain | 1335 → 1404 | 1.21 → 1.08 | .63 → .58 | .114 → .099 | .017 → .013 | 20/5 → 22/3 | 0 → 62 |
| Normal, noon | 1436 → 1573 | 1.17 → .99 | .61 → .55 | .107 → .079 | .012 → .012 | 18/4 → 20/2 | 0 → 127 |
| Normal, driving | 1380 → 1417 | 1.27 → 1.12 | .65 → .62 | .123 → .094 | .014 → .019 | 23/5 → 31/4 | 0 → 90 |
| 100 people | 1089 → 1147 | 1.49 → 1.39 | .81 → .76 | .351 → .249 | .062 → .073 | 112 → 128 | 0 → 654 |
| 250 people | 853 → 953 | 2.09 → 1.70 | 1.02 → .90 | .761 → .500 | .141 → .150 | 261 → 293 | 0 → 1671 |
| 500 people | 558 → 689 | 5.62 → 2.73 | 1.73 → 1.36 | 1.883 → 1.103 | .297 → .309 | 511 → 608 | 0 → 3342 |
| 25 cars | 1270 → 1486 | 1.58 → 1.08 | .70 → .60 | .221 → .140 | .017 → .016 | 18 → 9 cars | 0 → 91 |
| 50 cars | 1216 → 1413 | 1.46 → 1.14 | .74 → .66 | .419 → .194 | .015 → .013 | 43 → 23 cars | 0 → 91 |
| 100 cars | 919 → 1215 | 2.62 → 1.30 | 1.05 → .78 | 1.013 → .263 | .021 → .018 | 93 → 38 cars | 0 → 89 |
| 250 people, 50 cars | 716 → 872 | 3.50 → 2.11 | 1.32 → 1.06 | 1.562 → .816 | .151 → .166 | 262/43 → 307/23 | 0 → 1810 |
| 500 people, 100 cars | 400 → 606 | 7.37 → 3.79 | 2.41 → 1.62 | 4.057 → 1.860 | .327 → .344 | 510/93 → 607/38 | 0 → 3592 |
| 250 people, gunfire | 799 → 1067 | 3.00 → 1.89 | 1.19 → .86 | 1.243 → .651 | .138 → .125 | 262 → 305 | 0 → 1667 |
| 250 people, driving | 1048 → 904 | 2.44 → 1.97 | .91 → 1.03 | .708 → .579 | .087 → .196 | 129 → 324 | 0 → 1563 |
| 500 over the ward | 1014 → 1253 | 2.59 → 1.26 | .90 → .69 | 1.487 → .243 | .114 → .057 | 512 → 75 | 0 → 441 |
| 2,000 over the ward | 262 → 938 | 10.21 → 1.82 | 3.31 → .95 | 7.727 → .597 | .522 → .179 | 2010 → 285 | 0 → 1743 |
| 10,000 over the ward | not run → 340 | 5.99 | 2.84 | 3.069 | .804 | 1509 | 8454 |

- **One scene has a lower average frame rate:** driving through a 250-strong crowd. U001 could not refill the
  pavements at that speed (129 people near the car against 324 now). The new version simulates and draws 2.5 times as many,
  and its worst frames are still shorter.
- "Near" for cars fell because distant ones no longer need a body. All of them keep driving.
- **Garbage** (development builds): 3,300 to 4,100 bytes a frame → 15 to 35 in normal play, about 270 with 500 people
  and bodies changing hands.
- **Memory**: no real difference in normal play (302 → 306 MB); 4 % more at 500 people and 100 cars (340 → 353 MB)
  with 3,600 more people; 4 % less at 2,000 (364 → 352 MB).
- **Draw calls** in normal play are unchanged (240 → 242). With crowds they follow the people in view.
- **Building the ward** still takes about 0.5 s.

## Why this technology

Two measurements: a throwaway project with the same walking rule in every style, and the real population code in the game
(`-wardbench`).

One update of everyone, microseconds:

| People | C# | Burst, main thread | Burst, parallel | ECS, main thread | ECS, parallel |
|---|---|---|---|---|---|
| 100 | 3.0 | .5 | 3.8 | .6 | 6.6 |
| 1,000 | 25.6 | 3.6 | 3.7 | 3.6 | 3.2 |
| 10,000 | 256 | 34 | 24 | 34 | 36 |
| 50,000 | 1276 | 174 | 46 | 204 | 76 |

In the game, one 60 Hz step of the background (a fifteenth of the people each time):

| People | Burst | C# |
|---|---|---|
| 150 | .24 | .87 |
| 1,000 | .91 | 4.4 |
| 10,000 | 6.0 | 45 |
| 100,000 | 65 | 439 |

- **Ordinary C# for whoever is near.** Their cost is decisions, 2D physics and sprites, all of which need managed objects. Better
  algorithms (fewer physics queries, nearest obstacles only, slower thinking out of sight) gave the gain there.
- **Burst for the background**, on the main thread. It is 4 to 7 times faster than C# for the same code. At Riverside's real
  size that is under a microsecond, so it is there for five districts, not for this one.
- **No worker threads.** Below about 10,000 people handing the work over costs more than doing it.
- **No ECS.** It ran the same loop no faster than plain Burst, has no 2D physics or SpriteRenderer path, and would split every
  passer-by between two worlds. Nothing here rules it out later: the data is already flat structs.

## Development tools

Not reachable in the normal game.

- `Developer panel.bat`, or `Chicago1932.exe -dev`: frame time, costs, people and cars near, background population, backend.
  F5 people, F6 cars, F7 ward population, F8 Burst / plain C#, F3 hide. Changing a population restages the street round Danny.
- `-bench <folder> [only=name,name]`: the table above. `-wardbench <file>`: Burst against C#. `-plain`: start with C#.
- `-smoke <folder> [living]`: the gameplay checks; `living` runs only those for changing levels.

## Known limits

- Background traffic ignores other loops at crossings and people on the road. Cars wait out of sight for room before they get
  a body.
- With 50 or more cars (four times the ward's own) the crossing at Kessler and Marlowe jams, as it does in U001: the original
  drivers do not resolve a blocked junction.
- The named corner regulars and route walkers (about 40) still have bodies everywhere, out of sight at 15 Hz.
- Background people are not saved. As in U001, loading or sleeping makes a new crowd for the hour.
- Every body costs about 1.8 microseconds a step, so 1,500 bodies near the view is 3 ms. Real density is about 20 to 30.
- Measured on one fast PC at 1280x720, where the frame rate is bound by the main thread. No slower machine was tested.

## For the rest of Chicago

1. **One `Residents` and one `TrafficFlow` per district, all running.** Five Riversides of people cost about a microsecond a
   step; only scenery and bodies need streaming.
2. **Stream the scenery per district** in cells. Building a whole ward takes about 0.5 s, which would be a visible hitch at a border.
   This is the next real bottleneck.
3. **Connect the lane graphs at the borders** so that people and cars cross between districts as numbers.
4. **Police, missions and deliveries stay C#** on the same three levels: a patrol is a background car until it is near.
   Anyone who matters to a story keeps a name and a saved state, never a background slot.
5. **Fix the junction rule** before raising traffic density.
6. Measure on the weakest PC you want to support before adding districts.
