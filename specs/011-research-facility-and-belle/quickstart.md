# Quickstart: Research Facility, Houses and Belle

Prerequisite: features 2 to 6 built. Run the fast tests: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Houses.Tests`.

## Scenarios that prove it (all run in a temporary fixture repo)

1. **Build a house**: fixture with seven agent definitions. Call `build-house` as commander for `Ada`, job `Code review`, workplace type `farm`. Expect `.claude/agents/ada.md`, `docs/Code_Review_Notes_Ada.md`, a new row in `docs/Characters.md`, and eight houses in the colony JSON with Ada asleep. Repeat with `Ada`: refused, nothing changes. Repeat as actor `agent`: refused as Watney declining.
2. **Demolish**: call `demolish-house` for `Ada` without `confirmed`: read the text naming the kept definition, table row and notes and saying nothing is deleted; nothing changed. Call with `confirm: true`: Ada's house is hidden in the colony JSON and every file is still on disk. `build-house` for `Ada` again: the house is back, no files rewritten.
3. **Facility and Belle**: fixture without `research/`: colony JSON shows the facility `locked`. `build-facility`: `research/README.md` and Belle's three artifacts exist, facility `built`, Belle has a house. `demolish-facility` is refused until Belle's house is demolished; then confirm, and the facility is `locked` again with `research/` still on disk. `build-facility` again shows it `built`.
4. **Downloads**: store a Belle `question` with `download_id` `A`, see the `download-approval` beacon; `approve-download` for `B` leaves it pending; for `A` clears it.

Contracts: [contracts/actions.md](contracts/actions.md). Entities: [data-model.md](data-model.md).

## Manual check (after the UI tasks)

Open the game on the fixture folder: the locked facility shows a fence and padlock; build it, Belle's house appears; the build-house and demolish dialogs match the approved mockup.
