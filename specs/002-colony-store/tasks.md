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

## Phase 11: Convergence (Hodor, round 2)

- [x] T036a Document in `data-model.md` and `contracts/sql-contract.md` the view `v_latest_per_agent_worktree`, the presence kinds behind `v_latest_per_agent_feature`, and the id and order checks of the insert triggers per plan: data model (unrequested)
- [x] T036b Make `quickstart.md` step 3 work from Windows PowerShell 5.1 (pipe the report on standard input) per SC-006 (partial)

## Phase 12: Template v2 (after T036)

**Source**: [contracts/template-v2.md](contracts/template-v2.md) is the one consolidated v2 asked for by features 004, 006, 007, 008, 009, 010, 011 and 014. Do not start before T036 is done. Red-Green is binding: each test task, then a "run, see red" task, then the code task. All v2 tests live in `tests/MarsTown.Store.Tests/Scenarios/TemplateV2/` (validator, by report) and `tests/MarsTown.Store.Tests/Constraints/TemplateV2/` (direct insert). The feature tasks of 006, 009 and 014 that were going to build their own v2 pieces now depend on this block instead.

- [x] T037 [P] Write failing tests for version plumbing (contract section 2): version 2 accepted beside 1; every v1 report and row from the earlier scenarios still stored byte-for-byte as before; a v2-only kind in a version 1 report is rejected with a message naming version 2; version 3 rejected naming the accepted versions 1 and 2; an older reader skips a version 2 row and lists it under `skipped`; unknown top-level field still rejected.
- [x] T038 Run T037; confirm red for the right reason (assertions about version handling, not missing members).
- [x] T039 Implement the `template_versions` row 2, per-version kind sets and the version-gated rule hook in `ReportValidator.cs` and the schema triggers (a migration for an existing database); T037 green.
- [x] T040 [P] Write failing tests, validator and direct insert, for the v2 detail of existing kinds: `bug_found` (`count`, `bugs`, ids unique, count equals length, negative or fractional count, over-long text, v1 `bug_found` with no detail still stored), `question` with and without `detail.request`, `narration` with `detail.replaces_event_id` (existing earlier event stored; unknown id, own id, later id, zero and non-integer rejected; absent stored) (contract 4.1, 4.4, 4.9).
- [x] T041 Run T040; confirm red.
- [x] T042 Implement those rules in the validator and as BEFORE INSERT triggers; T040 green.
- [x] T043 [P] Write failing tests for the conversation kinds (contract 4.5 to 4.7): `answer` (needs `question_id` of a desk question, not a typed request; a second answer aborts "already handled"), `decision_request` (`subject_kind` and `subject` required), `decision_acted` (needs an actionable `decision` of shape 2; second one aborts "already handled"), and the `decision` shape 2 rules (choice values; `request_id` required for approve, reject, defer; `subject` required for `back_to_draft`; first approve or reject wins; defer never blocks and does not close a request; a later approve after a defer is stored). Include two writers racing for the same question and the same request (one stored, one "already handled").
- [x] T044 Run T043; confirm red.
- [x] T045 Implement the three kinds, the shape 2 checks and the first-wins triggers; T043 green.
- [x] T046 [P] Write failing tests for the other `decision` shapes (contract 4.10): the discriminator order (`refused`, `choice`, `type`, `approval`, `state`); required keys of each shape (refusal: `action`, `actor`, `reason`; Carol: `type` values and their keys; approval: `download_id`; state: `state`, `subject`, `agent` for a house, `action`, `result`); a `decision` with none of the keys still stored; a body that mixes two shapes is read as the first one in order.
- [x] T047 Run T046; confirm red.
- [x] T048 Implement the shape checks in the validator and triggers; T046 green.
- [x] T049 [P] Write failing tests for `test_result`, `alien_closed`, `suggestion`, `finding` and `resolved` (contract 4.2, 4.3, 4.8): valid reports stored; each missing or malformed required key rejected naming the key; `unreadable` with non-empty `results` rejected; `bug` only with `red`; `reason` other than `lost` rejected; `resolved` naming no open item stored.
- [x] T050 Run T049; confirm red.
- [x] T051 Implement the five kinds in the validator and triggers; T049 green.
- [x] T052 [P] Write failing view and query tests (contract section 7): `v_open_questions` (answered question gone; typed request never listed), `v_pending_decisions` (deferred flag), `v_decisions`, `v_pending_actions`, `v_subject_state` (build, destroy, build again: the latest wins, files untouched, history keeps all three); the presence views skip `answer`, `decision_acted`, `test_result`, `alien_closed`, `resolved` and count `suggestion`, `finding`, `decision_request`; `--view` names and `--kind` history filter; output JSON shape and `skipped`.
- [x] T053 Run T052; confirm red.
- [x] T054 Implement the views in `Schema/schema.sql`, the presence view changes, `--view` additions and `--kind` in `Queries/` and `Program.cs`; T052 green.
- [x] T055 Write a failing table-driven test that the C# validator and the SQL triggers agree on every case of T037, T040, T043, T046 and T049 (accept or reject, same field named); run red if any case disagrees, then fix.
- [x] T056 Write the failing documentation test (SC-006): every v2 kind, shape key, convention (contract 4.11) and view appears in `docs/colony-report-template.md`, in `marstown --help` and in `marstown query --help`; run red, then update the document and the help text; green. Also extend `contracts/report-template-v1.schema.json` into a version 2 schema file (`report-template-v2.schema.json`) that the validator test loads, so the JSON contract and the code cannot drift.
- [x] T057 Run `pwsh tools/check.ps1 -Only MarsTown.Store.Tests`, the quickstart steps and `node tools/check-md-links.mjs specs`; map every rule of `contracts/template-v2.md` to a named test (the way T036 maps the FRs).
  - Section 1 (fixed rules, two enforcers agree): `VersionTests.An_unknown_kind_names_every_kind_and_an_unknown_field_is_still_rejected_in_version_2`, `AgreementTests` (193 cases), US6 tests (data only), `AppendOnlyTests`.
  - Section 2 (versions): `VersionTests` (1 and 2 accepted, v2-only kind in version 1, version 3, skipped newer rows), `MigrationTests` (schema 1 store migrated on write and on read, rows byte-for-byte).
  - Section 3 (kinds): `VersionTests.A_v2_only_kind_in_a_version_1_report_is_rejected_naming_version_2`.
  - 4.1, 4.4, 4.9: `DetailOfVersion1KindsTests`, `DetailOfVersion1KindsInsertTests` (narration earlier event: `A_narration_must_replace_an_earlier_event`).
  - 4.2, 4.3, 4.8: `RecordKindTests`, `RecordKindInsertTests`.
  - 4.5 to 4.7 and shape 2, first wins and races: `ConversationTests`, `ConversationInsertTests`.
  - 4.10 shapes 1, 3, 4, 5 and the discriminator order: `DecisionShapeTests`, `DecisionShapeInsertTests`.
  - 4.11 conventions, section 5 names, section 7 query surface: `DocumentationV2Tests`; JSON contract: `DocumentationV2Tests.The_json_schema_names_the_same_versions_actors_fields_and_kinds_as_the_code` and `Each_detail_key_the_schema_requires_is_required_by_the_validator`.
  - Section 7 views and presence: `ViewTests`. Section 6: no store change (no `walk_seconds` row is inserted). Sections 8 and 9: no store work (9 is owed by 003).

Dependencies: T037 to T039 first; T040 to T054 may follow in any order after them (T054 needs T045 and T051); T055 to T057 last. Features 006, 009, 011 and 014 may run their store-dependent tasks after T054.
