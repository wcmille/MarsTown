# Implementation Plan: Floyd and Aliens

**Branch**: not applicable (spec directory `specs/009-floyd-and-aliens`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/009-floyd-and-aliens/spec.md`

## Summary

Aliens are not stored as their own rows. Floyd's reports and test results are stored as events in the colony store (feature 2), and the alien picture is a pure projection over those events: a fold in event order that gives each alien its id, state (open, wounded, dead, closed as lost), source, worktree, branch and history, plus Floyd's own state (home, hunting, at the attack site). A small second step turns the aliens into a drawable layout for the alien attack site: at most 12 shapes and an exact count label. The store gets a template version 2 (the extension feature 2 announced), consolidated with the other features' needs in [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md) and built by 002's block "Template v2 (after T036)"; this feature uses its `bug_found` detail rules and the two new kinds, `test_result` and `alien_closed`. The game never runs Floyd, fixes bugs, commits, merges or pushes. Everything is built Red-Green, with the projection tested in memory (fast) and a few scenarios through the real store.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (net10.0).

**Primary Dependencies**: `MarsTown.Store` (feature 2; `Microsoft.Data.Sqlite` comes with it); `System.Text.Json` (framework). No new packages. Drawing uses the MonoGame project of feature 4 (MonoGame.Framework.DesktopGL 3.8.6.1, approved and cached); this feature adds no package.

**Storage**: none of its own. Events in feature 2's SQLite database. Template v2 changes `schema.sql` of feature 2.

**Testing**: xUnit. Projection and layout tests build event rows in memory. Scenario tests use the feature 2 fixture-repo harness (linked source files) and the real store. Golden-image checks of the attack site use feature 4's render-to-PNG test command.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: Headless library (`MarsTown.Aliens`), a store extension, and drawing code added to feature 4's UI project.

**Performance Goals**: none stated; the projection reads the whole event history and folds it (tens of thousands of events); no timing test.

**Constraints**: Never runs Floyd or fixes bugs; never commits, merges or pushes (FR-013). Stored text is data only. Missing or unreadable test results show aliens stale, never dead (FR-014).

**Scale/Scope**: One repository; hundreds of aliens at most; 12 shapes drawn.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows the open bugs of the build as aliens | Pass |
| II. Windows desktop app in C# | C# library, windows-only game | Pass |
| III. Red-Green TDD (non-negotiable) | Every phase in tasks.md is: failing test, run and see red for the right reason, then code | Pass |
| IV. Markdown is definitive | The report template documentation `docs/colony-report-template.md` is updated for v2, and the alien look follows the style guide (feature 1) once it exists | Pass |

Post-design re-check: pass. One new library project and one new test project; the extra store work is the template v2 that feature 2 reserved for this feature. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

1. **Setup**: the two projects, built clean.
2. **Store template v2** (US4 sc.2, FR-012): built by 002 (tasks T037 to T057 there). This feature only waits for it, then adds scenario tests of its own through the real store (T003 to T008 here are the gate and those scenarios).
3. **US1** projection of Floyd's reports and hunt (sc.1-3), then the attack site layout (sc.4-5), then the golden-image checks after the developer approves a mockup.
4. **US2** red and green moves, return home, a dead alien that fails again.
5. **US3** failing tests as aliens, one alien per test, currency, stale, closed as lost, persistence over sessions.
6. **US4** the event history through the real store.
7. **Polish**: grayscale check (SC-004), complexity, quickstart.

## Project Structure

### Documentation (this feature)

```text
specs/009-floyd-and-aliens/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── report-template-v2.md
│   └── aliens-library.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── MarsTown.Store/                 # feature 2; edited: schema.sql, ReportValidator.cs (template v2)
└── MarsTown.Aliens/                # new, headless
    ├── EventRow.cs                 # one stored event, parsed
    ├── StoreEventReader.cs         # history query -> EventRow list
    ├── Alien.cs                    # Alien, AlienState, AlienSource, AlienEvent
    ├── FloydState.cs               # Home, Hunting, AtSite
    ├── AlienProjector.cs           # fold: events -> AlienColony
    ├── AlienColony.cs              # aliens, Floyd's state, stale flags, tracked tests
    ├── AlienSiteLayout.cs          # at most 12 shapes, count label
    └── LostAlienCloser.cs          # appends alien_closed events at Start new day
tests/
└── MarsTown.Aliens.Tests/
    ├── ProjectorTests.cs           # in memory, US1-US4
    ├── LayoutTests.cs
    ├── Scenarios/                  # through the real store (harness files linked from Store.Tests)
    └── Golden/                     # attack-site images (depend on feature 4)
tests/MarsTown.Store.Tests/Scenarios/TemplateV2Tests.cs      # edited area of feature 2
```

Drawing of the alien kind is added to feature 4's UI project in the file that holds its map-object drawing (named when 004 is built).

**Structure Decision**: Aliens are a derived view, so no table is added. A separate library keeps the feature headless and keeps feature 2's store free of game rules; the store only validates the report shapes.

## Assumptions (decided in planning)

- **A1**: Floyd is the agent named `Floyd`. A hunt starts with his `started` report and ends with his `done`. His `bug_found` report (template v2) carries N and one entry per bug.
- **A2**: Moved from the spec: how the game learns of test results. Agents report `test_result` events; the game's own run (feature 8) records the same kind with `source: game`. The latest event for a test wins, so a game run, which is later than the reports before it, wins on disagreement (FR-015).
- **A3**: Alien identity: an alien from a Floyd report is `<event id>-<index>`; an alien from a failing test with no alien yet is `<event id>-t<index>`. Aliens are keyed by worktree path and branch.
- **A4**: A green result on an open alien (no red yet) changes nothing: the alien must go red first, so no rule is skipped (SC-002).
- **A5**: Which tests count for aliens (spec Assumptions): the project's fast tests that the game's run covers (feature 8's run uses the fast filter). Agents may report any test.
- **A6**: A bug with no test yet is tied to a later test by the bug's id: a red `test_result` entry that names `bug` adopts that id's open alien and gives it the test name.
- **A7**: "Lost": at Start new day, after the game's results are recorded, each open alien that came from a Floyd report, has no test and was reported before that moment, is closed as lost. Feature 8 must call `LostAlienCloser` in its Start new day sequence (a task here, owed until 008 exists).

## Spec changes needed

None blocking. The spec says "open or wounded alien is shown DECIDED: a new alien..." in US2 sc.5 and has a stray "..", in FR-016; both read correctly and are left to the developer.

## Complexity Tracking

Empty.
