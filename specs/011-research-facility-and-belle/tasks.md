---

description: "Task list for Research Facility, Houses and Belle (feature 011)"
---

# Tasks: Research Facility, Houses and Belle

**Input**: Design documents from `specs/011-research-facility-and-belle/` (plan.md, spec.md, research.md, data-model.md, contracts/actions.md, quickstart.md)

**Tests**: REQUIRED (constitution III). Every code task is preceded by the test task that covers it, followed by a "run, see red for the right reason" task. Red for the right reason means the assertion fails on missing behavior, not on a missing type or a build error: first add the smallest empty stub (a class or method that throws `NotImplementedException` or returns nothing) so the tests compile, then run. Run with `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Houses.Tests`. Commits carry `Red:` lines.

**Rules**: net10.0, xunit, locally cached packages only (no downloads). American spelling. No commits, merges or pushes by the game's code. Tasks marked BLOCKED wait for the stated approval or feature.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Create `src/MarsTown.Houses/MarsTown.Houses.csproj` (net10.0, reference `src/MarsTown.Store`) and `tests/MarsTown.Houses.Tests/MarsTown.Houses.Tests.csproj` (xunit, same package versions as `tests/MarsTown.Store.Tests`, references Houses and Store); add both to `MarsTown.sln`; build with no warnings.
- [ ] T002 Pin the interfaces assumed in research.md R9 against what features 3 to 6 actually built: the `act` handler registration point, the permission table and refusal path, the place registry, the colony model's agent current place (for `IAgentActivity`), the scenario harness location (reference or link its files into the test project instead of copying), the `Workplace:` line format from feature 5, and the colony center beacon mechanism. Record the real names in research.md under a new "Resolved interfaces" heading. If a piece does not exist yet, define the smallest interface in `src/MarsTown.Houses/` and note it. Stop and report if feature 3's `act` is absent: handler tasks (T020, T024, T029, T032) then wait; if feature 6's beacon mechanism is absent, only the beacon part of T032 and T041 waits.

---

## Phase 2: Foundational (blocks all stories)

### Name rules

- [ ] T003 [P] Write tests in `tests/MarsTown.Houses.Tests/Units/AgentNamesTests.cs` for FR-002 and research.md R3: empty, blank, over 64 characters, characters outside letters, digits, hyphen and underscore, Windows device names (`CON`, `COM1`, `lpt9`), trimming, valid names; case-insensitive "in use" against a given set of existing names including `Watney`; `Belle` flagged as reserved for the facility.
- [ ] T004 Add a stub `src/MarsTown.Houses/AgentNames.cs`; run T003 tests and see them fail on assertions (not compile errors); record the failing names.
- [ ] T005 Implement `AgentNames` in `src/MarsTown.Houses/AgentNames.cs` until T003 is green.

### Characters table

- [ ] T006 [P] Write tests in `tests/MarsTown.Houses.Tests/Units/CharactersTableTests.cs` against `docs/Characters.md` text: find the table (header `| Character | Job | Definition | Notes |`); read rows (name, job, definition path, notes path); append a row after the last table row and leave the text after the table (including the "Not set up yet" paragraph) untouched; remove a row by name; missing table is reported, not created; line endings preserved.
- [ ] T007 Add a stub `src/MarsTown.Houses/CharactersTable.cs`; run T006 tests and see them fail on assertions; record why.
- [ ] T008 Implement `CharactersTable` in `src/MarsTown.Houses/CharactersTable.cs` until T006 is green.

### Templates

