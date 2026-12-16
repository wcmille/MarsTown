# Implementation Plan: Watney Acts

**Branch**: not applicable (spec directory `specs/007-watney-acts`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/007-watney-acts/spec.md`

## Summary

Feature 3 gives the model the `marstown act` mechanism, the actors and the permission table; feature 2 gives the store and the report template. This feature adds the rules that make Claude's play as Watney safe and visible, all headless and all scenario-tested:

1. Two new `act` actions: `report` (an actor-checked report, so Watney cannot report as Hodor, and Watney's narration lines are written through the same template) and `code-change` (an edit made through the game, refused unless a path is allowed and a failing test was recorded first).
2. Scenario tests that prove the existing refusals hold for Watney (Mark Planned, Start new day, approve a merge, demolish a house, status-line edit), that stored text is data only, that the game never commits, merges, pushes or launches Claude, and that the ticker shows Watney's line in place of the template.

No new store table, no new report kind, no new project. Everything is built Red-Green on the scenario harness from feature 3.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`).

**Primary Dependencies**: none new. Uses `MarsTown.Store` (002), `MarsTown.Colony` (003) and `System.Text.Json`.

**Storage**: the colony store of feature 2. No schema change: a test-first record is a `progress` event with a `detail.red` object, a refusal is recorded by feature 3's refusal recorder, a Watney line is a `narration` event with optional `detail.replaces_event_id` (all allowed by template v1; see data-model.md).

**Testing**: xUnit and the scenario harness (fixture repo, event script, expected JSON). The fixture gains a minimal solution file so "a solution to run tests against" exists or not per scenario.

**Target Platform**: Windows 10/11 (constitution II). Path rules are case-insensitive and treat `/` and `\` alike.

**Project Type**: headless library code in the model project plus two handlers in the existing `act` registry.

**Performance Goals**: none; a code change is one file write and two store calls.

**Constraints**: no network, no API key, never calls or launches Claude (FR-010, FR-011); never commits, merges or pushes (FR-009); stored text is data only (FR-014); American spelling.

**Scale/Scope**: one actor per call; one file per code change.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | The feature is the rule layer that lets Claude play the game and shows who did what | Pass |
| II. Windows desktop app in C# | C#/.NET 10 only; no other OS, web or mobile target | Pass |
| III. Red-Green TDD (non-negotiable) | Every task is a test, a run showing red for the right reason, then code (see "Red-Green order"); tests that could pass at once are strengthened until a deliberate break fails them | Pass |
| IV. Markdown is definitive | The only doc change is the `act` help text; no `docs/` tree page is changed by this feature | Pass |

Post-design re-check: still pass. No new project; Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Each phase starts with the failing scenario tests, runs them and confirms they fail for the right reason (an assertion about behavior, never a missing member), then writes the code. To keep that true, a stub with the final signature and a throwing body is added in the test task of a phase when the tests cannot compile without it, and the failure to confirm is then the behavior, not the stub.

1. **Prerequisites**: confirm the interfaces from features 2 to 6 and 8 that this plan relies on (see "Interfaces relied on"). Nothing is built here.
2. **US1 read the colony**: who-is-on scenarios (003 and 004 data, Hodor in W1), nobody on 004, injected text returned as data only.
3. **US2 code change under test-first**: path policy, test-first gate (report, plus the game's test run when present), no-solution refusal, no commit or push.
4. **US3 refusals**: every developer-only action as Watney and as the commander, the status-line edit, repeated attempts, refusal text read back.
5. **US4 Watney speaks**: narration through `act report`, the ticker, malformed line.
6. **US5 actor on every event**: actor attribution guard.
7. **Cross-cutting**: no Claude launch or key, `act --help`, no commit, merge or push over a whole scripted session (SC-003, SC-004).

## Interfaces relied on (owned by other features)

Features 3, 4, 5, 6 and 8 are Draft and have no plan yet, so these are assumptions. Hodor checks each in task T001 and adapts the names; the behavior is what this feature needs.

| From | Needed | Used for |
|---|---|---|
| 002 | `ColonyStore.Report`, `Query` (on-feature, history), `IClock`, report kinds `progress`, `decision`, `narration`, actors `commander`, `watney`, `agent` | all event writes and reads |
| 003 | the `act` handler registry, `PermissionTable` (`Decide(actor, action, target)`), refusal recorder (event: actor, action, target, reason), the scenario harness | refusals and the two new actions |
| 003 | `marstown query colony` JSON | expected colony in scenarios |
| 004 | ticker lines built from the event history (004 `Ticker`, not a colony JSON section), each with the source, and Watney's narration (`detail.replaces_event_id`) replacing the template line | US4 and US5 expectations |
| 005 | agents reporting through the explicit tool | Hodor on a feature in US1 |
| 006 | Mark Planned and approve-merge as `act` actions | the refusals in US3 (the table refuses them whether or not 006 is built) |
| 008 | game's own test results per test (red, green, unreadable) | FR-017 check; until built, a "no result" implementation is used |

## Project Structure

### Documentation (this feature)

```text
specs/007-watney-acts/
├── plan.md              # This file
├── research.md          # Phase 0 output (with proposals)
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/
│   └── act-actions.md   # Phase 1 output
└── tasks.md             # speckit-tasks output
```

### Source Code (repository root)

```text
src/
└── MarsTown.Colony/                      # created by feature 3
    └── Watney/
        ├── CodePathPolicy.cs            # allowed-path decision for a code change
        ├── TestFirstGate.cs             # red evidence from reports, game run wins
        ├── IGameTestResults.cs          # per-test result source (feature 8 implements)
        ├── CodeChangeAction.cs          # `act code-change`
        ├── ActorAttribution.cs          # actor and agent name must agree
        └── ReportAction.cs              # `act report`
