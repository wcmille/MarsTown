# Implementation Plan: Research Facility, Houses and Belle

**Branch**: not applicable (spec directory `specs/011-research-facility-and-belle`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/011-research-facility-and-belle/spec.md`

## Summary

A small headless library, `MarsTown.Houses`, creates the files that define an agent (definition file, notes file, row in `docs/Characters.md`) on a first build and records `built` and `destroyed` state events in the store. Nothing is ever deleted: demolishing records `destroyed`, the game hides the house, the files stay, and building again records `built` (developer decision, research.md). Houses stay derived (feature 3) from the files and the latest state event. Demolish is a two-call, stateless confirmation. The research facility's state is its latest event, or built when a `research/` folder exists with no event; building it also creates Belle's three artifacts if missing, and it cannot be demolished while her house stands. Belle's downloads wait as a beacon until a recorded developer approval for that exact download exists. Everything is a developer-only action, refused as Watney declining, stored as events through feature 2's existing `decision` kind. UI parts are gated on an approved mockup. Built Red-Green throughout. Open choices are PROPOSALS in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`).

**Primary Dependencies**: `MarsTown.Store` (project reference, feature 2); the framework only. UI phase: feature 4's drawing layer (MonoGame.Framework.DesktopGL 3.8.6.1, approved and cached). No new packages.

**Storage**: Files in the project folder (`.claude/agents/`, `docs/`, `research/`), written only by a first build; state events in the colony store. No database or list of its own (FR-008, FR-017).

**Testing**: xunit. Scenario tests use feature 3's harness (fixture repo, event script, expected colony JSON); unit tests cover name rules, table editing, templates and the file transaction. Tests use temporary folders and a fake `IClock`.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: Headless library with handlers for feature 3's `act`, plus gated UI pieces in feature 4's app.

**Performance Goals**: None; actions touch a handful of small files.

**Constraints**: Never commits, merges or pushes (FR-010); no API key and no network (FR-015); stored text is data; American spelling.

**Scale/Scope**: About 10 agents; one repository per action.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Growing and shrinking the colony of agents is a core visual action; the facility and beacons are shown in the colony | Pass |
| II. Windows desktop app in C# | C#/.NET 10; no other OS, web or mobile code | Pass |
| III. Red-Green TDD (non-negotiable) | tasks.md puts every test task before its code task with a "run, see red for the right reason" task between; see Red-Green order | Pass |
| IV. Markdown is definitive | Writes only the Markdown agent files and table the docs already define; no new documentation tree. Docs owed: none (wiki pages belong to feature 001's trees; a task checks `docs/Characters.md` still parses after build) | Pass |

Post-design re-check: pass. Two new projects (library and its tests), each justified in R1. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

1. **Setup and interface pinning** (no behavior).
2. **Foundational units**: name rules, characters table editing, templates, file transaction, house and facility states from events. Each: tests, run red for the right reason, code.
3. **US1 Build a house** scenario tests, red, then `HouseBuilder` and the `build-house` handler.
4. **US2 Demolish a house** tests (state event recorded, no file touched), red, then `HouseDemolisher` and `demolish-house`.
5. **US3 Research facility** tests, red, then `ResearchFacility`, Belle's template, `build-facility` and `demolish-facility`, and the facility in the colony JSON.
6. **US4 Download approvals** tests, red, then `DownloadApprovals`, `approve-download` and the beacon source.
7. **Cross-cutting**: no commit and no network or key (FR-010, FR-015). Event storage (FR-009) is tested with US1 and reused by the other actions.
8. **UI (gated on an approved mockup and feature 4)**: golden-image tests first (red because no golden or drawing exists), then drawing and dialogs.

## Project Structure

### Documentation (this feature)

```text
specs/011-research-facility-and-belle/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── actions.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
└── MarsTown.Houses/                 # headless library (new)
    ├── AgentNames.cs                # name rules (R3)
    ├── CharactersTable.cs           # find table, add, read rows
    ├── AgentTemplates.cs            # renders definition, notes, Belle, README
    ├── FileTransaction.cs           # staged writes with rollback (R4)
    ├── HouseBuilder.cs              # build-house
    ├── HouseStates.cs               # latest built/destroyed per house and facility from events
    ├── HouseDemolisher.cs           # demolish-house (plan, then record destroyed)
    ├── ResearchFacility.cs          # state, build, demolish (events)
    ├── DownloadApprovals.cs         # pending, approve, beacon source
    ├── HouseActions.cs              # handlers registered with 003's act, event recording
    ├── Results/                     # ActionResult, DemolitionPlan
    └── Templates/                   # embedded: agent.md, notes.md, belle.md, belle-notes.md, research-readme.md
tests/
└── MarsTown.Houses.Tests/
    ├── Scenarios/                   # US1..US4 acceptance tests through 003's harness
    └── Units/                       # names, table, templates, transaction
```

UI pieces (drawing of the facility, dialogs) are added to feature 4's project under a `Houses/` folder; their paths are fixed after feature 4's plan.

**Structure Decision**: One library so file mutation stays out of the derive-only model; handlers plug into feature 3's `act`. Tests reuse feature 3's scenario harness by project reference or linked files (decided in T002).

## Assumptions

See [research.md](research.md) R9 for the interfaces assumed from features 3 to 6, and R8 and R13 for the two proposals that need the developer. Tests that touch those interfaces are written against the real names found in T002.

## Complexity Tracking

No constitution violations. Empty.
