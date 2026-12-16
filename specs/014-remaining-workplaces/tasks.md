---

description: "Task list for Remaining Workplaces (feature 014), re-scoped 2026-12-16 against 002-006, 008-010 and 012"
---

# Tasks: Remaining Workplaces

**Input**: Design documents from `specs/014-remaining-workplaces/` (plan.md, spec.md, research.md, data-model.md, contracts/workplace-data.md, quickstart.md)

**Prerequisites**: all built: 002 (store, template v2 kinds, harness), 003 (registry, contributor hook, scenario harness), 004 and 012 (`MarsTown.Scene`, golden tests), 005 (presence), 006 (desk, beacon registry), 008 (farm). Nothing waits for a Draft spec (007, 011, 013). Only the drawing tasks (from T021) stop for the developer.

**Tests**: REQUIRED (constitution III). Every code task is preceded by the test task that covers it, then a "run, see red for the right reason" task. A test that is red only because a member does not exist is not red evidence: create the empty member (a stub that compiles and returns a wrong answer) first, then run. A test that passes at once because the behavior is built is a characterization test: break the code on purpose once, see it fail, revert. Run with `powershell -NoProfile -ExecutionPolicy Bypass -File tools/check.ps1 -Only <test project>`. Commits carry `Red:` lines.

**Golden rule**: no file in `tests/MarsTown.Game.Tests/Golden/*.png` is edited or deleted. New and changed renders go to `Golden/candidates/` with the test skipped until the developer approves each image individually. **[MOCKUP NEW]** marks a task that stops until the developer approves the new mockup (T021). Do not edit `.claude/agents/*.md`.

**Split**:

- **Buildable now, no developer input: T001-T020.** Data side and characterization.
- **Blocked on the developer (new mockup, then each golden image): T021-T043.** T021 is the gate; T022-T042 follow it; T043 is the approval of every candidate.
- **Style guide and polish: T044-T046.** After T043 (T046 may also run after T020 for the data side).
- **Blocked on Draft specs 007, 011, 013: none.**
- **Open, not tasked: the architecture place (research D11).** Tasks are added only after the developer decides.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Reconcile this plan with the built code: confirm project names and paths (`src/MarsTown.Colony`, `src/MarsTown.Presence`, `src/MarsTown.Scene`, `src/MarsTown.Game`, `src/MarsTown.Desk`, `src/MarsTown.Aliens` and `src/MarsTown.Carol` as patterns, the test projects), `ColonyStore.History(HistoryFilter)` for reading events (research R12), `ColonyExtensions.SetPlaceField` for `places[].findings`, `IBeaconKind` and `BeaconItem`, and the warning codes `place-type-not-listed` and `workplace-unknown-type`. Edit plan.md "Source Code" and `contracts/workplace-data.md` where names differ. If a needed interface does not exist, stop and report.
- [x] T002 [P] Run `powershell -NoProfile -ExecutionPolicy Bypass -File tools/check.ps1`: the build is clean and the fast suite is green before any change.
- [x] T003 The old "T003 gate" (this feature waited for 002 T037-T054; the old plan said T037-T057) is satisfied: confirm `specs/002-colony-store/tasks.md` has T037-T057 ticked and the store accepts `suggestion`, `finding` and `resolved` (`tests/MarsTown.Store.Tests/Scenarios/TemplateV2/RecordKindTests.cs` green). Record the check in the commit message; no code.

## Phase 2: User Story 1 - See Scrooge, Xavier and Wright at work (P1), characterization

**Goal**: pin, with this feature's fixtures, what 003 and 005 already do for the three agents; find any gap.

