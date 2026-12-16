# Implementation Plan: Colony Store

**Branch**: not applicable (spec directory `specs/002-colony-store`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/002-colony-store/spec.md`

## Summary

One SQLite database per repository, stored in git's common directory, shared by all worktrees. Agents write fixed, versioned JSON reports through `marstown report` (or by inserting rows directly); the store enforces the template with SQL constraints and triggers, so a direct insert is checked the same way as a tool call. Events are append-only (triggers refuse update and delete). The current picture comes from SQL views (latest event per agent, who is on each feature or worktree, spec status). `marstown query` returns JSON for views, filtered history and "is anyone on this?". A headless library holds all logic; the command is a thin front end. Everything is built Red-Green: scenario-harness tests come first.

## Technical Context

**Language/Version**: C# 14 on .NET 10. See assumption A1.

**Primary Dependencies**: `Microsoft.Data.Sqlite` (bundles SQLite, no server, no network); `System.Text.Json` (in the framework). No other runtime dependencies.

**Storage**: SQLite file `<git-common-dir>/marstown/colony.db`, WAL mode, busy timeout. Local to one clone, git-ignored by construction (it is inside `.git`).

**Testing**: xUnit. A scenario harness (fixture repo made by real `git init` and `git worktree add` in a temp folder, a script of reports and queries, expected JSON) is the main test style. Unit tests cover the validator and the SQL constraints.

**Target Platform**: Windows 10/11 desktop (constitution II). Tests also use only Windows-safe paths.

**Project Type**: Headless library plus a console command (`marstown`), later one front end among others.

**Performance Goals**: reports and queries stay fast on a large store (SC-004 gives no number; no timing test is written); indexes on `(agent)`, `(feature)`, `(worktree)`, `(recorded_at)` are created with the schema.

**Constraints**: No network, no API key, never calls Claude, never commits/merges/pushes (FR-015, FR-016). Report size limit set in A3 (64 KiB). Stored text is data only (FR-014).

**Scale/Scope**: One repository, about 10 agents, tens of thousands of events; one `marstown` command with `report` and `query`.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | The store is the shared data base layer every visual feature reads | Pass |
| II. Windows desktop app in C# | C#/.NET 10 library and console command; no other OS, web or mobile target | Pass |
| III. Red-Green TDD (non-negotiable) | The plan is ordered tests first: each phase below starts with the failing scenario tests, which must be run and seen red for the right reason before any code. See "Red-Green order" | Pass |

Post-design re-check: still pass. No extra projects beyond library, command and test project (three), each justified in Project Structure. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Every task list for this feature MUST put the test task before its code task and a "run, see red for the right reason" step between them. Phases:

1. **Harness first**: fixture-repo builder and script runner, with one failing scenario (US1.1). Red because no store exists.
2. **US1 report stored** tests (US1.1-1.5, including place type and an agent with no definition file), red, then schema and `report` write path, green.
3. **US2 rejection** tests (US2.1-2.5, size limit (A3), store unchanged), red, then validator and constraints, green.
4. **US3 shared store** tests (two real worktrees, third location, outside repo creates nothing), red, then repository locator, green.
5. **US4 "is anyone on this"** tests (on it, finished, never started, expired), red, then views and query, green.
6. **US5 views and history filters** tests, red, then filters and JSON output, green.
7. **US7 spec status** tests (Planned list, later change keeps history, bad status rejected), red, then `spec_status` kind handling and the `spec-status` view with a status filter, green. (Feature 3 owns the sync tool.)
8. **US6 data-not-instructions** test, red (if it passes at once, strengthen it until it can fail), then green.
9. **Cross-cutting tests**: append-only byte-for-byte (SC-005), concurrent writers, direct-insert path enforcing the same constraints (FR-013), unknown newer version read (Edge Cases), no network use. Each red first.
10. **Documentation**: template documentation (`docs/colony-report-template.md`) and `marstown --help` text, checked by a test that every kind and field in the validator appears in the document (SC-006).

## Project Structure

### Documentation (this feature)

```text
specs/002-colony-store/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   ├── report-template-v1.schema.json
│   ├── marstown-cli.md
│   └── sql-contract.md
└── tasks.md             # Not created by /speckit-plan
```

### Source Code (repository root)

```text
MarsTown.sln
src/
├── MarsTown.Store/                # headless library
│   ├── RepositoryLocator.cs       # git common dir, worktree path, branch
│   ├── Schema/                    # embedded schema.sql, migrations
│   ├── ReportValidator.cs         # template v1 rules (mirrors SQL checks)
│   ├── ColonyStore.cs             # Report(json), Query(...)
│   ├── Queries/                   # filters, on-this, views
│   └── Results/                   # JSON result types
└── MarsTown.Cli/                  # `marstown` command (report, query)
    └── Program.cs
tests/
└── MarsTown.Store.Tests/
    ├── Harness/                   # FixtureRepo, ScenarioScript
    ├── Scenarios/                 # US1..US7 acceptance tests
    └── Constraints/               # direct-insert, append-only, concurrency
docs/
└── colony-report-template.md      # human template documentation (FR-004)
```

**Structure Decision**: Three projects. The library keeps the store headless (FR-018, vision); the command is a separate front end so later MCP and UI front ends reuse the library; tests are separate. Feature 3 adds `act` to the same command project.

## Assumptions (decided in planning, with the spec's open points)

- **A1**: .NET 10 (the installed SDK, and what tools/check.ps1 expects), `Microsoft.Data.Sqlite`. The spec leaves the database technology to the plan. Recommendation: accept.
- **A2**: DECIDED in the spec: expiry is 30 minutes, one setting for all agents (the same rule as feature 5). Stored in a `settings` table row `expiry_minutes`; there is no per-query override. Boundary: a report is on at an age of 29 minutes 59 seconds and expired at exactly 30 minutes (age >= expiry is expired), so the 002 and 005 boundaries agree. The expiry comparison is made against an injected clock (`IClock`, tests set it); direct SQL readers get the same rule from the views using the database's current time.
- **A3**: Report size limit 64 KiB of JSON text, set here as an implementation detail (the spec only says there is a size limit). Recommendation: accept.
- **A4**: Report kinds in template v1: `started`, `progress`, `done`, `question`, `bug_found`, `decision`, `narration` (Watney's lines, per the DECIDED assumption), `spec_status` (FR-020). `bug_found` and `question` are plain kinds with only the common fields; feature 9 will define alien detail fields in a template v2. New kinds need a new template version.
- **A5**: Actors: `commander`, `watney`, `agent` (FR-019). The store records the actor claimed in the report and does not enforce permissions (feature 3 owns the permission table).
- **A6**: Worktree path and branch are NOT trusted from the report body; the tool fills them from the caller's current directory. A direct insert must supply them as columns. The spec's "which worktree" is therefore the real one.
- **A7**: Time is recorded by the store in UTC (ISO 8601, millisecond precision) at insert, never from the report; ordering is by `id` (autoincrement), which breaks ties.
- **A8**: "Done" ends presence for a feature: an agent is "on" a feature when its latest event for that feature is not `done` and is within expiry. A `question` or `bug_found` event counts as still on it.
- **A9**: The database lives at `<git-common-dir>/marstown/colony.db`; created on first report, never on query-only runs (a query with no database returns empty results, not an error).
- **A10**: Spec status (`spec_status` kind) is stored as an event; the "current status per spec" is a view over the latest such event per feature. The sync tool is feature 3's.
- **A12**: Review decisions (docs/Spec_Review_Picard.md items 10, 11, 22): the store accepts a report from an agent with no definition file (it reads no agent files); a report may name its place type in the optional `place_type` field (FR-021), kept and returned but not checked here; the 30-minute expiry boundary is A2.
- **A11**: Output is always a single JSON document on stdout; exit code 0 for stored/answered, 1 for rejected, 2 for tool errors (no repo, locked database).

## Spec changes needed

Applied by the analysis: spec FR-021 and US1 sc.4-5 (place type, agent with no definition file) and the size limit in Edge Cases. Suggested small clarification (not blocking): spec Key Entities could name the actor values (A5).

## Complexity Tracking

No constitution violations. Empty.
