# Implementation Plan: Remaining Workplaces

**Feature Directory**: `specs/014-remaining-workplaces` | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/014-remaining-workplaces/spec.md`; audit in [research.md](research.md) R0.

## Summary

Re-scoped 2026-12-16: the registry types, the `Workplace:` entries, the store kinds, presence and the fallbacks are built (features 2, 3, 5). What is left is (1) characterization scenarios with this feature's fixtures, (2) a small headless library `MarsTown.Workplaces` that derives open suggestions and findings from events, adds `places[].findings` to the colony JSON through 003's contributor hook and provides two beacon kinds (`xavier-suggestion`, `scrooge-finding`) for 006's registry, and (3) the drawing of two labeled places (audit office, review office), the agents standing there, Scrooge at the building of the feature he audits with the audit office as the fallback (decided 2026-12-16, research R14), Wright and any other Wright standing on farm tiles (decided 2026-12-16: Wright works at the farm, on any farm square; several Wrights are told apart by worktree and take different tiles by a fixed rule), the findings tag and the two beacons in `MarsTown.Scene` and `MarsTown.Game`, which waits for a new approved mockup and for the developer's approval of each golden image. Everything is Red-Green. Nothing waits for a Draft spec.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`), as the built features.

**Primary Dependencies**: none new. The library uses `MarsTown.Store`, `MarsTown.Colony` and `MarsTown.Desk` (project references) and `System.Text.Json`. The drawing uses `MarsTown.Scene` and MonoGame through `MarsTown.Game` as built. No download, no package, no technology choice (an extra project needs none).

**Storage**: the colony store (events only); no tables, no store code (template v2 is built).

