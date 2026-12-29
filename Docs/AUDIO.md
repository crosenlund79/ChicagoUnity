# Audio provenance

Every sound the game plays lives under `Assets/Chicago/Resources/Audio/<name>`. A file of the same name in
`custom/audio/` beside the exe replaces it (see `Docs/ROADMAP.md`). Missing audio never blocks play: the game warns,
stays silent and goes on.

## From the Godot original (`DudeThatsMyCar` @ `4e0a402`, copied unchanged)

The original's `assets/audio/README.md` and `docs/ELEVENLABS_VOICES.md` record where each of these came from.

- **Voices:** `voice/*.mp3`, `voice/augie`, `voice/underworld`, and since U003 `voice/town` (139) and `voice/street` (81).
  These are ElevenLabs recordings with `eleven_multilingual_v2`, logged in the original's `assets/audio/voice/generation_log.json`.
  The beat coppers' moods and posts use the `voice/town` lines.
- **Synthesised sounds:** `emergency/siren`, `emergency/bell`, `fx/blast`, `fx/fire`, `fight/punch_taken`, `weapons/*` and
  `police/whistle`. The original's `template_*` sounds were synthesised with numpy and ffmpeg (`tools/template_audio/README.md`)
  and were copied without the `template_` prefix. The siren is a hand-cranked mechanical wail, not a modern electronic siren.

## Made for U003 (ElevenLabs, 2026-12-16)

These are the lines of Rourke's Lindqvist job, Eddie's Thompson loan and the beat coppers' bribes and arrests.
- **Location:** `voice/job/<speaker>_<slug>.ogg`, where the slug follows the original's rule (lowercase; runs of letters
  and digits joined by `_`; at most 48 characters).
- **Playback:** Talk plays a page's recording when one exists. Rourke's verdict runs several job lines together, so their
  recordings play in turn.
- **Tools:**
  - `Tools/voices/u003_script.py` reads the words from the game's C#, so the file names always match the code.
  - `Tools/voices/generate_u003.py` makes the recordings. Its log is `Tools/voices/u003_generation_log.json`, holding the
    text, voice, model, characters billed, request id and gain for every line.
- **Model:** `eleven_multilingual_v2`, the model of every earlier recording. Voice settings are the account defaults, as
  in the original.
- **Performance directions:** each line's tone ("leaning in, low") is shown beside the speaker. It is not spoken as an
  inline tag, because v2 reads tags aloud. Switching to v3 would have changed the established voices.
- **Processing:** the same as the original. MP3 44.1 kHz is converted to mono OGG 44.1 kHz with q5. Silence is trimmed at
  both ends and peaks are set to −3 dBFS.

### Casting

