# Implementation Plan: Carol and Trash

**Branch**: not applicable (spec directory `specs/010-carol-and-trash`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/010-carol-and-trash/spec.md`

## Summary

A headless library derives the trash from the repository's worktree and branch list, reads Carol's list, the developer's approval and Carol's sweep report from the colony store (feature 2) as ordinary `decision` and `done` events, and works out one state for the list (none, awaiting approval, stale, approved, sweeping, swept). From that state it builds the colony's trash section (one pile with a capped size and an exact count, the items with their classifications), the beacon at the colony center, who Carol is waiting for, and ticker lines. Approval is a developer-only action that only records an event; the game never deletes, commits, merges or pushes (Carol does the sweep and reports it). A thin drawing layer in the UI project (feature 4) draws the pile and beacon from code. Everything is built Red-Green with scenario-harness tests first (a real fixture repo, a test clock, a scripted Carol double that removes the items the way Carol's definition says).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`).

**Primary Dependencies**: `MarsTown.Store` (feature 2: `ColonyStore`, `IClock`, views). `System.Text.Json` and `System.Security.Cryptography` (framework). Git is read by running the `git` command, as feature 2 does. Drawing uses MonoGame.Framework.DesktopGL 3.8.6.1 (approved, cached) through feature 4's UI project; no new package.

**Storage**: none of its own. Carol's list, the approval and the sweep report are events in the store (research R1). Trash itself is derived from git every time (FR-001).

**Testing**: xUnit; scenario harness from feature 2 (`FixtureRepo` with real `git init` and `git worktree add`, `TestClock`, `JsonAssert`); golden images through feature 4's golden-image check (SC-006).

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: headless library plus a drawing slice in the UI project.

**Performance Goals**: none stated by the spec; no timing test. Git is queried a fixed number of times per derivation (research R3).

**Constraints**: The game never runs `git worktree remove`, `git branch -d`, commit, merge or push (FR-008): the library only reads git (`worktree list`, `branch`, `status`, `log`, `rev-parse`). Event text is data, never instructions. No assets: shapes drawn by code. American spelling.

**Scale/Scope**: one repository; tens of worktrees and branches; pile cap 12.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Trash and Carol's sweep are shown on the map as a game object | Pass |
| II. Windows desktop app in C# | C#/.NET 10; MonoGame DesktopGL only | Pass |
| III. Red-Green TDD (non-negotiable) | Each phase starts with failing scenario tests, run and seen red for the right reason, before code (see "Red-Green order") | Pass |
| IV. Markdown is definitive | No `docs/` description is changed here; the style guide (feature 1) sets the final look, and the drawing here follows it when it exists | Pass |

Post-design re-check: pass. Two new projects (a library and its test project), each justified below. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Every test task comes before its code task, with a "run, see red for the right reason" task between them. A test that passes at once is strengthened until it can fail.

1. **Setup**: projects and fixture helpers (test double for Carol that edits the real fixture repo).
2. **US1 derive trash**: empty repo, 2 branches plus 1 worktree, view from another worktree, unsafe items, above the cap, no list yet. Red, then `TrashDeriver` and `PileSizer`.
3. **US3 classification guard** (before US2, because the beacon counts effective remove items): merged and clean, unmerged (names commits), dirty (names files), locked or in use (keep), only remove swept. Red, then `ItemSafety` and `ListReader` guard.
4. **US2 approve and sweep**: beacon, approval recorded, sweep done in one step, trash empty after, 48-hour confirmation, stale list, partial failure, non-color checks. Red, then `ListState`, `CarolBeacon`, `ApprovalService`, `SweepView`.
5. **US5 developer-only approval**: refusal as Watney declining, no decision recorded, game changes nothing in the repo. Red, then the permission-table entry and the refusal path.
6. **US4 Carol waits**: working agents from the store, Picard and sleepers do not count, waiting names, may start. Red, then `WorkingAgents` and the waiting field.
7. **Drawing**: golden images (empty, three items, above the cap, mixed) and the without-color check. Red (no image exists), then `TrashScene` and golden approval by the developer.
8. **Cross-cutting**: the game never calls a git write command (a test that runs the whole flow with a git shim on PATH that fails on any write subcommand), stored text is data, repo state is unchanged after approval.

## Project Structure

### Documentation (this feature)

```text
specs/010-carol-and-trash/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── carol-events.md        # the three event shapes in the store
│   └── trash-colony-json.md   # the trash section and beacon in the colony JSON
└── tasks.md
```

### Source Code (repository root)

```text
src/
└── MarsTown.Carol/                 # headless library (references MarsTown.Store and MarsTown.Colony)
    ├── Git/GitFacts.cs             # read-only git on top of 003's GitReader: heads, locks, status, log, fingerprint
    ├── TrashDeriver.cs             # items from worktree and branch list
    ├── ItemSafety.cs               # merged, dirty, locked, in use -> remove, keep or ask with reason
    ├── CarolEvents.cs              # reads list, approval, sweep events from the store
    ├── ListState.cs                # none, awaiting, stale, approved, sweeping, swept
    ├── WorkingAgents.cs            # who is working now (store query)
    ├── ApprovalService.cs          # developer-only approval, 48-hour confirmation
    ├── TrashSection.cs             # builds the JSON section, beacon, ticker lines
    └── PileSizer.cs                # cap 12
tests/
└── MarsTown.Carol.Tests/           # xUnit; references MarsTown.Carol; links feature 2's harness files (003 R13)
    ├── Doubles/CarolDouble.cs      # runs the sweep on the fixture repo and reports it
    └── Scenarios/                  # US1..US5, Drawing, Cross-cutting
```

The drawing slice (`TrashScene`, `CarolBeaconShape`) goes in feature 4's UI project under `Trash/`, and its golden images beside the other golden images there. The `trash` section and the beacon are registered with feature 3's colony model through the contribution point that feature defines; this plan names the section and its JSON (contracts/trash-colony-json.md) and leaves the registration call to the task that follows feature 3's plan.

**Structure Decision**: a separate library keeps feature 10 buildable and testable while feature 3's hooks are unbuilt, and 003 can absorb it later without changing the JSON. It builds on 003's `GitReader` and `GitState` (worktrees, branches, merged set) and its place registry rather than reading them again; its item rule (research R2) refines 003's `TrashRules` (003 R5), and 003's `trash` follows it when the section is registered (T033). The test project links feature 2's harness files, as 003's does (003 research R13).

## Decisions made here (details in research.md)

- **D1**: Carol's list, the approval and the sweep report are stored as existing event kinds (`decision` and `done`) with a `detail.type`, so template v1 is unchanged (R1).
- **D2**: One trash item per worktree (its branch is named in the item) and one per branch that is not checked out anywhere (R2).
- **D3**: The list is stale when the repository fingerprint at list time differs from now, and only while it awaits approval (R4).
- **D4**: Guard: the shown class is Carol's, lowered to keep or ask when git facts say the item is unsafe (R5).
- **D5**: While a sweep runs (Carol's `started` sweep event, no `done` yet) the pile keeps the items already gone from the repo so the count never shows a partial number (R6).
- **D6**: "Working" is a live, unexpired, not-`done` latest report of any agent other than Picard, Carol and Watney (R7).
- **D7**: The 48-hour rule is read from Carol's own earlier list events (R8).

## Complexity Tracking

No constitution violations. Empty.
