# Implementation Plan: Colony Center Desk

**Amendment 2026-12-16**: the beacons move onto the map and the desk screen goes away; see "Amendment" at the end.

**Branch**: not applicable (spec directory `specs/006-colony-center-desk`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/006-colony-center-desk/spec.md`

## Summary

A headless desk library (`MarsTown.Desk`) that lists what is waiting on the developer (beacons from a registry of beacon kinds) and performs the developer-only actions: Mark Planned, move back to Draft, answer a question, approve, reject or defer a merge. It adds no state of its own. Questions, answers, merge-decision requests, decisions and "acted on" marks are append-only events in the colony store; the open and acted-on states are derived by SQL views. Mark Planned and back to Draft edit the status line of `spec.md` (the file is the authority, decided by the developer) and also store a `spec_status` event. Every action is checked against the one permission table of feature 003 and refused as Watney declining when the actor is not the commander. The desk panel (a MonoGame scene in the app of feature 004) draws the beacons and lists; its tasks wait for an approved mockup. Everything is built Red-Green, scenario-harness tests first.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`).

**Primary Dependencies**: `MarsTown.Store` (002), `MarsTown.Colony` (003: colony model, permission table, `act`, file-edit guard), `MarsTown.Game` (004: scene and ticker, MonoGame.Framework.DesktopGL 3.8.6.1 with MonoGame.Library.SDL and OpenAL, approved and cached). No new package is added by this feature.

**Storage**: the 002 SQLite store (new kinds and views, template v2: see research R2) and the `Status` line of `specs/<n>/spec.md`. No private desk state (FR-010).

**Testing**: xUnit, the scenario harness from 002 and 003 (fixture repo, event script, expected JSON), and golden-image checks from 004 for the panel.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: headless library plus a panel in the existing desktop app.

**Performance Goals**: none stated; no timing test.

**Constraints**: never commits, merges or pushes (FR-004, SC-004); all text is data (FR-012); no network.

**Scale/Scope**: one developer, tens of waiting items.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | The desk shows the developer what the build process needs from them | Pass |
| II. Windows desktop app in C# | C#/.NET 10 library and a MonoGame panel; no other target | Pass |
| III. Red-Green TDD (non-negotiable) | Every phase below starts with failing scenario tests that are run and seen red for the right reason before code | Pass |
| IV. Markdown is definitive | The desk edits only the `Status` line of spec files; it changes nothing in `docs/` | Pass |

Post-design re-check: still pass. One new project (`MarsTown.Desk`) plus one test project; Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Each phase: failing tests, run and seen red for the right reason, then code, then green.

1. **Project, store dependency and registry**: `MarsTown.Desk`; wait for the template v2 kinds, first-wins triggers and views built in the 002 store (002 tasks T037 to T057); beacon-kind registry and permission rows with fake beacon kind and fake developer-only action tests (moved-to-plan note).
2. **US1 beacons**: three initial beacon kinds, counts, item lists, empty desk, desk JSON section.
3. **US3 permission refusals** (before the actions, so no action exists without its guard): desk actions registered in the 003 permission table (commander only), refusal for agent and Watney, refusal through file editing, fake developer-only action test.
4. **US2 Mark Planned and back to Draft**: status line editor, `spec_status` event, confirmation, already Planned, missing spec, missing status line.
5. **US4 questions**: store template v2 additions (question answer), views, ask, answer, only commander answers, text as data.
6. **US5 merge decisions**: decision request (Picard), approve, reject, defer, acted-on, no commit, first recorded wins.
7. **Ticker lines** for every action (FR-011).
8. **Panel** (BLOCKED until the developer approves a desk mockup): beacon drawings, list view, confirmation dialog, golden images.

## Project Structure

### Documentation (this feature)

```text
specs/006-colony-center-desk/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── store-additions-v2.md      # pointer to 002's consolidated template-v2.md
│   └── desk-actions.md            # actions, results, permission rows, CLI form
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── MarsTown.Desk/                     # headless desk library (new)
│   ├── Beacons/                       # IBeaconKind, BeaconRegistry, DraftSpecBeacon, QuestionBeacon, MergeBeacon
│   ├── Actions/                       # DeskActions (MarkPlanned, BackToDraft, Ask, Answer, DecideMerge), ActionResult
│   ├── SpecStatusFile.cs              # read and rewrite the Status line only
│   └── DeskView.cs                    # desk JSON section
├── MarsTown.Store/                    # 002: template v2 kinds, views, triggers (schema additions)
└── MarsTown.Game/Desk/                 # 004's app: desk panel (after mockup approval)
tests/
├── MarsTown.Desk.Tests/               # scenarios US1..US5, ticker, fakes
└── MarsTown.Store.Tests/              # constraint tests for the v2 additions
```

**Structure Decision**: one new headless library so the desk is usable by tests, the `marstown` command and the UI. Store additions belong in the 002 project (it owns the schema); the panel belongs in 004's app project.

## Interfaces with other features (assumed, to confirm when 003 and 004 are planned)

