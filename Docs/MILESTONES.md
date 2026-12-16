# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### U003 - The Underworld
- Status: Delivered (2026-12-16), branch `claude/chicago-unity-u003-underworld` from `claude/chicago-unity-u0025-streets`
- Scope: police and witnesses (beat cops, sight and sound, delayed reports, heat, pursuit, search, escape, arrest,
  bribery) across the five districts; car theft and carjacking; Eddie's Thompson; NPC reactions; the mission framework
  and Rourke's Lindqvist job (Lefty Moran) first, then Rosie's cafe, Freight Doesn't Walk, Dutch's crate and the Bijou
  reel, After the Last Song; protection, extortion, bootlegging, Rourke's share, skimming; taxi, delivery, freight
  work, rumours and leads; the Journal and map markers; missing dialogue and sound effects through ElevenLabs (up to
  5,000 credits); saves for all of it.
- Out of scope: city or graphics redesign, pixel art, purchased Asset Store packages, the 0° character art.
- Acceptance (owner tests): accept Rourke's job, choose an approach, commit a crime, face the law, report back; the
  world remembers after save and load.
- Build required: yes (Win64), GitHub pre-release `u003`, `Chicago1932-U003-Windows.zip`.

<!-- Template - copy above this comment when a milestone is approved:
### M001 - <title>
- Status: Approved (YYYY-MM-DD)
- Target version: 0.1.0
- Scope:
- Out of scope:
- Acceptance (owner tests):
- Build required: no | yes (Win64)
-->

## History

| ID | Title | Status | Version | Date | Notes |
| --- | --- | --- | --- | --- | --- |
| U001 | Riverside Ward playable in Unity | Delivered | - | 2026-12-13 | commit 8fc7119 |
| U001.5 | The whole ward lives in the background | Delivered | - | 2026-12-13 | commit 8a476a1 |
| U002 | The whole city, five connected districts | Delivered | - | 2026-12-14 | commit bbe0fca, branch `claude/chicago-unity-u002-full-city` |
| U002.5 | Streets of Chicago: wide streets, larger cars, car damage, drive-bys, crime record | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u0025-streets`; 0° character bakes not done (see ROADMAP) |
| U003 | The Underworld: police, arrests, the Thompson, car theft, six missions, the Journal | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u003-underworld`, pre-release `u003`; performance not measured (screen locked) |
