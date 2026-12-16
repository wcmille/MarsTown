# Implementation Plan: Colony Model

**Branch**: not applicable (spec directory `specs/003-colony-model`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/003-colony-model/spec.md`

## Summary

A headless library, `MarsTown.Colony`, turns a project folder into one ordered JSON document (the colony). It reads four sources and keeps no state of its own: `specs/*/` files (status line, plan, tasks), agent definition files (`.claude/agents/*.md`), git (worktrees, branches, blame) and the colony store of feature 002 (through small reader and writer interfaces). A static permission table decides which actor (commander, Watney, agent) may do each action; a refusal is returned as Watney declining and recorded as a store event. A status sync copies each spec file's status line into the store. The `marstown` command (feature 002's project) gains `query colony|features|agents|places|trash`, `act`, `sync-status` and `tools` (the MCP tool definitions, generated from the same list the command dispatches on). Everything is built Red-Green: the scenario runner comes first and every acceptance scenario is a scenario file.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`, set in `Directory.Build.props`).

**Primary Dependencies**: none new. `System.Text.Json` (framework), the `git` executable (already required by 002's tests and locator), and project reference to `MarsTown.Store`. No MCP package: only tool definitions are generated (research R7).

**Storage**: none of its own. Reads the 002 store through `IStoreReader`; writes only through the store's report path.

**Testing**: xUnit, local cache only. New project `tests/MarsTown.Colony.Tests`; it links 002's harness files (`FixtureRepo`, `JsonAssert`, `TestClock`) instead of referencing another test project. Scenario files (`*.scenario.json`: fixture files, script, expected colony) are the main test style.

**Target Platform**: Windows 10/11 (constitution II).

**Project Type**: headless library plus two new command areas in the existing console project.

**Performance Goals**: SC-001: deriving a 14-spec, 7-agent fixture in under 1 second after warm-up. One slow-category test (it starts git processes); owed to the orchestrator's slow run.

**Constraints**: No network, no API key, never calls Claude, never commits, merges or pushes (FR-009, FR-016). Database text is data (FR-020). JSON output byte-identical for the same input (SC-004): no clock-derived values other than recorded store times.

**Scale/Scope**: one repository, about 14 specs, about 10 agents; one derive costs about four `git` calls.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | The model is the data every visual feature draws | Pass |
| II. Windows desktop app in C# | C#/.NET 10 library; no other OS, web or mobile target | Pass |
| III. Red-Green TDD (non-negotiable) | Every phase in tasks.md starts with a failing test, a "run, see red for the right reason" task, then code. Stubs that throw `NotImplementedException` are added first so red means a failed assertion, not a missing member | Pass |
| IV. Markdown definitive | No change to `docs/`; feature 5 owns the `Workplace:` line (research R4) | Pass |

Post-design re-check: pass. One new library and one new test project (justified under Structure Decision). Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

1. **Harness first** (US6): scenario runner and JSON difference output, red against a stub deriver.
2. **Open a folder** (US5): refusal without `specs/`, non-git folder, no agent files; red, then the folder opener and the skeleton deriver.
3. **Derive features** (US1.1, 1.2, 1.5 reading side, edge cases): status, stage, counts, height flag, progress, ordering, collisions.
4. **Derive agents, houses, places** (US1.3, US2): agent file reader, registry, place resolution, warnings.
5. **Derive trash** (US1.4): worktrees and branches.
6. **Permissions** (US4.1-4.4, 4.7): table, `act`, refusal event, commander mark-planned, file edit refusal.
7. **Status sync** (US4.5, 4.6, US1.5): replicate, flag with who, run at open.
8. **Tools** (US3): `query colony` and parts, `tools` definitions, Watney message, no session needed.
9. **Cross-cutting**: determinism (SC-004), the MarsTown repository itself (SC-005), timing (SC-001, slow), help text (SC-006), no network or API key, no commit/merge/push surface (FR-016).
10. **The game's sync** (FR-014 amended 2026-12-16, T056, T057): `GameStatusSync.Run(folder, clock)` locates the store and runs `StatusSync` only when the folder has `specs/`, is a git repository and its store is available; it never creates the database, and a store error, a refusal or an I/O error is swallowed (null), so the game keeps what it has. The game calls it at launch (004 T087, T088) and Start new day calls it (008 T031). **Decision, not built**: re-running it when the spec files change. The game's 2-second refresh is the derive path, which must stay write-free, and it has no file-change signal; adding one (a watcher or a content hash per refresh) is new behavior, not a reuse. Until it is asked for, a status line edited while the game runs shows STALE until the next launch or Start new day.

## Project Structure

### Documentation (this feature)

```text
specs/003-colony-model/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── colony-json.md
│   └── marstown-cli.md      # additions to 002's command
└── tasks.md                 # by /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── MarsTown.Colony/                 # NEW headless library (references MarsTown.Store)
│   ├── Model/                       # Colony, Feature, AgentInfo, Place, MapObject, TrashItem, Warning, ReviewFlag
│   ├── Registry/                    # PlaceTypes, ObjectKinds (stable names)
│   ├── Sources/                     # SpecReader, AgentFileReader, GitReader, IStoreReader, IStoreWriter, StoreReader, StoreWriter
│   ├── ColonyDeriver.cs             # sources -> Colony (pure)
│   ├── ColonyOpener.cs              # open folder: check, sync, derive
│   ├── ColonyJson.cs                # ordered, stable writer
│   ├── Permissions/                 # GameAction, Actor, PermissionTable, ActionService
│   ├── SpecStatusEditor.cs          # the only game path that edits a status line
│   ├── StatusSync.cs                # file -> store copy, review flags
│   └── Tools/ToolDefinitions.cs     # one list, two front ends
└── MarsTown.Cli/                    # existing; Program.cs gains the new subcommands
tests/
└── MarsTown.Colony.Tests/           # NEW
    ├── Harness/                     # ColonyFixture, ScenarioRunner (+ linked 002 harness files)
    ├── Scenarios/                   # *.scenario.json and one test class per story
    └── Unit/                        # parsers, permission table
```

**Structure Decision**: One new library and one new test project. The library stays separate from `MarsTown.Store` so the store does not learn about specs, agents or permissions (002 A5: the store does not enforce permissions), and so features 4 on reference the model without the command. The command project is reused, not duplicated (002's plan says feature 3 adds `act` there).

## Decisions made here (details in research.md)

- **A1**: the opened folder's own files are the authority for spec status and tasks (R1). Proposal to the developer.
- **A2**: status normalization: Draft stays Draft; Planned, In progress and Done count as Planned; raw text is also returned (R2). Proposal.
- **A3**: stage from artifacts present (R3); trash rule (R5); place resolution rule (R6).
- **A4**: refusals and the commander's decision are stored as events using existing 002 kinds, so 002 needs no change (R8).
- **A5**: the actor is claimed, not authenticated, as in 002 A5 (R9).

## Dependencies on feature 002 (owed first)

Tasks that use the store (reader adapter, sync, refusal events, Watney message) need 002's report write path, views (`agents-now`, `spec-status`, `in-worktree`) and `IClock`. Until then those tasks use an in-memory in-memory store double (`IStoreReader` and `IStoreWriter`); the adapter tasks are marked and run after 002's US4, US5 and US7 phases (its T020 to T027).

## Complexity Tracking

No constitution violations. Empty.

## Template v2 asks (appended)

Feature 002's `contracts/template-v2.md` section 9 asks 003 for: reserved agent names, a registrable permission table, a colony-JSON contributor hook, an optional `IActionGate`, hiding destroyed houses and locking the destroyed facility, and the place types `audit-office` and `review-office`. Design: research R14 to R18. Work: tasks T040 to T052, built after T001 to T018 and appended without renumbering. The place registry is now eleven types. New source files: `Registry/ReservedNames.cs`, `Permissions/IActionGate.cs`, `Contributors/IColonyContributor.cs`.
