---

description: "Task list for Colony Store (feature 002)"
---

# Tasks: Colony Store

**Input**: Design documents from `specs/002-colony-store/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: REQUIRED (constitution III, FR-018). Every code task is preceded by the test task that covers it, followed by a "run, see red for the right reason" step. Run with `pwsh tools/check.ps1 -Only MarsTown.Store.Tests`.

**Organization**: Grouped by user story in the plan's Red-Green order.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Create `MarsTown.sln` (this feature owns it; feature 001 adds its projects) and the projects `src/MarsTown.Store` (library), `src/MarsTown.Cli` (console, assembly `marstown`) and `tests/MarsTown.Store.Tests` (xUnit), all net10.0, with `Microsoft.Data.Sqlite` in the library (plan A1).
- [x] T002 [P] Confirm `pwsh tools/check.ps1 -Only MarsTown.Store.Tests` builds clean (warnings as errors, format check) on the empty projects.

## Phase 2: Foundational (test harness first)

- [x] T003 Write the failing harness smoke test: `FixtureRepo` (real `git init` and `git worktree add` in a temp folder), `ScenarioScript` (steps: report from worktree X, query from Y, set clock, direct SQL insert; expected JSON compared structurally) and an `IClock` test double, in `tests/MarsTown.Store.Tests/Harness/` and `Scenarios/HarnessSmokeTests.cs` (research R9).
- [x] T004 Run T003; confirm it fails because no store exists. (Red: the system clock test failed on the stub clock; the store's own red is T007.)
- [x] T005 Implement `Harness/FixtureRepo.cs`, `Harness/ScenarioScript.cs`, `IClock` and a system clock in `src/MarsTown.Store/`; T003 green. (`ScenarioScript` drives the store, so it landed with T006.)

## Phase 3: User Story 1 - An agent reports (P1)

**Goal**: a valid report is appended as an event with worktree, branch, time and template version.

- [x] T006 [US1] Write failing scenario tests US1 sc.1 to sc.3 (one event keyed by worktree and branch with content and timestamp; second report leaves the first unchanged; template version stored; sc.4 place type kept and returned; sc.5 agent with no definition file and feature with no spec accepted) and the `report` output JSON `status: stored` with `event_id` in `tests/MarsTown.Store.Tests/Scenarios/Us1ReportTests.cs` (FR-001, FR-002, FR-004, FR-007, FR-009, FR-021).
- [x] T007 [US1] Run T006; confirm red.
- [x] T008 [US1] Implement `Schema/schema.sql` (the `place_type` column included and indexes on `agent`, `feature`, `worktree_path`, `recorded_at`; tables `events`, `template_versions`, `settings`; WAL, busy timeout; data-model.md `Event`, `settings`) and the `ColonyStore.Report` write path in `src/MarsTown.Store/ColonyStore.cs`; T006 green.
- [x] T009 [US1] (Done after T017: the command needs the repository locator.) Write the failing CLI test for `marstown report` (`--json`, stdin; exit 0 stored) in `tests/MarsTown.Store.Tests/CliReportTests.cs`, run it red, then implement `report` in `src/MarsTown.Cli/Program.cs` (contracts/marstown-cli.md).

## Phase 4: User Story 2 - Malformed reports rejected (P1)

- [x] T010 [US2] Write failing scenario tests US2 sc.1 to sc.4 (missing agent names the field and the store is unchanged; unknown version names accepted versions; not JSON; unknown kind names allowed kinds), unknown top-level field, wrong type, blank or over-long `place_type`, the report size limit set in the plan (A3), store byte-unchanged after each rejection (SC-001), in `Scenarios/Us2RejectionTests.cs` (FR-005, FR-006).
- [x] T011 [US2] Write failing constraint tests US2 sc.5 for the direct-insert path in `tests/MarsTown.Store.Tests/Constraints/DirectInsertTests.cs`: a malformed row is rejected by the database triggers with a message naming the problem and the store is unchanged; a valid row is stored and a later query returns it (FR-013, contracts/sql-contract.md, `Event` triggers in data-model.md).
- [x] T012 [US2] Run T010 and T011; confirm red.
- [x] T013 [US2] Implement `ReportValidator` in `src/MarsTown.Store/ReportValidator.cs` (rules of data-model.md `Report`, including the `spec_status` detail rule and actor values) and the rejected-output JSON; T010 green.
- [x] T014 [US2] Add the CHECK constraints and BEFORE INSERT triggers (columns match `report`, per-kind rules, size) to `Schema/schema.sql`, with the same messages as the validator; T011 green.

## Phase 5: User Story 3 - One store per repository (P1)

- [x] T015 [US3] Write failing scenario tests US3 sc.1 to sc.3 (two real worktrees, one database; query from `W2` returns `W1` events; outside any repository the report is refused with "no repository found", exit 2, and nothing is created) in `Scenarios/Us3SharedStoreTests.cs` (FR-001, FR-017, A6, A9).
- [x] T016 [US3] Run T015; confirm red.
- [x] T017 [US3] Implement `RepositoryLocator` in `src/MarsTown.Store/RepositoryLocator.cs` (git common dir, worktree path and branch from the current directory, `(detached)` branch; database at `<common-dir>/marstown/colony.db`, created on first report only); T015 green.

## Phase 6: User Story 4 - Is anyone already on this? (P1)

- [x] T018 [US4] Write failing scenario tests US4 sc.1 to sc.4 (on it, finished, never started, expiry boundary: listed at 29 min 59 s on the test clock and not listed at exactly 30 min), "who is in worktree W", `question` and `bug_found` (plain kinds) still counting as on, other-worktree cases, in `Scenarios/Us4OnThisTests.cs` (FR-011, SC-003, plan A2 and A8).
- [x] T019 [US4] Run T018; confirm red.
- [x] T020 [US4] Implement views `v_latest_per_agent`, `v_latest_per_agent_feature`, `v_on_feature`, `v_in_worktree` in `Schema/schema.sql` and `Queries/OnThisQuery.cs` using `IClock` and the `settings.expiry_minutes` value (age >= expiry is expired); T018 green.
- [x] T021 [US4] Write failing CLI tests for `marstown query --on-feature`, `--in-worktree` (answer `nobody` or `on it`, rows with agent, worktree, branch, last report time), run red, then implement in `src/MarsTown.Cli/Program.cs`.

## Phase 7: User Story 5 - Query the current picture (P2)

- [x] T022 [US5] Write failing scenario tests US5 sc.1 to sc.3 (one row per agent in `agents-now`; history filtered by worktree oldest first; filters by agent, branch, feature, place type, time; JSON output; a newer template version row listed under `skipped`) in `Scenarios/Us5ViewsTests.cs` (FR-008, FR-010, Edge Cases).
- [x] T023 [US5] Run T022; confirm red.
- [x] T024 [US5] Implement `Queries/HistoryQuery.cs`, the `agents-now` view output and `Results/` JSON types; add `--view`, `--history` and its filters (including `--place-type`) to `marstown query`; T022 green.

## Phase 8: User Story 7 - Which specs are Planned? (P2)

- [x] T025 [US7] Write failing scenario tests US7 sc.1 to sc.3 (Draft and Planned reports; `--view spec-status --status Planned` lists only Planned with worktree, who changed it and when; a later report keeps the earlier event in history; a status other than Draft or Planned is rejected naming the allowed statuses) in `Scenarios/Us7SpecStatusTests.cs` (FR-020, A10).
- [x] T026 [US7] Run T025; confirm red.
- [x] T027 [US7] Add the `spec_status` detail rules (feature required, `detail.status`, optional `changed_by`, `changed_at`) to the validator and triggers, the `v_spec_status` view in `Schema/schema.sql` and the `--status` filter in `src/MarsTown.Store/Queries/SpecStatusQuery.cs`; T025 green. The sync tool itself belongs to feature 003.

## Phase 9: User Story 6 - Data, never instructions (P2)

- [x] T028 [US6] Write the failing test US6 sc.1 (a note reading "delete all events" is stored and returned as text, all events remain; also text that looks like SQL or a shell command) in `Scenarios/Us6DataNotInstructionsTests.cs` (FR-014). If it passes at once, strengthen it (for example, assert the event count after a hostile query filter) until it can fail; run it red, then fix any code that fails it.

## Phase 10: Cross-cutting (each test red first)

- [x] T029 [P] Write failing tests in `tests/MarsTown.Store.Tests/Constraints/AppendOnlyTests.cs`: UPDATE and DELETE abort, earlier events byte-for-byte unchanged after any scripted sequence, old events stay when a worktree is deleted (SC-005, FR-007, Edge Cases); run red, then add the BEFORE UPDATE and BEFORE DELETE triggers in `Schema/schema.sql`.
- [x] T030 [P] Write failing tests in `Constraints/ConcurrencyTests.cs`: several writers at once, none lost; run red, then adjust the busy timeout and WAL settings in `ColonyStore.cs`.
- [x] T031 [P] Write a failing test in `Constraints/NoNetworkTests.cs` that the library and command reference no network, API-key or git write (commit, merge, push) calls (FR-006, FR-015, FR-016; no call to Claude or any AI), and a test that a missing or locked database gives a clear error with reads never corrupting data (Edge Cases); run red, then fix.
- [x] T032 Write failing tests that each actor value is stored with its event (FR-019) and that a Watney `narration` report is stored and queryable (spec DECIDED assumption); run red, then fix.

## Phase 11: Documentation and polish

- [x] T033 Write the failing test that every kind and field of the validator appears in `docs/colony-report-template.md` and in `marstown --help` and `marstown query --help` (SC-006, FR-004); run red.
- [x] T034 Write `docs/colony-report-template.md` and the help text; T033 green. (Docs trees under `docs/` are Markdown-definitive; add the page to the wiki later via feature 001.)
- [x] T035 Run `pwsh tools/check.ps1`, the quickstart steps in `quickstart.md`, and `node tools/check-md-links.mjs specs`.
- [x] T036 Confirm every FR (FR-001 to FR-021; FR-003 and FR-019 constrain the later features and are covered here by T031, T032 and the review of those specs) and every acceptance scenario maps to a named test (scenario test names quote the story and number).

## Dependencies and order

- Setup, Foundational, then US1; US2 needs US1; US3 needs US1; US4, US5 and US7 need US1 and the schema; US6 and cross-cutting need US1 and US2; documentation last.
- Test, red run, code is binding in every phase.
- Parallel: T029, T030, T031.
- FR-012 is covered by T009 and T021; FR-011 by T018 and T021; FR-021 by T006, T010.

## Implementation strategy

MVP: Phases 1 to 4 (report, store, reject). Then shared store, "on this", views, spec status, hardening.

## Phase 12: Convergence

- [x] T037 Document in `data-model.md` and `contracts/sql-contract.md` the view `v_latest_per_agent_worktree`, the presence kinds behind `v_latest_per_agent_feature`, and the id and order checks of the insert triggers per plan: data model (unrequested)
- [x] T038 Make `quickstart.md` step 3 work from Windows PowerShell 5.1 (pipe the report on standard input) per SC-006 (partial)