**Independent test**: scenario files in `tests/MarsTown.Colony.Tests/Scenarios/` (with 003's harness) and presence cases in `tests/MarsTown.Store.Tests/Scenarios/Presence/`.

- [x] T004 [P] [US1] Write scenario tests and expected JSON in `tests/MarsTown.Colony.Tests/Scenarios/WorkplaceScenarioTests.cs` with `workplaces-*.scenario.json` fixtures (agent definitions for scrooge `audit-office`, xavier `review-office`, wright `farm`): US1.1 (Scrooge at `audit-office`), US1.3 (Xavier at `review-office`), US1.4 (Wright working at the farm, a report naming `farm` and a report with no place type), US1.5 (a report naming a type not listed: stays at his house, warning `place-type-not-listed`), and the registry listing (US3.2, SC-002). Also US1.2 in `tests/MarsTown.Store.Tests/Scenarios/Presence/WorkplaceExpiryTests.cs` with `TestClock`: 29:59 at the place, 30:00 walking home, then asleep at the house.
- [x] T005 [US1] Run T004. Each test that passes at once is a characterization test: break the rule it covers on purpose (5's expiry check, 3's listed-type check, the registry entry), see it fail, revert. Record each break in the commit message. A test that fails is a real gap: report it.
- [x] T006 [US1] Fix any real gap found by T005 with the smallest edit in the owning built project (003 or 005) and say so in the report; no edit is expected.
- [x] T007 [P] [US1] Pin the scene's current fallback in `tests/MarsTown.Scene.Tests/Scenarios/WorkplaceFallbackTests.cs`: a presence row at `audit-office` or `review-office` draws the figure at its house today. This test is the pin that T029 changes on purpose.
- [x] T008 [P] [US1] Several Wrights, data side (spec US1.4, research R13): in `tests/MarsTown.Store.Tests/Scenarios/Presence/SeveralWrightsTests.cs` write cases with Wright working in two and in five worktrees (reports naming `farm`): one presence row per worktree, ordered by worktree path (ordinal, no-worktree first), every row at place `farm`, labels `Wright (<branch>)`, a row whose report expired is walking home and then asleep while the others stay. Run; characterization (break the ordering on purpose, see red, revert).

## Phase 3: User Story 2 - Findings and suggestions are visible (P2), data side

**Goal**: open suggestions and findings from events; `places[].findings`; two beacon kinds.

**Independent test**: `tests/MarsTown.Workplaces.Tests` with the real store and `TestClock`; expected colony JSON.

- [x] T009 [US2] Create `src/MarsTown.Workplaces/MarsTown.Workplaces.csproj` (headless: references `MarsTown.Store`, `MarsTown.Colony` and `MarsTown.Desk`; never Scene, Game or Farm; no new package) and `tests/MarsTown.Workplaces.Tests` (xUnit with the versions the other test projects use, 002's harness linked as the Aliens and Carol tests do); add both to the solution. Build is clean with no code.
- [x] T010 [US2] Write failing tests in `tests/MarsTown.Workplaces.Tests/OpenItemsTests.cs` (research R4, data-model.md Open item): a `suggestion` is open; a `resolved` with `ref` equal to its `id` from the same agent closes it; a `resolved` naming no open item is ignored; a repeated `id` is one item and the first title stays; `needs_decision` defaults to false; order is by event id; report text with markup or a path stays data.
- [x] T011 [US2] Add `OpenItem` and `OpenItems` as stubs that compile and return nothing; run T010 and confirm red because the answers are wrong, not because a member is missing.
- [x] T012 [US2] Implement `src/MarsTown.Workplaces/OpenItems.cs` (read `suggestion`, `finding` and `resolved` through `ColonyStore.History`, a store that cannot be read gives no items, as `MarsTown.Aliens.StoreEventReader`); T010 green.
- [x] T013 [US2] Write failing scenario tests in `tests/MarsTown.Workplaces.Tests/Scenarios/` with expected JSON (contracts/workplace-data.md): US2.1 (two suggestions give one `xavier-suggestion` beacon, count 2, label "Xavier: 2"), US2.2 (a `resolved` removes one), US2.3 (a finding without decision: listed in `places[].findings` of `audit-office`, no beacon), US2.4 (a finding with `needs_decision`: listed and one `scrooge-finding` beacon labeled "Scrooge: <title>"); a resolved decision finding clears both; no beacon of a kind with no items; no `findings` key on other places; the SC-004 label test (the label names the agent and the count).
- [x] T014 [US2] Add stubs `WorkplaceContributor`, `XavierSuggestionBeaconKind` and `ScroogeFindingBeaconKind`; run T013 and confirm red for the right reason.
- [x] T015 [US2] Implement `WorkplaceContributor` (`ColonyExtensions.SetPlaceField("audit-office", "findings", ...)` after the core fields; a thrown error gives 003's `contributor-failed`) and the two `IBeaconKind`s in `src/MarsTown.Workplaces/`; T013 green. Do not register them in the game yet (T040).
- [x] T016 [P] [US2] Add edge tests: no store (no items, no error), a store of a newer version, a title of 200 characters (kept whole in JSON, cut for the desk list as `QuestionBeacon.Shorten`), `resolved` before its item, the same `id` from two agents are two items. Run; fix gaps.
- [x] T017 [US2] Scenario through the whole colony: `ColonyOpener.Open` with the contributor and the store, expected JSON byte for byte (stable order, 003 FR-018); the colony without the contributor is unchanged.

## Phase 4: User Story 3 - Unknown workplace falls back safely (P3), characterization, and docs

- [x] T018 [US3] Write scenario tests with a fixture agent whose workplace is `moon-base`: it reports starting work, stays at its house, the colony JSON has `workplace-unknown-type` as data and no error (US3.1); an agent whose place type is in the registry but not drawn (the architecture place) also stays valid; report text is data.
- [x] T019 [US3] Run T018; if green at once, break 003's fallback on purpose, see red, revert. Fix any real gap with the smallest edit in the owning project and report it.
- [x] T020 [P] Docs for the data side: add the Xavier and Scrooge report lines (`suggestion`, `finding` with `needs_decision`, `resolved`) to `docs/Agent_Project.md` "Report to the colony" in the same plain style as the Floyd lines; check `docs/colony-report-template.md` needs no change (002 built it). Whether the agents' own definitions are told to report them is the developer's decision (research D9); do not edit `.claude/agents/*.md`. Regenerate the HTML mirrors with `dotnet run --project src/MarsTown.Docs.Cli -- generate`.

## Phase 5: Developer gate and the drawing (blocked on the developer)

**Goal**: the audit and review offices on the map, agents standing there, Wrights on the farm's edge, findings at Scrooge's place, beacons on the desk.

- [ ] T021 GATE [MOCKUP NEW]: ask the developer to approve a new detail board (D3, D12, D13): the audit office and the review office with their labels (rectangle AUDIT OFFICE, hexagon REVIEW OFFICE, unless D1 changes it) and their tiles; Scrooge and Xavier standing there, walking and asleep; Scrooge's findings tag ("N findings", a "!" and the word "decision" per decision finding); a grayscale strip showing the two offices and the marks differ without color; one, three and five Wrights at the farm's near edge on the four apron squares with labels and the "+N more Wrights" chip; a Wright walking to and from the farm; the two desk beacons (own shapes, or the fallback square) with their labels. Existing: the approved boards in `docs/mockups/2026-12-16/` show none of this. Also ask: D1 (two buildings), D11 (architecture place and `wright: farm`), D12 (apron squares, cap 4). Do not start T022-T042 until approved.
- [ ] T022 [P] [MOCKUP] Write failing geometry tests in `tests/MarsTown.Scene.Tests/LayoutTests.cs`: `Layout.WorkplaceTile(type)` for the two offices per the approved tiles; `Layout.FarmApronTile(slot)` is `(-2, FarmTile.Y + slot)` for slot 0 to 3; no tile of the offices or the apron touches a building, a house, the data core, the farm's own tiles or an alien site; `Layout.MaxFarmFigures` is 4. Run red (add the members returning a wrong tile first).
- [ ] T023 [MOCKUP] Implement the members in `Layout.cs`; T022 green.
- [ ] T024 [P] [MOCKUP] Write failing scene tests in `tests/MarsTown.Scene.Tests/Scenarios/WorkplaceSceneTests.cs`: with no agent listing the two types nothing of them is drawn and the scene equals today's, primitive for primitive (FR-010); with Scrooge in the colony the audit office is a labeled rectangle at its tile with the label text AUDIT OFFICE and the review office a hexagon with REVIEW OFFICE; the label text is a part of the scene; the scene is a pure function. Run red.
- [ ] T025 [MOCKUP] Implement `src/MarsTown.Scene/SceneBuilder.Workplaces.cs` (the two offices and their labels; wire into `SceneBuilder.Build`); T024 green; the existing goldens stay equal in the primitive comparison.
- [ ] T026 [P] [MOCKUP] Write failing scene tests for agents at the offices (research R9): a presence row working at `audit-office` or `review-office` draws the figure at the office's standing spot, not at the house; a walking row between the house and the office is placed on the line by the time; a sleeping row stays at the house; two rows at one office both draw (005's overlap rule, labels as built). This replaces the pin of T007 on purpose. Run red.
- [ ] T027 [MOCKUP] Extend `SceneBuilder.Presence.cs` (`PresenceFigure` and `WalkEnds` learn the two offices, as `SiteEnd` learned the alien site); T026 green; the 005 presence tests and goldens stay green.
- [ ] T028 [P] [MOCKUP] Write failing scene tests for Wrights at the farm (research R13, spec US1.4): one working Wright stands on apron slot 0 and not at his house; several Wright rows take slots in ordinal order of `worktree_path` (a row with no path first), the same order after a redraw and whatever order the rows arrive in; no figure is drawn inside the farm's tiles (so no plot is hidden); a walking row walks between his house and his slot; a sleeping row stays at the house; a row that ends frees its slot and the others keep their order; with five Wrights four are drawn and the fourth slot has the chip "+1 more Wrights" and the tooltip lists the fifth; with no farm data the apron still holds the figures; a Wright at the farm does not change the farm's own primitives. Run red.
- [ ] T029 [MOCKUP] Implement the farm figures in `SceneBuilder.Workplaces.cs` and extend `PresenceFigure` and `WalkEnds` for place `farm` (slot by the rule above, label from the row); T028 green; the farm golden stays equal when no agent is at the farm.
- [ ] T030 [P] [MOCKUP] Write failing tests that the scene reads `places[].findings` (`ColonyReader`, `ColonyView` get a `Findings` list of the audit office, empty when the key is missing) and draws the findings tag: "N findings" at the audit office, a "!" mark and the word "decision" for each finding that needs one, titles cut for drawing only. Run red.
- [ ] T031 [MOCKUP] Implement the reader additions and the tag in `SceneBuilder.Workplaces.cs`; T030 green.
- [ ] T032 [P] [MOCKUP] Add to the not-by-color checks (`NotByColorAloneTests` style, FR-008, FR-009) a test that with every color equal the two offices, the findings marks and the farm figure states still give different primitive signatures. Run it; if green at once, set two shapes equal on purpose, see red, revert.
- [ ] T033 [P] [MOCKUP] Write failing desk tests in `tests/MarsTown.Game.Tests` (desk panel) for the two beacon kinds: a short label each ("Xavier suggestions", "Scrooge findings"), the shape the mockup gives them, the item list and the selection text; with no items the desk equals today's desk (no approved desk golden changes). Run red.
- [ ] T034 [MOCKUP] Edit `src/MarsTown.Game/Desk/DeskPanel.cs` (`ShortLabels` and the shape mapping) and register the two kinds in `DeskController`'s registry and `WorkplaceContributor` in `FolderSource.cs` (as 009 registered `AlienContributor` and 010 T044 registers Carol's); test through the game's colony JSON; T033 green.
- [ ] T035 [MOCKUP] Run the whole fast suite for the two game projects and confirm every approved image still matches except the ones the candidates replace (below).
- [ ] T036 [P] [MOCKUP] Write failing golden tests in `tests/MarsTown.Game.Tests/WorkplaceGoldenTests.cs` rendering through `SceneImage`; run red (no image); render each to `Golden/candidates/workplaces-<name>.png` and mark each test `Skip = "awaiting developer approval of the candidate image in Golden/candidates/workplaces-<name>.png"`. Images: `workplaces-at-work` (Scrooge, Xavier and Wright at work, US1.6), `workplaces-idle` (the two offices with no agent at work), `workplaces-findings` (the findings tag with a decision finding), `wrights-one` (one Wright at the farm), `wrights-three`, `wrights-overflow` (five Wrights, the chip), `desk-xavier-beacon` and `desk-scrooge-beacon`.
- [ ] T037 [MOCKUP] Existing approved images whose fixtures already hold one of the three agents (`presence.png` has Wright; run the golden suite to find any other) are re-rendered into `Golden/candidates/<name>.moved.png` only if they differ, never over the approved file; list them in the report.
- [ ] T038 [P] [MOCKUP] Grayscale golden-style test (SC-004): render the offices and the three Wright figure states, convert to grayscale and check each pair differs pixel-wise; make it fail by drawing two the same (deliberate break), revert.
- [ ] T039 [MOCKUP] Tooltip and hover for the new objects as 004's `Tooltip` does for others (an office shows its agent and findings count; a Wright figure shows worktree and branch); tests first, red, then implement.
- [ ] T040 [MOCKUP] Run `tools/check.ps1 -Only MarsTown.Scene.Tests`, `-Only MarsTown.Workplaces.Tests` and `-Only MarsTown.Game.Tests` and confirm no skipped golden fails and the performance tests of 003 and 004 (`PerformanceTests`) stay inside their limits with the new contributor.
- [ ] T041 Manual run (quickstart steps 4 and 5) by the developer or the orchestrator: report as Scrooge, Xavier and two Wrights in two worktrees and look at the window.
- [ ] T042 Record in `docs/Agent_Workplaces.md` the wording the developer decided in D10 and D11 (confirm the scrooge and xavier lines; `wright: farm` if D11 says so). If D11 removes `architecture-place`, that is a separate approved change to built files (research R13).
- [ ] T043 GATE: the developer approves each candidate image individually: `workplaces-at-work`, `workplaces-idle`, `workplaces-findings`, `wrights-one`, `wrights-three`, `wrights-overflow`, `desk-xavier-beacon`, `desk-scrooge-beacon`, and each `.moved.png` of T037. The orchestrator moves an approved image up into `Golden/` and removes its `Skip`. Without approval, report and leave the test skipped.

## Phase 6: Style guide and polish

- [ ] T044 [P] After T043, add the offices, the findings tag and the Wrights at the farm to `docs/style-guide/map.md` and `docs/style-guide/agents.md` from the approved board (states, shapes, the four squares, the cap and chip, the grayscale rule). Regenerate the HTML mirrors: `dotnet run --project src/MarsTown.Docs.Cli -- generate`.
- [ ] T045 Run `powershell -NoProfile -ExecutionPolicy Bypass -File tools/check.ps1` (restore, build -warnaserror, format check, fast suite) and `powershell -NoProfile -ExecutionPolicy Bypass -File tools/tdd_check.ps1`; fix findings.
- [ ] T046 [P] Run `node tools/check-md-links.mjs specs/014-remaining-workplaces docs` and `node tools/spec-status.mjs`; fix dead links and any status mismatch.

## Dependencies and order

- T001-T003 first. T004-T008 need only the built code. T009 before T010-T017. T018-T020 need T001 only.
- T021 before T022-T042. T022 before T024, T026, T028 (tiles). T025 before T027 and T029 (the scene objects). T030 before T036.
- T036-T038 after T025-T034. T043 after T036-T038. T044 after T043.
- Parallel: T002 with T001; T004, T007, T008; T016 with T013-T015 only after T012; T022, T024, T026, T028, T030, T032, T033 (different files) once T021 is approved.
- Within a phase the order is test, run red, code, green.

## Implementation strategy

The first slice is T001-T020: nothing is drawn, the data and the beacon kinds exist and are tested. Stop at T021 and ask the developer for the new mockup, with the decisions D1, D11 and D12 and the question of who tells Xavier and Scrooge to report (D9). The drawing (T022-T042) then goes in the order offices, figures, Wrights at the farm, findings tag, desk beacons, golden candidates.
