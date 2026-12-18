# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### U007 - Beneath the Streets
- Status: In progress (2026-12-18), branch `claude/chicago-unity-u007-beneath-the-streets` from U006 (`7af4312`)
- Scope: an underground under part of the city (sewers with manholes and basement doors, maintenance passages, a subway
  with two or three stations, trains that run and can be ridden); a few smuggling jobs from established contacts; police
  who investigate from what they learn (witnesses, vehicles, scenes, repeated incidents) and act on it (surveillance,
  inspections, roadblocks, stakeouts, raids); police who follow Danny indoors and underground, and lose him there.
- Out of scope: a city-wide network; a new name for the city; an economy; VisualLab styles.
- Acceptance (owner tests): the combined U006/U007 playtest, see the release notes of `u007`.
- Build required: yes (Win64), GitHub pre-release `u007`, `Chicago1932-U007-Windows.zip`.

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

### U006 - The Vertical City
- Status: Delivered (2026-12-18) as GitHub pre-release `u006`, branch `claude/chicago-unity-u006-vertical-city`, not merged;
  build `ff2ee30`. Compile check and build passed; smoke `u006` 65/65 and the default run (39 passed, 2 sound checks skipped:
  muted) on `ff2ee30`, `u005` 42/42 and `rooms`
  5/5 on `2fa19ff` (the same game; `ff2ee30` changes only the checks).
- Scope: a reusable system for buildings with floors; stairs that are walked, without a key; Danny's house as an apartment
  building with neighbours; the newspaper on three floors; the Hotel Bohemia on three floors; basements with places for
  later links underground; saves on every floor; one place for the city's name (the city will be renamed later).
- Out of scope: subway, sewers, smuggling routes and police surveillance (U007); a new name for the city; VisualLab styles.
- Acceptance (owner tests): see the release notes of `u006`.
- Build required: yes (Win64), GitHub pre-release `u006`, `Chicago1932-U006-Windows.zip`.

| ID | Title | Status | Version | Date | Notes |
| --- | --- | --- | --- | --- | --- |
| U001 | Riverside Ward playable in Unity | Delivered | - | 2026-12-13 | commit 8fc7119 |
| U001.5 | The whole ward lives in the background | Delivered | - | 2026-12-13 | commit 8a476a1 |
| U002 | The whole city, five connected districts | Delivered | - | 2026-12-14 | commit bbe0fca, branch `claude/chicago-unity-u002-full-city` |
| U002.5 | Streets of Chicago: wide streets, larger cars, car damage, drive-bys, crime record | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u0025-streets`; 0° character bakes not done (see ROADMAP) |
| U003 | The Underworld: police, arrests, the Thompson, car theft, six missions, the Journal | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u003-underworld`, pre-release `u003`; performance not measured (screen locked) |
| U004 | The Living City | Delivered | - | 2026-12-16 | branch `claude/chicago-unity-u004-living-city`, pre-release `u004` |
| U005 | Streets & Usability | Delivered | - | 2026-12-17 | branch `claude/chicago-unity-u005-streets-usability`, pre-release `u005` |
