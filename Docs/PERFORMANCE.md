# U015: no slower than U014

Measured 30 December on the Shadow PC with both released builds, turn about, twice each, **without a display** (`-batchmode`): compare only
these two columns with each other. Another project's Unity Editor stood open and idle. Two runs of the same build differ by up to 0.4 ms, so
what looks like a gain is noise.

| Scene | median ms U014 | U015 | 99 % under, ms U014 | U015 | worst ms U014 | U015 | MB U014 | U015 |
|---|---|---|---|---|---|---|---|---|
| normal night rain | 0.83 | 0.78 | 3.67 | 3.72 | 9.61 | 9.00 | 417 | 420 |
| normal noon | 0.80 | 0.69 | 3.39 | 3.74 | 6.87 | 6.26 | 411 | 415 |
| normal drive | 0.96 | 0.82 | 3.90 | 3.70 | 9.47 | 10.69 | 412 | 417 |
| cars 50 | 0.96 | 0.86 | 2.93 | 3.90 | 7.27 | 9.30 | 414 | 418 |
| people 250 gunfire | 1.60 | 1.35 | 5.72 | 5.18 | 15.10 | 15.18 | 417 | 421 |

# U014: 0.1 ms a frame more than U013, for the sound

Measured 24 December on the Shadow PC with both released builds, one after the other, twice each, nothing else of ours running. The screen
was locked, so the runs were **without a display** (`-batchmode`): compare only these two columns with each other, not with other tables.

| Scene | median ms U013 | U014 | 99 % under, ms U013 | U014 | worst ms U013 | U014 | MB U013 | U014 |
|---|---|---|---|---|---|---|---|---|
| normal night rain | 0.47 | 0.59 | 0.77 | 0.93 | 2.96 | 2.79 | 356 | 412 |
| normal noon | 0.47 | 0.56 | 0.72 | 0.86 | 3.71 | 2.30 | 356 | 412 |
| normal drive | 0.52 | 0.61 | 0.83 | 0.99 | 3.71 | 4.23 | 361 | 413 |
| cars 50 | 0.57 | 0.67 | 0.95 | 1.13 | 3.88 | 2.92 | 360 | 415 |
| people 250 gunfire | 0.70 | 0.81 | 1.59 | 1.83 | 11.30 | 11.70 | 367 | 414 |

- The main thread pays about 0.10 ms a frame (at 60 frames a second a frame has 16.7), and memory grows by about 50 to 55 MB.
- The echo is traced on a thread of its own: 1,024 rays, up to 64 bounces, about three times a second, one thread of this machine at most.
  Only sounding voices and eight ready ones are known to Steam Audio.
- To do, screen unlocked: `-bench <folder>` in a window.

# U012: no slower than U011

Measured 22 December on the Shadow PC (AMD EPYC 9354, 8 threads; NVIDIA RTX 2000 Ada; 16 GB), in a window at 1600x900, with
`-bench <folder>`. Both builds ran on the same machine: the U011 release as downloaded and the U012 release build. Each ran twice, and
the figures are the means of the two runs. This machine is not the laptop of the tables below, so compare only these two columns.

| Scene | FPS U011 | FPS U012 | median ms U011 | U012 | 99 % under, ms U011 | U012 |
|---|---|---|---|---|---|---|
| normal night rain | 708 | 715 | 1.36 | 1.35 | 2.85 | 2.55 |
| normal noon | 808 | 796 | 1.20 | 1.21 | 1.97 | 2.28 |
| people 250 | 568 | 571 | 1.67 | 1.67 | 3.01 | 2.81 |
| people 500 | 406 | 428 | 2.29 | 2.17 | 3.86 | 3.75 |
| cars 100 | 659 | 648 | 1.47 | 1.48 | 2.47 | 2.67 |
| people 500 cars 100 | 327 | 378 | 2.35 | 2.39 | 6.96 | 4.63 |
| ward 2000 | 532 | 544 | 1.79 | 1.74 | 2.91 | 2.91 |
| busy fast | 582 | 601 | 1.64 | 1.60 | 3.06 | 2.96 |
| drive-by | 604 | 618 | 1.60 | 1.56 | 2.78 | 2.72 |
| in and out | 658 | 698 | 1.45 | 1.37 | 2.91 | 2.39 |