tests/
└── MarsTown.Colony.Tests/
    ├── Harness/                         # adds FixtureRepo.WithSolution(), ScriptedGameTests
    ├── Watney/                          # unit tests: CodePathPolicy, ActorAttribution, act report CLI
    └── Scenarios/Watney/
        ├── Us1ReadColonyTests.cs
        ├── Us2CodeChangeTests.cs
        ├── Us3RefusalTests.cs
        ├── Us4WatneyLinesTests.cs
        ├── Us5ActorTests.cs
        └── NoGitNoClaudeTests.cs
```

**Structure Decision**: no new project; the code sits in a `Watney` folder of the model project because the permission table and `act` registry live there (003). The tests sit in the model test project beside the other scenarios.

## Assumptions (decided in planning)

- **A1**: A code change is a whole-file replacement of one file: `{actor, path, content, test, behavior}` (research R3). Content limit 256 KiB. The game writes the file and leaves it uncommitted.
- **A2**: "Project files" in FR-016 means `*.sln`, `*.csproj`, `*.props` and `*.targets` files, anywhere under the worktree except the four forbidden trees (research R2). Recommendation: accept.
- **A3**: A test-first record is a `progress` event by the same actor, in the same worktree, whose `detail.red` has non-blank `test`, `behavior` and `reason`. It must have a lower event id than the change and the same `behavior`. One record may justify several changes for that behavior (research R4).
- **A4**: "Failing for the right reason" is the agent's claim in `detail.red.reason`; this feature checks only that a reason is present. The game's own test run at Start new day (feature 8) is the check. Until feature 8 exists the result source returns "no result" and only the report is used (FR-017).
- **A5**: When the game's run has a result for the named test and it is green, the change is refused ("the game's own test run shows the test passing"), whatever the report says. A red or unreadable result, or no result, does not refuse.
- **A6**: A refusal event is the one feature 3 defines for developer-only actions. This feature uses the same recorder for refused code changes and refused report attribution, with action `code-change` or `report`.
- **A7**: Actor to agent-name rule: actor `watney` must use agent `Watney`; actor `agent` must not use a reserved name (`Watney`, `StatusSync`, `Commander`, `MarsTown`); actor `commander` must use agent `Commander` or `MarsTown`; actor `watney` may also use `StatusSync`. Names compare case-insensitively (reserved names: [002 template-v2.md](../002-colony-store/contracts/template-v2.md) section 5).
- **A8**: Claude is never launched: there is no `launch` action, and an unknown action returns a JSON error and is not a refusal event. A test scans `src/` for the strings `ANTHROPIC_API_KEY` and a process start of `claude`.
- **A9**: Output follows 002 and 003: one JSON document on stdout; exit 0 accepted, 1 refused or rejected, 2 tool error.

## Complexity Tracking

No constitution violations. Empty.
