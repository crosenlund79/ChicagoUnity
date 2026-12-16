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
