<!-- >>> FrogBox shared guidelines (managed; keep project rules outside this block) >>> -->
@.frogbox/CLAUDE.shared.md
<!-- <<< FrogBox shared guidelines <<< -->

# Project instructions

Project-specific rules for Claude. They override the shared FrogBox guidelines above where they conflict.
Keep this file short: every line is loaded into every session.

@Docs/PROJECT_BRIEF.md

Current milestone: read only the **Current** section of `Docs/MILESTONES.md` when starting work.

## Project rules
- The docs folder is `Docs/` with a capital D (`ROADMAP.md`, `PERFORMANCE.md`, the pack's `PROJECT_BRIEF.md`, `MILESTONES.md`, `BACKLOG.md`). Never create a lowercase `docs/`.
- Milestones are numbered `U###` (U001, U001.5, U002). Commits and the history in `Docs/ROADMAP.md` use the same ID.
- Game code lives in `Assets/Chicago/` with three asmdefs: `Chicago.Simulation`, `Chicago.Game` and `Chicago.Editor`.
- The reference is the Godot game (repository `DudeThatsMyCar`). Read it for parity, never change it, and never run Godot here.
- **The cheat menu is permanent** (Chris, U014, until Chris explicitly says otherwise): the complete Developer Tools open from Options and with F10 in every ordinary build, without `-dev`. Never remove, hide or cut them down. Details: `Docs/DEVELOPER_TOOLS.md`.
- The repository is public: never commit purchased Asset Store packages (see `.gitignore`).

## Verification and reporting (GameDevTracker)
Close the Editor first. Run the pack scripts through the reporter. Their exit codes follow the GDT convention (0 succeeded, 1 failed, 3 not run), so the result is recorded automatically:
- Compile: `bash .claude/gdt/gdt.sh run --kind check -- pwsh -NoProfile -File .frogbox/scripts/check.ps1`
- EditMode tests: `bash .claude/gdt/gdt.sh run --kind test -- pwsh -NoProfile -File .frogbox/scripts/check.ps1 -Tests EditMode`
- Build (one heavy job at a time on this machine): `bash .claude/gdt/gdt.sh run --kind build -- pwsh -NoProfile -File .frogbox/scripts/build.ps1 -OutputRoot C:/FrogBox/Builds/ChicagoUnity`
- A dry run never counts as success: add `--dry-run` after the kind and `-DryRun` to the script.
- When driving an open Editor with the `unity` CLI (exit codes not reliable), poll to completion, then record what you observed: `bash .claude/gdt/gdt.sh result --kind check|test|build --result succeeded|failed|not_run`.
- When a `U###` milestone is fully delivered and verified: `bash .claude/gdt/gdt.sh commission completed --ref U###`.

<!-- >>> FrogBox GDT (managed by the GameDevTracker installer; edits inside are replaced) -->
## FrogBox status reporting (GameDevTracker)

Hooks report session activity automatically. Reporting is best-effort: if it fails or is silent, carry on and don't debug it unless asked.
- Run real builds, compile checks and tests through the reporter so their results are recorded honestly (exit 3 = not run; pass `--dry-run` for a dry run):
  `bash .claude/gdt/gdt.sh run --kind build|check|test -- <command>` (PowerShell tool: `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/gdt/gdt.ps1 run --kind ... -- <command>`)
- When the whole commission is finished and verified, not merely at the end of a reply: `bash .claude/gdt/gdt.sh commission completed` (same `gdt.ps1` form in PowerShell).
- Never claim a build, check or test result you didn't run. Don't edit `.claude/gdt/`.
<!-- <<< FrogBox GDT -->