| Speaker | Voice | ID | Source |
|---|---|---|---|
| Rourke | Rourke - The Boss | `DiAI4FeM1yynN0W9Ems0` | established (the original's cast) |
| Eddie | Eddie - The Gun Dealer | `4GYbwpr5Ndt2VxEypJ9o` | established |
| Beat copper | Brian | `nPczCjzI2devNBz1zQrb` | established (the original's `cop`) |
| Mr. Lindqvist | Bjarne (Scandinavian-accented) | `osNiFqmi7q2bEwkw5Jz7` | an existing account voice, new to this cast |
| Lefty Moran | Adam - Dominant, Firm | `pNInz6obpgDQGcFmaJgB` | an existing premade voice, new to this cast |

No voice was cloned, and no voice ID was guessed from a name: each ID was read from the account's voice list.

### Consumption

- **Billed:** 72 lines, 4,898 characters by the per-request character count. The budget was 5,000 credits; the generator
  stops before a line would pass 4,900.
- **Account counter:** 71,184 used before the run, out of 130,676. The account counters lag behind the per-request counts.
  The figures after the run are in the generation log.
- **Not made (budget):**
  - Three beat-copper lines: "Much obliged...", "Short this week?..." and "Next week it's a little more...".
  - Eddie's wares line, which already has a recording (`voice/eddie_sales`).
  
  Pages without a recording simply play silent.

## U004 (2026-12-16)

### Reused from the original, copied unchanged (`template_` prefix dropped)

- `poker/{cards,chips,pot,reveal,shuffle}`, `gaming/{chair,chips_stack,glass,laugh,murmur,shuffle}`,
  `roulette/{ball_drop,ball_rest,chips,cue,lose,spin,win}`, `slots/{bell,coin,hold,lamp,lever,reels,release,stop}`, and
  `house/{telephone,murmur,door_upstairs}`. These are the original's synthesised gaming sounds (numpy and ffmpeg).
- The existing `ambience/gaming_room`, `ambience/club_crowd` and `music/copper_owl_jazz` carry the back rooms and the
  clubs. Nothing new was needed there.
- None of the original's voices covered the new content (the card table, Leo, the newsboys, the street), so those were
  generated. No recording of the owner's was altered.

### Made for U004 (ElevenLabs)

- **Lines:** `Tools/voices/u004_script.py` builds `Tools/voices/u004_lines.json` (136 lines, in priority order) and
  `Tools/voices/generate_u004.py` records them. It uses the same model (`eleven_multilingual_v2`) and the same processing as
  U003: mono OGG at 44.1 kHz, silence trimmed, peaks at −3 dBFS. Every line is logged in
  `Tools/voices/u004_generation_log.json`.
  - `voice/poker/*` (66 lines: every line the card players can say)
  - `voice/gaming/leo_{bets,nomore}`
  - `voice/job/pettibone_*` (4)
  - `voice/job/cop_*`: the three beat-copper lines U003 left unrecorded
  - `voice/news/*` (17 newsboy calls)
  - `voice/street/*`: the Owl's host (6), Lefty about his car (2), onlookers (15) and street scenes (21)
- **Sound effects:** `fight/block` (1.0 s) and `fight/fall` (1.5 s), from the sound-generation endpoint, with the same
  processing.
- **Levels:** the highest peak in the new voices is −2.5 dBFS, so nothing clips. Mean levels run from −25 dB (quiet asides)
  to −13 dB (shouts). In the game, voices play on the Voice bus at the levels the rest of the street uses (−4 to −6 dB,
  placed and fading with distance).

### Casting (exact voice IDs; nothing guessed by name, no other project's voices, no cloned people)

| Who | Voice | ID |
| --- | --- | --- |
| Irv Feldman | Bill (premade) | `pqHfZKP75CvOlQylNhV4` |
| Red Gallagher | Callum (premade) | `N2lVS1w4EtoT3dr4eOWO` |
| Lucky Pete | Chris (premade) | `iP95p4xoKVk53GoZ742B` |
| Moe Brandt | Roger (premade) | `CwhRBWXzGAHq8TQ4Fs17` |
| Frankie Dunn | Eric (premade) | `cjVigY5qzO86Huf0OWal` |
| Leo Varga (croupier) | Maxim (library) | `IGRoDkfYV2Frq7Ly0PRu` |
| Doc Pettibone | George (premade) | `JBFqnCBsd6RMkjVDRZzb` |
| Newsboys, boys | Will (the original's newsboy) | `bIHbv24MWmeRgasZH58o` |
| Augie | the project's Augie | `vdrfprs7rlxmbCHQ3A06` |
| Beat copper | Brian (as U003) | `nPczCjzI2devNBz1zQrb` |
| Lefty Moran | Adam (as U003) | `pNInz6obpgDQGcFmaJgB` |
| Street men | Callum, Chris, Bill, Roger | as above |
| Street women | Sarah, Matilda, Jessica | `EXAVITQu4vr4xnSDxMaL`, `XrExE9yKIg1WjnnlVkGX`, `cgSgspJ2msm6clMCkdW9` |

### Consumption (budget: 5,000 credits for TTS and sound effects together)

- **TTS:** 136 lines, 4,138 characters billed by the per-request character count. The generator was run with a
  4,400 cap.
- **Sound effects:** 2 generations; their `character-cost` headers read 11 and 17.
- **Total by the per-request counts:** 4,166, under the 5,000 budget.
- **Account counter:** 73,338 before. It read 74,024 straight after the TTS run, 75,161 a minute later, and 75,189 after
  the release (+1,851 in all). That is less than the per-request counts (4,166), so the account seems to bill less than
  the headers state. The per-request counts are the conservative figure, and they are the one reported.
- **No change to the account:** no credits bought, no overage, no subscription or permission change. The key was read
  from the user environment and never printed, logged or committed.
- **Still without a voice:** the street scenes' quieter lines (asides, the women's gossip, the monte mark), the paper's
  district-specific stories, and the Owl's departing guests. Pages without a recording play silent, with the words on
  screen.

## U010.5 (2026-12-19)

Everything here was synthesised on this machine by the scripts named (NumPy, ffmpeg). No recordings, samples, generators,
credits or other people's music were used.

- **Four tunes for the hidden speakeasies**, written for this game: `music/back_number`, `music/starch_room`,
  `music/top_cushion`, `music/hothouse` (two and a half to three minutes each, looped whole), by `Tools/audio/u0105_jazz.py`:
  piano, bass, drums, clarinet, trumpet and saxophone as each house has them. They are instrumentals. A singer would need a paid
  generator and the owner's approval; the Bird at the Copper Owl is unchanged.
- **Cars**, by `Tools/audio/u0105_cars.py`: starter, gear change, brakes, rolling on dry and wet streets, scraping, a rough
  engine, knocks and crashes in three sizes, a wreck, a car burning. The engine loops of earlier builds are kept.
- **Telephones**, same script: lifting the receiver, the coin, the bell.

## U014 (2026-12-24): the effects made anew

**Kept:** all music, all voices, all weather, and these beds and sounds: the zones' beds, alley, river, night street, chapel, club crowd,
gaming room, the cab and journal cues, the crowd's murmur and laughter, the accordion, dogs, radios and window slams.
**Everything else was replaced**: 178 sounds in 417 files. The synthesised ones listed above for the original, U004 and U010.5
(weapons, siren, bell, whistle, blast, fire, cars, telephones) are no longer in the game. Nothing in U014 is synthesised.

| Folder | Sounds | Files | What |
|---|---|---|---|
| `vehicles` | 48 | 96 | four engines (four, six, eight cylinders, truck), each idling, pulling, cruising, fast and coasting; starter, gears, damage, dying; dry and wet tyres and skids; pass-bys; bumps, hits, crashes, scraping, wreck; doors; horns |
| `fight` | 12 | 51 | blows, blocks, pain and dying of men and women, falls on pavement and on floors, dragging, splash |
| `weapons` | 10 | 33 | pistol, Thompson, reloads, empty gun, bullets into stone, metal and bodies, ricochets, cases |
| `steps` | 5 | 26 | pavement, wet, wood, stone, grass |
| `ui` | 19 | 29 | moving, confirming, back, pages, journal, map, bag, quests, success, refusal |
| `places`, `house`, `crime`, `phone`, `cues` | 19 | 50 | doors, bell, register, bottles, crates, telephone, prying, switches |
| `poker`, `gaming`, `roulette`, `slots` | 24 | 55 | cards, chips, the wheel, the machines |
| `zone`, `ambience`, `street`, `harbor`, `subway`, `works`, `emergency`, `police`, `fx` | 41 | 77 | the city's own noises, rooms, trains, ships, repair work, sirens, whistle, explosion, fire |

### How they were made and chosen

- `Tools/audio/u014_plan.py` is the list: words, length, number of takes, level. `generate_u014.py` asks ElevenLabs Sound Effects (API,
  the account's own key, read from the environment) and logs every take in `u014_generation.jsonl`: 668 takes. The raw takes stay
  out of the repository (`Tools/audio/takes/`).
- `audition_u014.py` scores each take: a model that compares sound with words (CLAP) against its description and against wrong ones,
  clipping, silence, a second blow, loop seam and steadiness. `choose_u014.py` picks; `u014_chosen.json` says what.
- `master_u014.py` cuts, levels, closes the loops, takes a whistle out of the engines, and writes `Resources/Audio` and `Resources/Data/sounds.txt`.
- **No person has listened to them.** The choice was made by model, measurement and spectrogram.

### Credits (ElevenLabs)

| | |
|---|---|
| Used before / after | 109,403 / 129,058 of 130,676 (read from the account) |
| U014 | **19,655**: 19,556 for the 668 takes, 99 for trying the service out |
| Left | 1,618, until the account renews about 2 January 2027 |

Nothing was bought. The account can't exceed its limit.

## U015 (2026-12-30): two sounds, and what waits

The account had 56 credits left and renews on 2 January 2027. They went on the two sounds nothing older could stand in for:
`encounter/whimper` and `street/knock` (ElevenLabs Sound Effects, 52 credits, `Tools/audio/u015_generation.jsonl`). Nothing was bought.
No person has listened to them.

Until the rest is made, the game plays older recordings that come near (`Near` in `Game/Core/Game.Living.cs`): a wrench for the hammer,
prying for the saw, a crate for rubble, a four-cylinder idling for the mixer, dragging for concrete, cards for an envelope.
When there are credits, both scripts make only what is missing, and stop if the balance does not cover it:

- `python Tools/audio/u015_sounds.py` (about 600 credits)
- `python Tools/voices/u015_voices.py --credits 3000` (35 lines, 2,700 characters: Aunt Vi, Ferdy, Toth, Imre, Scalise, Ox, the foreman, the
  people in the encounters; voices from U003 and U004's cast). The game finds them by name, with no change in code.

## How the game plays them (since U014)

- **Volumes:** master, music, voices, effects, vehicles, the street, weather, menus and papers. Each is a group of `Resources/Audio/City.mixer`,
  made by `Editor/ChicagoMixer.cs` (menu Chicago > Make the audio mixer).
- **One place for one-shots** (`Audio/Sounds.cs`): 40 shared voices, at most five of one sound, the faintest gives way, nothing beyond
  its reach is started, no variation twice running. `Audio/Ear.cs` holds the sum under full scale.
- **Steam Audio** (Valve, 4.8.1, `Assets/Plugins/SteamAudio`, Apache 2.0): `Audio/Acoustics.cs` gives it the city as one mesh of about 5,700
  triangles: ground, houses, and every room with its walls, doorways and materials. It places each sound (HRTF, or plain stereo
  with **3D for headphones** off), muffles what is behind walls and floors, and works out how the place round Danny echoes.
  `Acoustics.Echo` makes stations, tunnels and halls answer louder than they are traced to. The ear hangs 4.2 m above the street,
  lower indoors. Without its library the game plays on in Unity's stereo.
- **Cars** (`Audio/CarAudio.cs`): five loops by revs and load, blended; the five nearest other cars are heard too. Blows go by strength
  (bump, hit, crash) and by what was struck; one blow is heard once.
- **People** (`Audio/BodyAudio.cs`): steps, pain, falls by surface.

### Your own recordings

`custom/audio/<name>.ogg` (or `.wav`, `.mp3`) beside the exe still replaces a sound, now with all its variations. `<name>_2`, `_3` and so on add
variations of your own. Names from before U014 still work.

### Hearing what the game plays

`-smoke <folder> u014` (or `u014onset`, `u014space`, `u014cars`, `u014people`, `u014screens` side by side) drives, crashes, fights, walks in
and out and opens the menus in the built game, and records what comes out of it. `Tools/audio/evaluate_u014.py <folder> sheet.png`
measures and scores the recordings and draws them.