- Over all 26 scenes U012's median frame time is 1.4 % lower than U011's (geometric mean), which is within the noise between runs.
  Memory peaked at 443 MB for U011 and 451 MB for U012. The CSV files are in `C:\FrogBox\Bench\u011-1`, `u011-2`, `u012-1` and `u012-2`.
- What U012 adds to a frame: the bodies are drawn as a handful of sprites, a search for who finds them runs every half second
  (bodies × people near), and every moving car tests for people in its road, which it already did for Danny's car.
- Citizens cost nothing while the game plays: each is drawn into its sheets once (about 0.9 s a figure for all four sheets on this
  machine, measured by the smoke run), when it is saved in the studio or, the first time after an update, at the title. After that
  the sheets come from the `Cache` folder. Opening the studio loads its scene over the title and hides the city; closing it unloads it.

# U011: not measured in a window

The laptop's screen was locked, so no frame rate here can be compared with the tables of the releases before U010. Without a
display (`-batchmode`, leaves out showing the picture) the `u009` part gave medians of 0.9 to 1.0 ms on the
release build and 1.4 to 1.6 on the one before it (U010.5: 1.2 to 1.5; other parts ran beside it every time) and 533 MB reserved, the same as U010.5. The new rooms are ordinary
rooms of the city's own kind, and the stories move once, at the end of a night.
To do, screen unlocked: `-smoke <folder>` and `-smoke <folder> u009`.

# U010.5: not measured in a window

The laptop's screen was locked again, so there is no valid frame rate to compare with U009 or U010. Without a display
(`-batchmode`, **not comparable** with the tables below) the `u009` part gives medians of 1.2 to 1.5 ms and 533 MB reserved, the same
memory as U010. The Developer Tools window is only built when it is first opened in a game started with `-dev`. To do, screen
unlocked: `-smoke <folder>` and `-smoke <folder> u009`.

# U010: not yet compared with U009

The laptop's screen was locked while U010 was checked, which throttles a game in a window, so no valid frame rates came out of
it. The smoke run without a display (`-batchmode`) gives 1 ms median frames and 533 MB reserved (U009: 537), but leaves out
showing the picture: **not comparable** with any table below. To do, screen unlocked: `-smoke <folder>` and `-smoke <folder>
u009`. U009's release measured this way on 19 December (Quadro P520, 1600x900): the Owl's street at night in rain 103 fps, the
crossing at noon 114, in fog 105; the quay 120 and 107 (below).

# U009: the harbor

Measured 19 December on the laptop (Quadro P520, i7-8565U; well below a gaming PC, not the target) with the U009 release
build (`0f5556d`), 1600x900, the smoke run's `u009` part, screen unlocked. Not comparable with the desktop's figures below.

