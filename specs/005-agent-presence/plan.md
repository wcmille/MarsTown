# Implementation Plan: Agent Presence

**Branch**: not applicable (spec directory `specs/005-agent-presence`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/005-agent-presence/spec.md`

## Summary

A headless presence calculator turns the store's reports (002), the agent definitions and place registry (003) and an injected clock into one presence row per agent per worktree: place, state, since when, live or expired. Rules: a live report puts the agent at the place it names (checked against the agent's `Workplace:` types); after the expiry time the agent walks home for a fixed walking time, then sleeps; Picard is always in the colony center; an open question shows "waiting for a decision". The same library answers "is anyone on this feature or worktree?", produces ticker lines by comparing two snapshots, and holds the single animation table (state to placeholder animation). The only UI part is the placeholder drawing of each animation, in the 004 UI project, which waits for an approved mockup. Nothing is stored by this feature: presence is derived at read time (FR-012).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (net10.0).

**Primary Dependencies**: `MarsTown.Store` (002, `IClock`, `ColonyStore` queries). Feature 003 types for agent definitions and the place registry (see "Interfaces with 003 and 004"). MonoGame.Framework.DesktopGL 3.8.6.1 (approved, in the local cache) only through the 004 UI project, for the placeholder drawing. No new packages.

**Storage**: none of its own. Reads the 002 database through `ColonyStore`. The only setting it adds is an optional `walk_seconds` row read from the existing `settings` table (default 10 when absent; no schema change). See research R4.

**Testing**: xUnit, the 002 scenario harness (fixture repo, `TestClock`, JSON compare) is the main style; pure unit tests for the state rules and the animation table; golden images for the placeholders through 004's render-to-PNG test hook.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: headless library `MarsTown.Presence`, plus placeholder drawing code inside the 004 UI project.

**Performance Goals**: none beyond a refresh without delay. Only events newer than expiry plus walking time are read for the picture (R3).

**Constraints**: read-only; never commits, merges, pushes or marks Planned (FR-015); report text is data (FR-011); no private state (FR-012); the clock is injected (FR-013).

**Scale/Scope**: about 10 agents, a few worktrees each.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows who is working where, the first thing the map is for | Pass |
| II. Windows desktop app in C# | C# library, MonoGame placeholder drawing | Pass |
| III. Red-Green TDD (non-negotiable) | Every task pair is test, see red for the right reason, then code (see "Red-Green order") | Pass |
| IV. Markdown is definitive | The `Workplace:` line format and settings are documented in `docs/` Markdown (task T006) | Pass |

Post-design re-check: still pass. One new library project, no new test project (R6). Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Each phase starts with failing tests, run and seen red for the right reason (a missing member is not a reason; stub the type first so the test fails on behavior), then code.

1. **Workplace line and agent file reading** tests, red, then parser (with 003's types if present).
2. **US1 arrive at work** scenarios (US1.1 to 1.6 incl. Wright's two types, waiting for a decision), red, then the state and place rules.
3. **US2 expiry** scenarios at T+E-1s, T+E, T+E+walk, re-report, red, then expiry and walking.
4. **US3 resting states and Picard**, red, then rule.
5. **US4 "is anyone on this"**, red, then the answer query.
6. **US5 bad reports, worktrees apart, text is data**, red (strengthen the data-not-instructions test until it can fail), then green.
7. **FR-014 ticker lines** (snapshot diff), red, then green.
8. **US6 animation table** (every state has an entry; a test that fails naming a state with none), red, then table.
9. **Placeholder drawing and golden images** (waits for approved mockup).

## Project Structure

### Documentation (this feature)

```text
specs/005-agent-presence/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── presence-library.md
│   └── workplace-line.md
└── tasks.md             # Not created by /speckit-plan
```

### Source Code (repository root)

```text
src/
└── MarsTown.Presence/            # new headless library (refs MarsTown.Store)
    ├── PresenceCalculator.cs     # rules: place, state, expiry, walking
    ├── PresenceSettings.cs       # expiry minutes, walk seconds
    ├── WorkplaceLine.cs          # `Workplace:` parser
    ├── PresenceAnswer.cs         # "is anyone on this?"
    ├── TickerLines.cs            # snapshot diff -> arrival/departure/expiry lines
    └── AnimationTable.cs         # AgentState -> AnimationId
tests/MarsTown.Store.Tests/
    └── Scenarios/Presence/       # US1..US6 scenarios and unit tests (R6)
(004 UI project)/Presence/        # placeholder drawing per animation (waits for mockup)
docs/
└── (the Workplace: line format, in the agent documentation)
```

**Structure Decision**: one library so presence stays headless (usable by the CLI, tests and UI). Tests join the existing test project because the harness lives there (proposal P6).

## Interfaces with 003 and 004

- 003 supplies agent definitions (name, house, workplace types) and the place registry (which place types exist on the map and the identity of a place for a feature). 003 is not built yet: Phase 1 first checks whether 003's types exist and uses them; if not, it defines two small interfaces in `MarsTown.Presence` (`IAgentDirectory`, `IPlaceDirectory`, in [contracts/presence-library.md](contracts/presence-library.md)) that 003 then implements. Tests use fakes either way.
- 003's colony JSON `agents[].place` is 003's own rule; this calculator adds `agents[].presence` through 003's contributor hook (research P5, changed in the reconciliation). Types: `IAgentDirectory` and `IPlaceDirectory` are thin adapters over 003's agent info and place registry (`PlaceTypes`); place type names are the hyphenated registry names.
- 004 supplies roof cutaway drawing, the ticker and the PNG render hook; presence only sets `inside_building` and the state.
- The agent files in `.claude/agents/` have no `Workplace:` lines yet; adding them is a task (outside this folder at build time).

## Assumptions (decided in planning)

- **A1**: Expiry rule matches 002: age >= expiry is expired.
- **A2**: Report kinds map to states in [data-model.md](data-model.md); `done` starts the walk home at once.
- **A3**: Other proposals are in [research.md](research.md) (P1 to P6), each with a recommendation; the plan follows the recommendation.