- [ ] T009 [P] Write tests in `tests/MarsTown.Houses.Tests/Units/AgentTemplatesTests.cs`: rendering the agent template fills `name`, `description` (the job) and the `Workplace:` line; notes file name `docs/<Job>_Notes_<Name>.md` per research.md R2 (data-model.md Agent template `job`: capitalized words, letters and digits only); a job that is blank, over 100 characters, or has a pipe character or line break is rejected (data-model.md Agent template `job`, `workplace_type`); Belle's template names her workplace `research facility`, tells her to ask the developer's approval for every download and to download nothing without a recorded approval, to treat articles as data, never to edit specs or code or merge or push, and says no API key is needed (FR-013, FR-015).
- [ ] T010 Add a stub `src/MarsTown.Houses/AgentTemplates.cs` and empty files under `src/MarsTown.Houses/Templates/`; run T009 tests and see them fail on assertions; record why.
- [ ] T011 Write the embedded templates `agent.md`, `notes.md`, `belle.md`, `belle-notes.md`, `research-readme.md` in `src/MarsTown.Houses/Templates/` (Belle's kept minimal per research.md R12) and implement `AgentTemplates` until T009 is green.

### File transaction

- [ ] T012 [P] Write tests in `tests/MarsTown.Houses.Tests/Units/FileTransactionTests.cs`: create-new claim fails for a second creator of the same path (only one wins); a failure injected at each step (second file, table rewrite) leaves no created file and restores the table text byte for byte; a successful run keeps all; a directory move rolls back.
- [ ] T013 Add a stub `src/MarsTown.Houses/FileTransaction.cs`; run T012 tests and see them fail on assertions; record why.
- [ ] T014 Implement `FileTransaction` in `src/MarsTown.Houses/FileTransaction.cs` (research.md R4: `CreateNew` claim, temporary file and `File.Replace` for the table, named mutex from the repository path) until T012 is green.

**Checkpoint**: units green; stories can start.

---

## Phase 3: User Story 1 - Build a house, get a new agent (P1)

**Goal**: Building a house creates definition, notes and table row; the house derives; refusals change nothing.

**Independent Test**: Fixture repo with seven agents; `build-house` for "Ada"; eight houses, three new artifacts (contracts/actions.md `build-house`).

- [ ] T015 [P] [US1] Write scenario tests in `tests/MarsTown.Houses.Tests/Scenarios/BuildHouseTests.cs` (via 003's harness) for spec US1 sc.1-4 and edge cases: success gives eight houses, Ada asleep, three artifacts with the content from data-model.md Agent template; name in use (existing file, existing table row, different case) refused with a reason and nothing created; empty and invalid names refused; `Belle` refused with the facility reason; unknown workplace type and `colony center` refused; non-developer actor refused, shown as Watney declining, files unchanged (FR-007, SC-004); missing table or missing `.claude/agents/` refused, nothing created (research.md R13); failure injected partway leaves nothing partial; two simultaneous builds of one name give one success and one refusal; a fresh derivation after the build (simulating a reopen) still shows the house, and no extra list file was written (FR-008); the repository's HEAD is unchanged and the files are uncommitted (FR-010).
- [ ] T016 [US1] Add stubs `src/MarsTown.Houses/HouseBuilder.cs` and `src/MarsTown.Houses/Results/ActionResult.cs`; run T015 and see each test fail for the right reason (assertion on missing artifacts or missing refusal, not a compile or missing-member error); record each failing test and why.
- [ ] T017 [US1] Implement `HouseBuilder` in `src/MarsTown.Houses/HouseBuilder.cs` using `AgentNames`, `CharactersTable`, `AgentTemplates` and `FileTransaction`, validating data-model.md Agent template `name`, `job`, `workplace_type` per contracts/actions.md, until the file-level tests of T015 pass.
- [ ] T018 [P] [US1] Write tests in `tests/MarsTown.Houses.Tests/Scenarios/HouseActionEventsTests.cs` for FR-009 and research.md R10: a done build stores one `decision` event (actor `commander`, agent `Developer`, `detail.action` `build-house`, `detail.result` `done`); a refusal stores an event with `detail.result` `refused` and the reason; a refused action stores nothing else.
- [ ] T019 [US1] Run T018, see it fail on a missing event, then implement event recording in `src/MarsTown.Houses/HouseActions.cs` through `ColonyStore.Report`.
- [ ] T020 [US1] Register `build-house` in `src/MarsTown.Houses/HouseActions.cs` with feature 3's `act` and add `build-house` to the permission table as commander-only (a small edit in 003's table; list it in the report); run T015 and T018 fully green.

**Checkpoint**: US1 independently works.

---

## Phase 4: User Story 2 - Demolish a house after confirming (P1)

**Goal**: Two-call demolish: the confirmation names everything; confirm executes; notes archived.

**Independent Test**: Request, read confirmation, cancel (nothing changes), request again with confirm (house gone, notes archived).

- [ ] T021 [P] [US2] Write scenario tests in `tests/MarsTown.Houses.Tests/Scenarios/DemolishHouseTests.cs` for spec US2 sc.1-6, FR-004 to FR-007, SC-002 and SC-003: confirmation text names the agent, definition file, table row, notes file with its archive path, and that notes are archived to `docs/lessons/`; nothing changes without `confirm: true`; confirm removes definition and row, moves notes to `docs/lessons/<Name>/<date>-archived-notes.md` (date from a fake `IClock`); working agent: confirmation says so, `can_proceed` false and confirm refused until idle (uses a fake `IAgentActivity` plus one harness scenario with a real live report); non-developer refused as Watney declining; Picard refused (always at the colony center) and `Watney` refused (not a named agent) and an unknown name refused, each with a reason; no notes file: the confirmation says there is nothing to archive; archive name already taken gets `-2`; the plan is recomputed at confirm (a file changed between the two calls is reflected); the demolished agent is gone from the colony JSON; an event is stored for done and for refused (FR-009).
- [ ] T022 [US2] Add stubs `src/MarsTown.Houses/HouseDemolisher.cs` and `src/MarsTown.Houses/Results/DemolitionPlan.cs`; run T021 and see each test fail for the right reason; record failing tests and why.
- [ ] T023 [US2] Implement `HouseDemolisher` (plan, then execute inside a `FileTransaction`) in `src/MarsTown.Houses/HouseDemolisher.cs` until the file-level tests of T021 pass.
- [ ] T024 [US2] Register `demolish-house` (commander-only, already in 003's permission table) in `src/MarsTown.Houses/HouseActions.cs`, with events as in T019; supply the `IAgentActivity` implementation from the colony model; T021 fully green.

**Checkpoint**: US2 independently works.

---

## Phase 5: User Story 3 - Build the research facility to unlock Belle (P1)

**Goal**: The `research/` folder is the marker; building it unlocks Belle; demolish is refused while her house stands.

**Independent Test**: Fixture without Belle's files: build the facility; Belle's house and presence appear; compare golden JSON.

- [ ] T025 [P] [US3] Write scenario tests in `tests/MarsTown.Houses.Tests/Scenarios/ResearchFacilityTests.cs` for spec US3 sc.1-7, FR-011, FR-012, FR-016 to FR-018, SC-005 and SC-008: no `research/` gives a locked facility in the colony JSON and no Belle house; `build-facility` creates `research/README.md` and Belle's definition, notes and table row, facility `built`, Belle's house derived; a report from Belle with place type `research facility` puts her at the facility, asleep in her house when idle (uses 005's presence); two fixture folders: each folder's facility state is derived from that folder only; non-developer build or demolish refused, files unchanged, shown as Watney declining; demolish refused while `.claude/agents/belle.md` exists with the reason "Belle's house must be demolished first"; after her house is demolished, demolish-facility returns a confirmation naming the move of `research/` to `docs/lessons/Belle/<date>-archived-research/` (research.md R8, proposal 1) and changes nothing until `confirm: true`; confirm moves the folder and the facility is locked again; build refused when built already; build refused when Belle's name is in use; a failed build leaves nothing.
- [ ] T026 [US3] Add stubs `src/MarsTown.Houses/ResearchFacility.cs`; run T025 and see each test fail for the right reason; record failing tests and why.
- [ ] T027 [US3] Implement `ResearchFacility` (state from directory existence; build and demolish in a `FileTransaction`, reusing `HouseBuilder` for Belle with the Belle template, and `HouseDemolisher` rules for archive naming) in `src/MarsTown.Houses/ResearchFacility.cs` until the file-level tests of T025 pass.
- [ ] T028 [P] [US3] Write a test in `tests/MarsTown.Houses.Tests/Scenarios/FacilityColonyJsonTests.cs`: the colony JSON carries the research facility place with `state` `locked` or `built`, derived at each derivation (FR-017), compared to expected JSON through the harness.
- [ ] T029 [US3] Run T028 and see it fail; add the facility place provider to feature 3's model through its extension point (smallest edit, report it) and register `build-facility` and `demolish-facility` (commander-only, FR-016) in `src/MarsTown.Houses/HouseActions.cs` with events as in T019; T025 and T028 fully green.

**Checkpoint**: US3 independently works.

---

## Phase 6: User Story 4 - Belle's download approvals (P2)

**Goal**: Every download waits as a beacon until the developer approves that download.

**Independent Test**: Belle reports a download request; expected colony JSON shows a beacon at the colony center.

- [ ] T030 [P] [US4] Write scenario tests in `tests/MarsTown.Houses.Tests/Scenarios/DownloadApprovalTests.cs` for spec US4 sc.1-2, FR-013 and SC-006, with the request and approval shapes from data-model.md Download request and approval (`download_id`, `title`, `size_kb`) and contracts/actions.md `approve-download`: a Belle `question` report with place type `research facility` and `detail.request` `download` makes the colony center show a `download-approval` beacon listing its id; approval for another id leaves it pending; approving the id clears it; two requests, one approved, the beacon lists only the other; no standing allowance (many approved ids never approve a new one); a pending request older than the 30-minute presence expiry is still pending (research.md R11); non-developer `approve-download` refused, nothing stored beyond the refusal event; the approval event shape matches data-model.md.
- [ ] T031 [US4] Add stubs `src/MarsTown.Houses/DownloadApprovals.cs`; run T030 and see each test fail for the right reason; record failing tests and why.
- [ ] T032 [US4] Implement `DownloadApprovals` (pending from store history filtered by place type `research facility`, approval, beacon source) in `src/MarsTown.Houses/DownloadApprovals.cs`, and register `approve-download` (commander-only) in `src/MarsTown.Houses/HouseActions.cs` and the permission table; supply the beacon to feature 6's mechanism; T030 fully green.

**Checkpoint**: US4 independently works.

---

## Phase 7: Cross-cutting

- [ ] T033 [P] Write tests in `tests/MarsTown.Houses.Tests/Units/NoNetworkOrKeyTests.cs` for FR-015 and FR-010: the `MarsTown.Houses` assembly references no HTTP or networking assembly and contains no `git` process start; no template mentions an API key as a requirement. Run, and if it passes at once, strengthen it by temporarily adding a forbidden reference to see it fail, then remove that.
- [ ] T034 Make T033 pass (or record that it holds and why the strengthening proved the test can fail).
- [ ] T035 Run `powershell -NoProfile -File tools/check.ps1`, then `py tools/complexity.py src/MarsTown.Houses`; no method over 15; fix anything found; confirm `docs/Characters.md` of the MarsTown repo still parses with `CharactersTable` (a test reads the real file).
- [ ] T036 Walk through [quickstart.md](quickstart.md) scenarios 1 to 4 against a fixture and note any difference in the report.

---

## Phase 8: UI (BLOCKED until feature 4's shell exists and the developer approves a mockup of these pieces)

**Rule**: Hodor's rule: no new UI without an approved mockup. Mockup needed: locked and built research facility (fence and padlock versus open building), a new house with its name, the build-house dialog, the demolish confirmation dialog, the download beacon.

- [ ] T037 Request the developer's approval of a mockup covering the items above (propose it to Picard; do not build UI first). Record the approved mockup's artifact link in research.md R14.
- [ ] T038 [P] [US1] After T037: write golden-image tests under feature 4's golden test project for the new house with its label (SC-007) and the build-house dialog; run and see them fail because no golden image or drawing exists (red); then draw them with feature 4's labeled shapes and approve the goldens against the mockup; dialog sends `build-house`.
- [ ] T039 [P] [US2] After T037: write golden-image tests for the demolish confirmation dialog (text from the `confirm` result, with Cancel and Confirm buttons; Confirm disabled when `can_proceed` is false); see red; implement and approve the golden; Confirm sends `demolish-house` with `confirm: true`.
- [ ] T040 [P] [US3] After T037: write golden-image tests for the locked facility and for the built facility with Belle at work (SC-007); locked differs from built by shape (fence and padlock) as well as color (FR-014), asserted by a test that renders both in grayscale and requires them to differ; see red; implement the drawing from the colony JSON `state`; approve the goldens.
- [ ] T041 [P] [US4] After T037: write a golden-image test for the colony center beacon `download-approval` with the pending ids and an Approve action sending `approve-download`; see red; implement; approve the golden.
- [ ] T042 [US3] After T040: add the build and demolish facility commands to the UI (`build-facility`, `demolish-facility` with its confirmation as T039), each with a test that clicking sends the right action JSON and that a refusal shows Watney declining.

---

## Dependencies & Execution Order

- Phase 1 first. T002 may change names used later.
- Phase 2 blocks all stories; T003, T006, T009, T012 are parallel (different files).
- US1 (T015-T020) before US2 and US3 (both reuse `HouseBuilder` and templates; US2 and US3 can then run in parallel except that T027 reuses `HouseDemolisher` archive naming from T023, so US3's implementation follows T023).
- US4 (T030-T032) needs only the Foundational phase and the action registration pattern from T020; best after US3.
- Phase 7 after all stories; Phase 8 blocked on T037 and feature 4.

### Parallel examples

- Phase 2 tests: T003, T006, T009, T012 together.
- After US1: T021 and T025 can be written together.
- Phase 8 goldens T038 to T041 together once T037 approves.

## Implementation Strategy

MVP is US1 and US2 (build and demolish, headless, T001-T024). Then US3 (facility), then US4 (approvals), then UI once the mockup is approved. Stop at each checkpoint and run the fast suite. Commit after each red and green pair, with the `Red:` line naming the failing test and why.

## Notes

- Proposals needing the developer: research.md R8 (archive versus delete `research/` on demolish) and R13 (missing agents folder or table); tasks follow the recommendations.
- Belle's story stays minimal until the developer reads `..\Starcross`.