| Scene (3 s each) | FPS | median ms | 99% under, ms |
|---|---|---|---|
| the quay at noon | 120 | 10.46 | 13.29 |
| the quay at night, rain | 107 | 8.85 | 15.49 |
| Marlowe Avenue at night, rain (U007's measure) | 117 | 8.39 | 14.45 |
| the same with the released U008.5 build, same laptop | 118 | 8.38 | 13.44 |

- 537 MB reserved at the end (U008.5: 539). Several scenes sit near 120 fps on this machine, so something other than the
  scene may be holding them there.

# U008.5: the visual overhaul

Measured 19 December on the desktop with the U008.5 release build (`8ee58f0`), 1600x900, the smoke run's `u0085` part, the
screen unlocked, nothing else heavy running. The new look on, cars at 150 %.

| Scene (3 s each) | FPS | median ms | 99% under, ms |
|---|---|---|---|
| Marlowe Avenue by day | 1065 | 0.86 | 1.91 |
| Marlowe Avenue at night, rain (U007's measure) | 1138 | 0.81 | 1.70 |
| the Hotel Bohemia's lobby at night | 1110 | 0.83 | 1.80 |

- The new look costs about 0.06 ms a frame in the street: U008 measured the same Marlowe Avenue scene at 0.75 ms median. The
  pixel shader's derivatives and the cars' extra sprite (one for each car's details) are the whole of it.
- 540 MB reserved at the end of the run (U008: 540 MB), 368 MB allocated, 671 pictures loaded.
- The build is 427 MB (U008: 285 MB). The pixel people are kept exact, uncompressed as in the lab: 94 MB on disk for 49
  figures and their aim, Thompson and lying-down sheets. The cars' details are BC7: 47 MB for all six sizes, of which only the
  size in use is loaded (7 MB at 150 %; a change of size lets the other go). The 124 furniture and prop pictures are 0.3 MB.
  The painted pictures stay in the build for the old look.
- No new atlases: each figure is one sheet as before, each car's details one sheet per vehicle family and size. Draw calls
  were not counted.
- Building with the new pictures: 1.3 min including their import; the least free memory during the build was 0.8 GB of RAM.

# U008: the city moves on

Measured 18 December on the desktop with the U008 release build (`c448986`), 1600x900, the smoke run's `u008` part, the screen
unlocked, nothing else heavy running.

| Scene (3 s each) | FPS | median ms | 99% under, ms |
|---|---|---|---|
| Greenlawn Cemetery by day | 1520 | 0.59 | 1.35 |
| Marlowe Avenue at night, rain (U007's measure) | 1276 | 0.75 | 1.26 |

- The city's crews, the broken lamps and hydrants and the joyriders cost nothing measurable in the street: U007 measured the
  same Marlowe Avenue scene at 0.74 ms median (on a locked screen).
- 540 MB reserved at the end of the run (U007: 540 MB). The build is 285 MB (U007: 281 MB).
- The first Unity run imported U008's new pictures and sounds as part of the build: 1.0 min. Later builds took 0.6 to 1.2 min;
  the least free memory during a build was 0.8 GB of RAM and 17.9 GB of commit.

# U007: beneath the streets

Measured 18 December on the desktop with the U007 release build (`8175c65`), 1600x900, the smoke run's `u007` part. **The
screen was locked** (Windows' LogonUI was running) for the whole session. A locked screen draws nothing to the display, so
most frames are the game's own work only, and now and then one stalls for about 260 ms. The figures below are therefore the
game's CPU cost per frame, not frame rates a player would see, and compare the places under the street with the street above
in the same run.

| Scene (3 s each) | FPS | median ms | 99% under, ms |
|---|---|---|---|
| the alley over the steam main, night, rain | 1342 | 0.73 | 1.04 |
| the steam main (sewer) | 1942 | 0.51 | 0.73 |
| the overflow chamber (sewer) | 1883 | 0.52 | 0.79 |
| the freight tunnel, north | 2016 | 0.49 | 0.72 |
| Marlowe Avenue, the mezzanine | 1871 | 0.52 | 0.80 |
| Halloran Square platform | 1940 | 0.50 | 0.79 |
| Marlowe Avenue platform, a train coming in | 1723 | 0.56 | 0.89 |

- **Under the street costs less than the street.** The street's buildings, traffic, crowd and rain are not drawn below; the
  tunnels are kept 16,000 px south of where they lie, so the street's physics and light never meet them.
- **One network a step.** A network's rooms of one level are put up together (walls and solids), then furnished one a step,
  when Danny comes within 320 px of a manhole or is in a room with a door or stair to it; they are taken down when he is
  neither in nor near them.
- **During a walk** in the alley and in the steam main no part of the game's step or frame took 1 ms or more (meters for the
  law, the city, the floors, the tunnels and trains, the houses, the rooms, drawing, light, HUD and sound), with no garbage
  collection and a 30 MB managed heap. The stalls of about 260 ms come from the locked screen: on the same screen the U006 release
  build fails the same timed checks (see the U007 release notes).
- **The stairs into the subway** move nothing: the fastest step where Danny really is was 108 px/s (his walk) on all four
  flights between hall, mezzanine and platform.
- 540 MB reserved at the end of the run (U006: 542 MB). The build is 281.3 MB (U006: 279.5 MB).
- **Building on a machine in use:** the compile check and builds ran at BelowNormal with a memory watch; the least free memory
  during a build was 2.2 GB of RAM and 22 GB of commit. Each build took 0.4 to 0.8 min. Smoke runs ran windowed, without focus.

# U006: the vertical city

Measured 18 December on the desktop (not the Shadow PC of U005) with the U006 release build (`ff2ee30`), 1600x900, the smoke
run's `u006` part, while a game and other programs ran on the same machine. The numbers move a lot between runs (an earlier
run of the same scenes gave about half these frame rates while the machine was busier), so they compare floors with the street
in the same run, not with U005.

| Scene (2 s each) | FPS | median ms | 99% under, ms |
|---|---|---|---|
| street before the Copper Owl, night, rain | 466 | 2.05 | 3.67 |
| Marlowe Flats, ground floor | 411 | 2.52 | 3.87 |
| Marlowe Flats, second floor | 433 | 2.38 | 3.80 |
| Evening Ledger, press room | 425 | 2.50 | 3.84 |
| Evening Ledger, newsroom | 423 | 2.49 | 3.99 |
| Evening Ledger, cellar | 439 | 2.35 | 4.94 |
| Hotel Bohemia, parlour | 470 | 2.26 | 4.58 |
| Hotel Bohemia, second floor | 840 | 0.98 | 3.68 |

- **Only one floor is live.** The floor Danny is on is solid, lit and drawn; the floors next to it are built while he is in
  the building and stay hidden; the rest of the house is not built. Residents of a house Danny is not in are worked out from the
  clock, not walked.
- **The stairs** change floors over 0.3 s without moving Danny or the view: the view's fastest move on a flight was 116 to
  124 px/s (no jump), the change came at 56 % of the way going up and at 43 to 44 % coming down, on all nine flights.
- 542 MB reserved at the end of the run (U005: 419 MB most in use, measured differently on the other PC). The build is 279.5 MB.
- **Building it on a machine in use:** the compile check and the builds ran at BelowNormal priority with a watchdog that would
  stop them if commit memory fell under 0.8 GB (it never did; the least free was 0.37 GB of RAM and 2.0 GB of commit). The
  first build took 4.9 min, the later ones 1.4 to 1.9 min from the warm cache. No hard CPU or RAM limit was set.

# U005: streets and usability

Measured 17 December on the Shadow PC (not the laptop of the figures below), the released U004 build and the U005 release
candidate (`37c4a39`; the release differs only in where the map prints ward names) one after the other, 1600x900, `-bench`, one run each. Frame by frame the two are level; differences of a few
per cent either way are within what two runs of one build differ by.

| Scene | FPS U004 | FPS U005 | median ms U004 | U005 | 99% under, ms U004 | U005 |
|---|---|---|---|---|---|---|
| normal night rain | 787 | 760 | 1.22 | 1.23 | 3.2 | 3.7 |
| normal noon | 936 | 983 | 1.00 | 1.00 | 2.9 | 2.1 |
| normal drive | 896 | 892 | 1.07 | 1.09 | 2.6 | 2.4 |
| people 500 | 453 | 467 | 1.91 | 1.88 | 4.1 | 3.8 |
| cars 100 | 839 | 882 | 1.12 | 1.09 | 2.7 | 2.3 |
| people 500 cars 100 | 484 | 502 | 1.78 | 1.72 | 4.2 | 3.9 |
| ward 2000 | 718 | 663 | 1.32 | 1.40 | 2.7 | 3.3 |
| market noon | 1000 | 909 | 0.95 | 1.00 | 2.4 | 3.1 |
| terrace night | 943 | 876 | 1.01 | 1.04 | 2.6 | 3.4 |
| busy fast | 668 | 663 | 1.34 | 1.38 | 3.6 | 3.5 |
| in and out | 786 | 811 | 1.16 | 1.19 | 3.5 | 2.6 |

- No garbage per frame in either; most memory in use 402 MB (U004) and 419 MB (U005: the atlas). The build is 278 MB, 243 before.
- **The map** is drawn once and laid out again only when it is moved or something is picked: 0.06 to 0.17 ms with 25 badges.
- **The interaction list** is gathered every fourth frame from what is near, on no physics query of its own.
- **A copper's way on foot** is looked for only when the straight way is shut, at most every 1.2 s a man: 2.0 ms at the
  longest in the smoke run, and cut off at 6,000 squares.

# U004: the living city

**Not measured.** During the U004 session the laptop's screen was locked (Windows' LogonUI was running), and a locked
session runs builds at about 3 FPS (the U003 underworld smoke run reported "3 fps" with the police out). No figure from
this session is a frame rate, so none is given. To measure: unlock the screen and run the build with `-bench`.

What the new systems cost, by design:
- **Nightlife:** only the room Danny is in is filled (at most about 24 guests in the Owl), and it is emptied when he
  leaves. Guests are the rooms' existing `Person` objects, pooled.
- **Street scenes:** at most one at a time, 2 to 5 people taken from a pool, every 70 to 130 s.
- **Onlookers:** one pass over the street people within 260 px when something happens, throttled.
- **Gestures and smoke:** two extra sprites per person, only for people with a gesture or a cigarette.
- **Newsstands:** three, each one person.
- **The card table** runs its equity estimates (a few hundred random deals) once per AI decision, only while Danny sits at
  it. The smoke run played 381 hands without a frame spike in its log.

# U002.5: wide streets, damage and drive-bys

Measured 16 December on this laptop (Quadro P520, 2 GB; 4 cores), release builds in a 1600x900 window with vsync on, so
60 FPS is the ceiling. **Only partly measured:** at about 02:15 the laptop's screen locked, and a locked Windows session
gives the game a few frames a second (the same build that measured 53-60 FPS before measured 3-4 after). Everything after
that is void, including both full benchmark runs (`-bench`, wide and `-narrow`); they must be run again with the screen
unlocked. What was measured before:

| Scene (same build, same day) | Original widths (`-narrow`) | Wide streets |
|---|---|---|
| Calloway Street by day | 47 FPS | 53 FPS |
| Kessler and Marlowe, 50 cars | 41 FPS | 60 FPS |
| Outside the Copper Owl, 120 people | 32 FPS | 57 FPS |
| Two armed crews and 50 cars, 20 s | - | 46 and 60 FPS (two runs) |
| Owl street, night, rain, vsync off (play-through speed test) | - | 135 FPS, 99 % under 12.9 ms |
| Kessler crossing, noon / fog, vsync off | - | 119 / 122 FPS |

The wide city is not slower in these: the same number of people and cars is spread over more ground, so fewer are in
view. The narrow column ran first in each pair, which may favour the wide one a little.

- **Streaming.** On the fast five-district drive one cell of street arrived late (57 ms to build in a frame). A larger
  look-ahead in every direction made it worse (5 late), so the streaming now builds the cells ahead of a moving car first
  and looks 2.3 s of driving ahead instead of 1.7. A run afterwards had none late, but it ran with the screen locked, so
  this is **not verified**.
- **Drive-bys** cost little: a crew is one more car and two people, with a path search over about 60 crossings now and
  then. Car smoke, fire and loose parts are drawn in three meshes for the whole city.
- Not measured yet: the benchmark's new `drive-by` and `armed cars 4` scenes.

# U002: performance of the whole city

## How the city loads

All five districts share one set of coordinates and are known from the start: plan, doors, residents, traffic. Only
pictures of the streets come and go. The map is cut into 1,024 px cells; worker threads work out the meshes of the cells
ahead of Danny (further ahead the faster he drives) and the main thread uploads them with at most about .7 ms a frame.
Walls stay solid everywhere, people and cars keep living everywhere, and nothing is reset at a border.

Art and street sounds are read in the background while the front page is up, so nothing waits for the disk later.

| File | Does |
|---|---|
| `Game/Core/CityData.cs` | joins the five districts: streets, pavement links, through traffic, lanes past parked cars |
| `Game/World/CityView.cs` | cells: described on workers, uploaded by budget, let go behind Danny |
| `Simulation/Population.cs` | residents may cross into the next district |

## The delivered build against U001.5

Measured 14 December on the final code, both release builds in turn, two rounds each (U001.5 / U002 in each cell). The PC
was slower that day than for the tables below, for both builds alike, so compare only within a table.

| Scene | FPS, round 1 | FPS, round 2 | 99 % of frames under (ms) | Main thread (ms) | Memory (MB) |
|---|---|---|---|---|---|
| Normal, night, rain | 695 / 675 | 697 / 699 | 3.1, 3.0 / 3.2, 3.1 | .82 / .89 | 294-298 / 351 |
| Normal, noon | 794 / 758 | 779 / 684 | 2.6, 2.7 / 2.9, 3.4 | .77 / .89 | 295-299 / 351-352 |
| Normal, driving | 708 / 700 | 734 / 706 | 3.1, 3.0 / 3.1, 3.1 | .86 / .93 | 307 / 352-358 |

Full benchmark of the same game code that day: four districts at full speed 695 FPS, 99 % under 3.1 ms, worst frame 4.6 ms, 67
cells, none late. To the Terrace and back: 689, 3.1, 5.7, 47 cells, none late. The only frames over 16.7 ms in the whole
benchmark were two with 500 people and 100 cars, a stress test.

**Does the crowd leak?** No. Over 50 rounds of 500 people and 100 cars coming and going, everything outside the pool of
bodies stayed at 3,158 objects, every body was either out or waiting, and meshes, textures and materials did not
change. The plain count still climbs slowly because a body that has once carried a crate keeps the picture of it: one
small object a body at most.

## U001.5 against U002 in the same Riverside scenes, earlier run

Same machine and settings as below, release builds one after the other, one run each. Other programs were running, so
both columns are lower than the figures further down, and differences under about 15 % mean nothing here.

| Scene | FPS | 99 % of frames under (ms) | Street simulation (ms a step) | Draw calls | Memory (MB) | People with bodies | Background people |
|---|---|---|---|---|---|---|---|
| Normal, night, rain | 1048 → 883 | 2.70 → 3.02 | .107 → .189 | 242 → 208 | 303 → 358 | 22 → 61 | 62 → 185 |
| Normal, noon | 1070 → 1077 | 2.74 → 2.69 | .090 → .151 | 223 → 186 | 304 → 359 | 20 → 40 | 126 → 405 |
| Normal, driving | 893 → 992 | 3.01 → 2.85 | .119 → .165 | 245 → 225 | 311 → 369 | 30 → 62 | 85 → 261 |
| 250 people | 574 → 671 | 4.12 → 3.28 | .794 → .806 | 491 → 437 | 313 → 370 | 300 → 333 | 1676 → 4746 |
| 500 people | 313 → 458 | 7.40 → 4.41 | 2.034 → 1.541 | 713 → 716 | 323 → 381 | 606 → 638 | 3354 → 9456 |
| 50 cars | 758 → 907 | 3.74 → 2.88 | .299 → .310 | 256 → 227 | 321 → 380 | 26 → 67 | 84 → 253 |
| 100 cars | 529 → 825 | 4.40 → 2.91 | .486 → .366 | 289 → 249 | 323 → 380 | 30 → 57 | 87 → 254 |
| 250 people, 50 cars | 556 → 596 | 3.93 → 3.39 | 1.000 → 1.033 | 495 → 452 | 325 → 385 | 300 → 322 | 1809 → 5034 |
| 250 people, gunfire | 707 → 528 | 3.47 → 3.53 | .707 → .991 | 355 → 346 | 331 → 391 | 289 → 343 | 1671 → 4657 |
| 250 people, driving | 512 → 610 | 4.22 → 3.45 | .754 → .781 | 483 → 458 | 336 → 394 | 331 → 347 | 1574 → 4568 |

- **Cost of the city:** about 55 MB (all art in memory) and .05 to .08 ms more simulation a step. Some 40 more people
  have bodies because the named regulars of all five districts keep theirs.
- Quiet back-to-back repeats of the normal scenes gave 1,043 and 803 FPS for U002 against 826 and 862 for U001.5.

## New scenes

| Scene | FPS | 99 % under (ms) | Worst frame (ms) | Cells loaded | Late cells | Loading, worst frame (ms) |
|---|---|---|---|---|---|---|
| Halloran Square, night | 1155 | 2.50 | 6.8 | 0 | 0 | - |
| Riverfront Yards, night | 1203 | 2.48 | 5.4 | 0 | 0 | - |
| Canal Market, night | 958 | 3.09 | 6.1 | 0 | 0 | - |
| Lincoln Terrace, night | 1210 | 2.53 | 13.8 | 0 | 0 | - |
| Four districts at full speed, 60 s | 1062 | 2.58 | 12.4 | 68 | 0 | 2.9 |
| To the Terrace and back, 60 s | 926 | 2.99 | 19.1 | 52 | 0 | 2.8 |
| Four districts, 250 people, 50 cars | 675 | 3.98 | 23.0 | 60 | 0 | .8 |
| In and out of the Copper Owl, 20 s | 804 | 3.59 | 13.7 | 0 | 0 | .2 |
| Round and round for 10 minutes | 914 | 3.04 | 42.4 | 624 | 0 | 2.3 |

- "Late" is a piece of street that was in view before it was ready. There were none.
- In ten minutes six frames took longer than 16.7 ms, five of them within five seconds of each other. In most the game's
  own timers read next to nothing; that looks like the rest of the PC, but it is not proven.
- Ten minutes of driving: 353 → 398 MB, 3,781 → 3,892 objects.
- **Fixed on the way:** pictures and sounds were read when first seen (up to 27 ms), and the first blood stain of each
  shape was painted on the spot (about 15 ms, in U001.5 too). With very large test crowds the recount every two
  seconds costs 6 to 12 ms; at the game's own numbers it does not show.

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