- **002**: the consolidated template v2 ([contracts/template-v2.md](../002-colony-store/contracts/template-v2.md): kinds `answer`, `decision_request`, `decision_acted`, the `decision` choice shape, views and first-wins triggers), built by 002's block "Template v2 (after T036)". Proposal P1 in research.md is settled there.
- **003**: a registrable permission table (`Register(actionName, allowedActors)`), `act` registration for desk actions, the file-edit guard that refuses a developer-only status change by a non-commander, refusal recorded as an event, a colony-JSON contributor hook for the `desk` section. Proposal P2.
- **004**: ticker templates registry (desk adds templates for the new kinds), scene renderer for golden images, app project for the panel.
- **005**: reads `v_open_questions` to show "waiting for a decision".
- **008, 010, 011, 014**: add beacon kinds and actions through the registries here; no change to this plan.

## Amendment (2026-12-16): beacons on the map, no desk screen

**Summary**: `MarsTown.Desk` is unchanged but for one new member: each `IBeaconKind` names the `place` its beacon floats over (default `data-core`), and `DeskView` writes it. The drawing moves from `src/MarsTown.Game/Desk/DeskPanel.cs` (a screen with a room, desk, wall screens and beacons) to a beacon layer in `MarsTown.Scene` (`SceneBuilder.Beacons.cs`, one drawing path for the map and the sample sheet) and an overlay `BeaconPanel` in `MarsTown.Game/Desk/`. `DeskController` becomes `BeaconController` (click a beacon or the colony center, B/Shift+B/Enter/Escape, no D). `DeskPanelSession` (the confirmation flow) is reused unchanged. Decisions made: overlay panel (D1, recommended), B key (D2), data-core fallback (D3).

**Constitution check**: unchanged; Red-Green order below; Markdown stays definitive (style guide `docs/style-guide/beacons.md`).

**Red-Green order for the amendment (binding on tasks T031-T050)**:

1. Gate (T031): the developer approves `beacons.png` and decides D1 to D5. Only T032-T035 (data side and pins) may start before.
2. Pin the old behavior (T032-T033): tests drive the existing controller and session and assert results, not drawing; shown red by a deliberate break.
3. Data (T034-T035): `place` in the desk JSON.
4. Scene (T036-T041): layout, drawing, hit test, hover. 004's colony center (US10) must be built before T042.
5. Controller and panel (T042-T045), candidates (T046-T047), approval and retirement (T048), docs (T049), check (T050).

**Source Code (amendment)**: `src/MarsTown.Desk/Beacons/IBeaconKind.cs` (+`Place`), `DeskView.cs` (+`place`); `src/MarsTown.Scene/SceneBuilder.Beacons.cs` (+, beacon layout, shapes, hit areas, hover registration); `src/MarsTown.Game/Desk/BeaconPanel.cs` (+), `BeaconController.cs` (+); `MapWindow.cs` (forwards clicks and keys, D removed once approved); `DeskPanel.cs`, `DeskController.cs` (retired at T048); tests in `tests/MarsTown.Desk.Tests`, `tests/MarsTown.Scene.Tests`, `tests/MarsTown.Game.Tests`.

### Golden images and candidates that change or go away (amendment, 2026-12-16)

No approved file in `tests/MarsTown.Game.Tests/Golden/` is edited or deleted by a task here. Every new render is a candidate in `Golden/candidates/` with its test skipped until the developer approves that image (T048).

New candidates (this feature, T046): `beacons-map` (the whole map with beacons over the review office, the audit office and Watney's data core, the colony center beside Watney), `beacons-hover` (a beacon hovered: label and tooltip), `beacons-several` (four kinds over Watney's data core, a 128 count), `beacons-fallback` (a beacon whose place is not drawn, over the data core), `beacons-focus` (the focus ring), `panel-scrooge-list`, `panel-question-list`, `panel-xavier-list` (the overlay with the kinds strip and a list), `panel-selected` (an item with its action buttons), `panel-confirmation`, `panel-empty` ("Nothing is waiting").

Approved images that this replaces, kept until the developer approves the new ones and then retired by an approved change (T048): `desk-beacons.png`, `desk-open-list.png`, `desk-empty.png`, `desk-confirmation.png`, `desk-selected.png`. Their tests and `DeskPanel` stay green until then, which is why the new overlay is a new class (`BeaconPanel`) and not an edit of `DeskPanel`.

Whole-map images whose fixture holds a waiting item (a Draft spec, a question, a merge decision, a suggestion or a finding) draw a beacon from T037 on: render each into `Golden/candidates/<name>.beacons.png` only if it differs, never over the approved file, and list them in the report (T046). Expected: `three-specs` (Draft specs), `tentative`, `presence`, `sample-sheet` (the beacon kinds join the sheet), and any other the golden suite shows. Fixtures with nothing waiting (`empty`, `stale`, `farm`, `progress`, `cutaway`, `ticker`, the `alien-*` images) must not change; a test pins that the scene with no waiting item equals today's, primitive for primitive. Spec 004's amendment (the colony center, no labels at rest) also moves these images: both sets are candidates and the developer approves them together.

014's candidates `desk-xavier-beacon`, `desk-scrooge-beacon` and `workplaces-findings` (unapproved) are replaced by the beacon images above (014 T065).

## Complexity Tracking

Empty.