**Testing**: xUnit; the scenario harness of 003 (`tests/MarsTown.Colony.Tests/Scenarios`) for places and presence; a new `tests/MarsTown.Workplaces.Tests` (it links 002's harness as `MarsTown.Aliens.Tests` and `MarsTown.Carol.Tests` do) for open items, contributor and beacons; `tests/MarsTown.Scene.Tests` for primitives; `tests/MarsTown.Game.Tests/Golden` through `SceneImage` for images. Fast tests only; run with `tools/check.ps1 -Only <name>`.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: one new headless library with its test project, plus additions to `MarsTown.Scene`, `MarsTown.Game`, `MarsTown.Desk` (registration only, if D7 is accepted the kinds live in the new library) and the test projects.

**Constraints**: report text is data and never evaluated; no private state; no new rules for presence, expiry or beacons; no existing approved golden image is edited or deleted (new and changed renders go to `Golden/candidates/`); `.claude/agents/*.md` are not edited.

**Scale/Scope**: two new drawn places, the Wright figures on farm tiles (no cap), the place rule for Scrooge (feature building, else the audit office), two beacon kinds, one findings list, about eight golden candidates.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows the auditing, review and refactor work of the agents on the map | Pass |
| II. Windows desktop app in C# | C#/.NET 10, MonoGame DesktopGL through the built game; nothing else | Pass |
| III. Red-Green TDD (non-negotiable) | Each code task has its test task and a "run, see red for the right reason" step; characterization tests are proven by a deliberate break | Pass |
| IV. Markdown is definitive | The kinds are documented (002); this feature updates `docs/Agent_Project.md`, `docs/style-guide/` and `docs/Agent_Workplaces.md`; HTML mirrors are regenerated | Pass |

Post-design re-check: still pass. One new project (research R11); Complexity Tracking below.

## What exists (the interfaces this plan uses, all built)

| From | Used | Where |
|---|---|---|
| 002 | `ColonyStore`, `History(HistoryFilter)`, kinds `suggestion`, `finding`, `resolved`, `ReportValidator`, `TestClock` | `src/MarsTown.Store` |
| 003 | `PlaceTypes`, `IColonyContributor`, `ColonyContext`, `ColonyExtensions.SetPlaceField`, warnings, scenario harness | `src/MarsTown.Colony`, `tests/MarsTown.Colony.Tests/Scenarios` |
| 004 and 012 | `SceneBuilder` partials, `Layout`, `Shapes`, `Palette`, `BitmapFont`, `ColonyReader`, `ColonyView`, `SceneImage`, golden tests | `src/MarsTown.Scene`, `src/MarsTown.Game`, `tests/MarsTown.Game.Tests/Golden` |
| 005 | `PresenceRules`, `ColonyPlaceDirectory`, presence rows in the colony JSON, `SceneBuilder.Presence.cs` | `src/MarsTown.Presence`, `src/MarsTown.Scene/Presence` |
| 006 | `IBeaconKind`, `BeaconRegistry`, `BeaconItem`, `DeskBeacons`, `DeskPanel`, `DeskController` | `src/MarsTown.Desk`, `src/MarsTown.Game/Desk` |
| 008 | `farm` place, `FarmLayer` | `src/MarsTown.Farm`, `SceneBuilder.Farm.cs` |

| 009, 010 | the pattern: library, contributor, `FolderSource` registration, beacon kind registration, candidates with a skipped test | `src/MarsTown.Aliens`, `src/MarsTown.Carol` |

## Red-Green order (binding on tasks.md)

Every code task is preceded by its test task and a "run, see red for the right reason" task. A test that is red only because a member does not exist is not red evidence: create the member as a stub that compiles and returns a wrong answer, then run. A test that passes at once because the behavior is built is a characterization test: break the code on purpose, see it fail, revert. Phases:

1. **Setup (T001-T003)**: reconcile, baseline, the old gate.
2. **US1 characterization (T004-T008)**: scenarios for the agents with this feature's fixtures, Wright at the farm, two Wrights in two worktrees; pin the scene's current fallback.
3. **US2 data side (T009-T017)**: new library, open items, contributor, beacon kinds.
4. **US3 characterization and docs (T018-T020)**, and the **Scrooge place rule and findings by feature (T047-T052)**, added 2026-12-16 (research R14): buildable now, no developer input.
5. **Developer gate (T021)** and the drawing (T022-T042): mockup, layout, the two offices, figures, Wrights at the farm, findings tag, beacons in the desk, golden candidates; **T043** the developer approves each candidate.
6. **Style guide and polish (T044-T046)**.

T001-T020 and T047-T052 can be built now, with no developer input and no Draft spec. T021-T046 and T053-T054 stop at T021 (new mockup) and at T043 (each golden image).

## Project Structure

### Documentation (this feature)

```text
specs/014-remaining-workplaces/
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- workplace-data.md
`-- tasks.md
```

### Source Code (new files marked +; everything else exists)

```text
src/
|-- MarsTown.Workplaces/                 # + new headless library (references Store, Colony, Desk)
|   |-- OpenItem.cs                      # +
|   |-- OpenItems.cs                     # + derive open suggestions and findings from events
|   |-- WorkplaceContributor.cs          # + places[].findings
|   `-- WorkplaceBeacons.cs              # + XavierSuggestionBeaconKind, ScroogeFindingBeaconKind
|   (WorkplaceContributor routes each finding to the place of its feature, else audit-office; OpenItem has Feature)
|-- MarsTown.Scene/
|   |-- Layout.cs                        # edit: WorkplaceTile(type), FarmFigureTile(k)
|   |-- ColonyReader.cs, ColonyView.cs   # edit: places[].findings
|   |-- SceneBuilder.Workplaces.cs       # + the two offices, the findings tag and the Wrights at the farm
|   `-- Presence/SceneBuilder.Presence.cs# edit: figure and walk ends at the two offices and the farm
|-- MarsTown.Game/
|   |-- FolderSource.cs                  # edit: register WorkplaceContributor
|   `-- Desk/DeskController.cs, DeskPanel.cs  # edit: register the two kinds, labels and shapes
tests/
|-- MarsTown.Workplaces.Tests/           # + new
|-- MarsTown.Colony.Tests/Scenarios/     # + workplaces-*.scenario.json and WorkplaceScenarioTests.cs
|-- MarsTown.Store.Tests/Scenarios/Presence/ # + expiry cases for the agents (existing home of presence tests)
|-- MarsTown.Scene.Tests/                # + WorkplaceSceneTests.cs, LayoutTests additions
`-- MarsTown.Game.Tests/Golden/candidates/   # + workplaces-*.png (never into Golden/ without approval)
docs/
|-- Agent_Project.md, Agent_Workplaces.md   # edited (T020, T044)
`-- style-guide/map.md, agents.md           # edited after approval (T044)
```

**Structure Decision**: one new library, as 009 and 010 did, and all drawing in the existing Scene and Game projects, as 009 and 012 did. No second drawing path.

## Decisions made in planning (details in research.md)

- **D1** Separate audit and review offices (spec assumption; the developer may change it).
- **D2** Tiles from the mockup; a test pins no overlap.
- **D3** The mockup is a gate (T021).
- **D4** "Dealt with": the `resolved` event ends an item at once (proposal P2).
- **D5** No desk action to write `resolved` in this feature.
- **D6** Warning codes are 003's hyphenated ones.
- **D7** New library `MarsTown.Workplaces`.
- **D8** A place is drawn only when an agent lists its type.
- **D9** Emitting the reports is for the agents' definitions; the developer decides.
- **D10** The `Agent_Workplaces.md` "assumption" sentence is reworded after the developer confirms.
- **D11** (open) Whether `architecture-place` stays at all now that Wright is at the farm whenever he works (research D11).
- **D12** (replaced 2026-12-16) Wrights stand on any farm tile, on the plots, k-th Wright by worktree path takes the k-th tile of a fixed order, no cap or chip (research R13).
- **D14** (decided) Scrooge stands at the building of the feature his report names; the audit office is the fallback; no new registry type (research R14).
- **D15** (open) Whether Xavier also goes to the building of the feature he reviews.
- **D16** (open guess) Scrooge at a building cuts the roof away like Hodor (mockup G11).

## Amendment (2026-12-16): beacons over the offices

The data library keeps its shape. `XavierSuggestionBeaconKind.Place` is `review-office` and `ScroogeFindingBeaconKind.Place` is `audit-office` (006's new `IBeaconKind.Place`, T035); the Scrooge kind counts every open finding; `WorkplaceContributor` lists every open finding at `audit-office` (T052's grouping by feature goes away); `OpenItem.Feature` stays (it names the feature in the list text). The scene drops the findings tag (`SceneBuilder.Workplaces.cs`) and the desk beacon registration of T034 is replaced by 006's beacon layer (`MarsTown.Scene/SceneBuilder.Beacons.cs`, `BeaconPanel`). Presence, the offices, Scrooge at a building and the Wrights are unchanged.

**Red-Green order (binding on tasks T057-T066)**: gate shared with 006 T031; findings to the audit office (T058-T059); beacon kinds (T060-T061, need 006 T035); scene tag removal (T062-T063); pin Scrooge at a building (T064); candidates (T065); docs and check (T066).

### Golden images and candidates that change or go away

No approved golden file is edited or deleted. All are unapproved candidates in `tests/MarsTown.Game.Tests/Golden/candidates/`:

- Replaced and retired (T065) once the developer approves the 006 images: `desk-xavier-beacon.png` and `desk-scrooge-beacon.png` (replaced by 006's `beacons-map`, `beacons-several` and `panel-xavier-list`, `panel-scrooge-list`), `workplaces-findings.png` (the findings tag is gone; replaced by `beacons-map`).
- Re-rendered as new candidates only if they differ (T065): `workplaces-at-work`, `workplaces-idle`, `workplaces-fallback` (beacons over the offices appear when a fixture has open findings or suggestions), `wrights-*` (should not change). They stay candidates for the developer's individual approval (T043).
- Approved whole-map and desk images that change (`three-specs`, `tentative`, `presence`, `sample-sheet`, `desk-*`) are 006's candidates (006 plan), not repeated here.

## Complexity Tracking

| Item | Why | Simpler alternative rejected |
|---|---|---|
| New project `MarsTown.Workplaces` and its test project | Open-item derivation, the colony contributor and beacon kinds belong to no existing library (Desk owns the registry, not another feature's kinds; Colony reads through a narrow port) | Putting them in `MarsTown.Desk`: mixes a colony contributor into the desk (research R11) |
