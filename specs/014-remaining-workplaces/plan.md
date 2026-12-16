# Implementation Plan: Remaining Workplaces

**Branch**: not applicable (spec directory `specs/014-remaining-workplaces`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/014-remaining-workplaces/spec.md`

## Summary

Add two new workplace types to the place registry (feature 3), `audit-office` (Scrooge) and `review-office` (Xavier), and draw three places on the map: those two and `architecture-place` (Wright's work beyond the farm), which feature 3 already lists. Presence, expiry, the mismatch and unknown-type fallbacks and the beacon mechanism are the rules of features 5 and 6; this feature supplies the new places, their layout slots, their labeled shapes, and two beacon sources: open Xavier suggestions (always a beacon) and open Scrooge findings (shown at his place always, a beacon only when `needs_decision`). Suggestions and findings are events in the colony store, which needs three new report kinds (template v2, proposal P1 in research.md). Everything is Red-Green: scenario-harness tests and fixture agent definitions first.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`), as features 2 and 3.

**Primary Dependencies**: none new. Library code uses what features 2 and 3 use (`Microsoft.Data.Sqlite`, `System.Text.Json`). UI code uses MonoGame.Framework.DesktopGL 3.8.6.1 (approved, cached) through feature 4's drawing layer.

**Storage**: the colony store of feature 2 (events only). No new tables. Template v2 (consolidated in 002's `contracts/template-v2.md`, built by 002) adds the three kinds.

**Testing**: xUnit; feature 3's scenario harness (fixture repo, event script, expected colony JSON, test clock); feature 4's golden-image check for the scene (SC-005). Fast tests only; golden images are not `Slow` unless 4 marks them so.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: additions to the existing colony library (feature 3), the store library (feature 2, template v2 only) and the UI project (feature 4).

**Performance Goals**: none beyond 4 and 6.

**Constraints**: report text is data and is never evaluated (spec Edge Cases); no private state (spec Assumptions); no new rules for presence, expiry or beacons (spec Assumptions).

**Scale/Scope**: three places, two beacon kinds, three report kinds, six labeled shapes at most (three place shapes, two beacon marks, a finding mark).

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows the auditing, review and architecture work of the agents on the map | Pass |
| II. Windows desktop app in C# | C#/.NET 10, MonoGame DesktopGL; nothing else | Pass |
| III. Red-Green TDD (non-negotiable) | Each phase starts with scenario tests that are run and seen red for the right reason (see Red-Green order) | Pass |
| IV. Markdown is definitive | The new places and report kinds are documented in the Markdown trees (`docs/colony-report-template.md`); a doc test covers the kinds (T006) | Pass |

Post-design re-check: still pass. No new projects; Complexity Tracking is empty.

## Interfaces assumed from other features

Features 3 to 6 and 8 are Draft and have no plans yet. Names below are the ones this plan needs; when those plans are written, reconcile (task T001 does it before any code).

| From | Needed | Used for |
|---|---|---|
| 002 | `ColonyStore.Report/Query`, `ReportValidator`, template versions, `IClock`; `place_type` field on reports | New kinds; scenario scripts |
| 003 | Place registry (a list of `PlaceType` entries: stable name, label, shape id, layout slot), `Colony` JSON with `places`, `agents`, `warnings`; `Workplace:` parsing; scenario harness | New registry entries; expected JSON |
| 004 | Map layout (tile grid), labeled-shape drawing, golden-image check | Shapes, scene golden |
| 005 | Presence rules: stand at the place named by the report if listed in `Workplace:`, expiry home, mismatch and unknown-type warnings, overlap rule | Scenarios only; no code here |
| 006 | Beacon kind registry (`BeaconKind`, items with who and when, count, list) | Two new kinds |
| 008 | The farm place type (`farm`) | Wright scenario 4 |

## Red-Green order (binding on tasks.md)

Every task list for this feature MUST put the test task before its code task, with a "run, see red for the right reason" step between them. A test that passes at once because feature 5 or 6 already does the work is strengthened until it can fail (break the rule on purpose, see red, revert). Phases:

1. **Reconcile and fixtures**: confirm interface names; fixture agent definitions for Scrooge, Xavier, Wright (two types) and a made-up type.
2. **Store kinds (template v2)**: built by 002 (T037 to T057). This feature waits for it and adds scenario tests through the real store.
3. **US1 places and presence**: registry tests and scenarios 1-5, red, then registry entries and layout slots, green. Then the golden-image check for scenario 6.
4. **US2 beacons**: scenarios for Xavier counts and dealing with, Scrooge findings with and without decision, red, then the two beacon sources and the place findings list.
5. **US3 unknown type**: scenarios, then labels check (SC-004).
6. **Polish**: check script, TDD check, Markdown links.

## Project Structure

### Documentation (this feature)

```text
specs/014-remaining-workplaces/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── workplace-data.md
└── tasks.md
```

### Source Code (paths follow features 2 to 4; reconcile in T001)

```text
src/
├── MarsTown.Store/
│   └── (ReportValidator, schema: template v2 kinds)
├── MarsTown.Colony/
│   ├── Places/WorkplaceTypes.cs        # three registry entries and layout slots
│   ├── Places/PlaceFindings.cs         # open findings of a place, from events
│   └── Beacons/WorkplaceBeacons.cs     # xavier-suggestion, scrooge-finding kinds
└── MarsTown.Game/
    └── Drawing/WorkplaceShapes.cs      # labeled shapes for places and beacons
tests/
├── MarsTown.Store.Tests/Constraints/WorkplaceKindsTests.cs
└── MarsTown.Colony.Tests/
    ├── Scenarios/Workplaces/*.json + WorkplaceScenarioTests.cs
    └── Golden/workplaces-at-work.png
docs/colony-report-template.md          # kinds documented (edited)
```

**Structure Decision**: no new projects. Everything is small additions beside the code that features 2 to 4 create.

## Decisions made in planning (details in research.md)

- **D1** Place type names: `audit-office`, `review-office`, `architecture-place`; separate buildings (spec assumption).
- **D2** Layout: the three offices sit in a "workplace row" of 4's map layout; the architecture office is beside the farm.
- **D3** Suggestions, findings and their ending are events of three new kinds (template v2); proposal P1 for the developer.
- **D4** The "dealt with" lifecycle (moved to plan): a `resolved` event ends a suggestion or finding at once; its beacon goes and it leaves the place list in the same derivation. Resolved items stay in store history only. Proposal P2.
- **D5** Two agents at one place: this feature adds no rule; 005's decided overlap rule applies.
- **D6** Mismatch and unknown types are warnings in the colony JSON with 003's codes `place-type-not-listed` and `workplace-unknown-type` (shape `{code, subject, message}`); this feature tests them.

## Complexity Tracking

Empty.
