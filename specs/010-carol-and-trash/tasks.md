# Tasks: Carol and Trash

**Input**: Design documents in `specs/010-carol-and-trash/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md).

**Tests**: Required. Constitution III: every code task is preceded by its test task and a "run, see red for the right reason" task. A test that passes at once is strengthened until it can fail. A red caused only by a missing member is not accepted.

**Format**: `[ID] [P?] [Story] Description`. `[P]` means a different file and no dependency on an unfinished task. Paths are from the repository root. Commits carry a `Red:` line (see `docs/Agent_Project.md`).

**Gates**: Features 002 (store, harness) and 003 (permission table, colony JSON contribution point) and 004 (UI project, golden images) must exist before T033 onward; T001 to T032 need only 002. The drawing phase also needs the developer's approved mockup (research P6).

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Carol/MarsTown.Carol.csproj` (library, `net10.0`, reference `MarsTown.Store` and `MarsTown.Colony`) and `tests/MarsTown.Carol.Tests/MarsTown.Carol.Tests.csproj` (xUnit, same packages and versions as `tests/MarsTown.Store.Tests`, a project reference to `MarsTown.Carol`, and feature 2's harness files `FixtureRepo`, `JsonAssert`, `TestClock` linked as 003's test project does); add both to `MarsTown.sln`.
- [x] T002 [P] Run `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Carol.Tests`; confirm the empty projects build clean (warnings as errors, format check).
- [x] T003 [P] Read Carol's workplace from `docs/Agent_Workplaces.md` (`carol: trash-area`; a `Workplace:` line in `.claude/agents/carol.md` would take precedence, and it has none). Use 003's registry name `PlaceTypes.TrashArea` as the place type constant `PlaceType` in `src/MarsTown.Carol/CarolEvents.cs` and in the tests (spec FR-003). Do not edit the definition file.

## Phase 2: Foundational (blocks every story)

- [x] T004 Write the failing test for `GitFacts` in `tests/MarsTown.Carol.Tests/Scenarios/GitFactsTests.cs`: on a `FixtureRepo` with `main`, one worktree on a new branch and one extra branch with no worktree, it returns worktrees (path, branch, head, locked reason), local branches and `main`'s commits; it returns the main checkout apart from the linked worktrees.
- [x] T005 Run T004; confirm red. A missing type alone is not an accepted reason: first add a stub `GitFacts` that returns empty lists so the test fails on the wrong values (the branch name, the head), then continue.
- [x] T006 Implement `src/MarsTown.Carol/Git/GitFacts.cs` on top of 003's `Sources/GitReader.cs` (worktrees, branches, merged set; 003's worktree parser gains the head and lock lines): read-only `git` processes only (research R3: `worktree list --porcelain`, `for-each-ref refs/heads`, `merge-base --is-ancestor`, `status --porcelain`, `log main..<branch>`); T004 green.
- [x] T007 Write the failing test of the git shim in `tests/MarsTown.Carol.Tests/Scenarios/NoGitWriteTests.cs`: a shim earlier on PATH records each git subcommand and fails any outside the read-only list (research R3); the test runs `GitFacts` through it (must pass) and then calls `worktree remove` directly (the shim must fail it, so the test can fail). The whole-flow check is T039.
- [x] T008 Run T007; confirm red because the shim does not exist yet; implement the shim in `tests/MarsTown.Carol.Tests/Doubles/GitShim.cs`; green Built (2026-12-16): the shim is a `git.exe` built by test project `tests/MarsTown.Carol.GitShim` (its own read list, apart from the library's); `Doubles/GitShim.cs` puts it first on PATH in a collection that runs alone. The library's `Git/ReadOnlyGit.cs` also refuses writes before a process starts.
- [x] T009 Write `tests/MarsTown.Carol.Tests/Doubles/CarolDouble.cs` as test code only: `MakeList(store, worktree)` writes the list event from real git facts with the fingerprint, `StartSweep`, `Sweep(listId)` that removes remove items with real `git worktree remove` and `git branch -d` and writes the `done` event, and `FailOn(name)` to simulate a partial failure (contracts/carol-events.md events 1 and 3). Test it with a small test that its list event passes the store's validator (red first: run before the double writes `fingerprint`).

## Phase 3: User Story 1 - See the clutter (P1)

**Goal**: one pile, exact count, items from git, same from any worktree.
**Independent test**: scenario tests below with the colony trash section compared as JSON.

- [x] T010 [US1] Write failing scenario tests in `tests/MarsTown.Carol.Tests/Scenarios/Us1TrashTests.cs` for US1 sc.1 (only `main`: `count` 0, empty items, no beacon), sc.2 (two merged branches and one stale worktree: `count` 3, three names with kind), sc.3 (same section when built from the main checkout and from another worktree), sc.5 (13 and 20 items: `pile_size` 12, `count` exact) and sc.6 (items present, no list: `list_state` `none`, every `class` `not_yet_listed`, no remove/keep/ask word) against contracts/trash-colony-json.md; include the Antigravity exclusion and a branch checked out in a worktree counted once (research R2).
- [x] T011 [US1] Run T010; confirm red for the right reason (wrong or missing values, not only a missing type).
- [x] T012 [P] [US1] Implement `src/MarsTown.Carol/PileSizer.cs` (cap 12, `pile_size` of data-model.md `Pile`) and `src/MarsTown.Carol/TrashDeriver.cs` (items per data-model.md `TrashItem.kind`, `TrashItem.name`, `TrashItem.branch`, `TrashItem.head`; order per data-model.md); T010 sc.1, sc.2, sc.3, sc.5 green.
- [x] T013 [US1] Implement `src/MarsTown.Carol/TrashSection.cs` skeleton building the `trash` JSON section (`count`, `pile_size`, `cap`, `list_state`, `items`) with `not_yet_listed` items when there is no list; T010 sc.6 green.

## Phase 4: User Story 3 - Nothing risky is swept (P1)

**Goal**: only remove items are ever swept; unsafe items show as keep or ask with a reason.
**Independent test**: fixture with one merged clean item, one unmerged worktree, one dirty worktree, one locked; run Carol double; only the merged one goes.

- [x] T014 [US3] Write failing tests in `tests/MarsTown.Carol.Tests/Scenarios/Us3SafetyTests.cs` for US3 sc.1 to sc.4 on `ItemSafety` (merged clean unused gives remove; unmerged gives ask naming `unmerged_commits`; dirty gives ask naming `dirty_files`; locked and in-use by a working agent give keep with the reason), the guard (list says remove for an unsafe item: shown class lowered, `overridden` true; FR-006) and sc.5 (approved list with remove, keep and ask: after the double sweeps, only remove items are gone, count drops to the number left, FR-011, SC-003). Fields: data-model.md `TrashItem.merged`, `TrashItem.unmerged_commits`, `TrashItem.dirty_files`, `TrashItem.locked`, `TrashItem.in_use_by`, `Classification.class`, `Classification.overridden`.
- [x] T015 [US3] Run T014; confirm red for the right reason.
- [x] T016 [US3] Implement `src/MarsTown.Carol/ItemSafety.cs` and the guard in `src/MarsTown.Carol/CarolEvents.cs` (reads the latest `carol_list` event, maps items by kind and name, applies research R5) and fill the item `class`, `reason`, `overridden`, `will_not_sweep` in `TrashSection.cs` (data-model.md `Classification.class` with values remove, keep, ask, not_yet_listed; `Classification.reason`; `Classification.overridden`; `Classification.will_not_sweep`); T014 green except sc.5.
- [x] T017 [US3] Note: T014 sc.5 needs `ListState` and approval; it stays red until T025 and is then confirmed green there. Built (2026-12-16): sc.5 is written at T025 instead, so no red test is committed; in-use by a working agent is checked on `ItemSafety` directly and in the colony at T032. The guard shows the more careful of Carol's class and its own (keep, then ask, then remove), so a list more careful than the guard stands.

## Phase 5: User Story 2 - Approve one batch sweep (P1)

**Goal**: beacon, developer approval recorded, Carol's batch sweep shown in one step, 48-hour confirmation, stale list, partial failure.
**Independent test**: event script (list, approve, sweep) on a fixture repo with expected JSON before and after.

- [x] T018 [US2] Write failing tests in `tests/MarsTown.Carol.Tests/Scenarios/Us2SweepFlowTests.cs` for US2 sc.1 (awaiting list: beacon `awaiting_approval` with `remove_count`), sc.2 (approve writes one `carol_approval` event; beacon becomes approved), sc.3 (while the double has started but not finished the sweep, `count` stays at the pre-sweep number although some items are gone from git; after `done` all are gone together and no partial count was ever shown), sc.4 (next derivation: trash empty, no beacon), sc.5 and sc.6 (48-hour: second list made 10 hours after the first needs confirmation naming each remove item; `needs_confirmation` is returned and nothing is written until `confirmedRestOverride` is true; a list more than 48 hours after the earlier one names none), sc.7 (repo changes after the list: state `stale`, `approvable` false, `Approve` returns `stale`; a fresh list restores it), sc.8 (double fails on one item: removed items gone, rest remain with the true count, the failure line appears in `ticker`), and the edge case of an item removed by hand before the sweep (it simply disappears; the `done` event's `removed` does not list it and the count is right). Use `TestClock`. Fields: data-model.md `Beacon.state`, `Beacon.remove_count`, `Beacon.approvable`, `Beacon.rest_rule_overrides`, `Pile.count`; contracts/carol-events.md events 2 and 3.
- [x] T019 [US2] Run T018; confirm red for the right reason.
- [x] T020 [P] [US2] Write the failing tests for `ListState` in `tests/MarsTown.Carol.Tests/Scenarios/ListStateTests.cs`: each row of the data-model.md state table and transition, a new list restarting the states, an approval for an older list ignored, items in the list that no longer exist ignored.
- [x] T021 [US2] Run T020; confirm red.
- [x] T022 [US2] Implement the fingerprint (SHA-256 of sorted `kind|name|head` lines, research R4) in `src/MarsTown.Carol/Git/GitFacts.cs` and `src/MarsTown.Carol/ListState.cs` (data-model.md `ListState.state`: none, awaiting_approval, stale, approved, sweeping, swept); T020 green.
- [x] T023 [US2] Implement `src/MarsTown.Carol/ApprovalService.cs`: `Approve(repoPath, store, actor, listId, confirmedRestOverride)` returning `recorded`, `needs_confirmation`, `refused`, `stale` or `not_awaiting` (contracts/carol-events.md library interface); the 48-hour rule of research R8 using the earlier Carol list event and the injected `IClock`; it writes only the `carol_approval` event through `ColonyStore`; T018 sc.2, sc.5, sc.6, sc.7 green.
- [x] T024 [US2] Extend `TrashSection.cs`: `desk.beacons[]` entry (006's shape; data-model.md `Beacon.kind` = `carol-list` (the event `detail.type` stays `carol_list`), `Beacon.state`, `Beacon.remove_count`, `Beacon.approvable`, `Beacon.rest_rule_overrides`) and ticker line templates for feature 004 (data-model.md Ticker lines; no `ticker` colony JSON key), `Pile.count` and `Pile.pile_size`, the sweeping display rule of research R6, `swept` reading from git, failures in `ticker` from the `done` event's `failed`; T018 sc.1, sc.3, sc.4, sc.8 green. Built (2026-12-16): the beacon's `approved_waiting` state and `waiting_for` wait for `WorkingAgents` (T032); until then nobody counts as working.
- [x] T025 [US2] Run T017's sc.5 (US3) now; confirm green.

## Phase 6: User Story 5 - Only the developer approves (P1)

**Goal**: any other actor is refused as Watney declining; the game changes nothing in the repo.
**Independent test**: event script with approval attempts by `agent` and `watney`.

- [x] T026 [US5] Write failing tests in `tests/MarsTown.Carol.Tests/Scenarios/Us5PermissionTests.cs` for US5 sc.1 (agent and Watney attempts: result `refused`, no event written, beacon unchanged, the Watney-declining line returned) and sc.2 (after a commander approval the repo's branches, worktrees and commits are unchanged; only Carol's later report changes what is shown); also the unknown-actor case (SC-004, FR-007, FR-008).
- [x] T027 [US5] Run T026; confirm red for the right reason.
- [x] T028 [US5] Implement the actor check in `ApprovalService.cs` (a single check that the actor is `commander`) and the refusal text `"Watney declines: <actor> may not approve Carol's list"`; T026 green.
- [x] T029 [US5] After feature 003 exists: write a failing test that the permission table lists the action `approve-carol-list` once, commander only (003 US4 sc.7); run red; add the entry to feature 003's table and call it from `ApprovalService.cs` in place of the single check; green. Refusal recording stays in feature 003 (research R9). Built (2026-12-16) together with T028: `CarolPermissions.Register` adds the row as 006's `DeskPermissions` does, and `ApprovalService` asks the table (no interim single check).

## Phase 7: User Story 4 - Carol waits while others work (P2)

**Goal**: Carol does not start while another agent works; the beacon names who.
**Independent test**: Hodor reports at a building, approve, expect waiting; Hodor `done`, expect ready.

- [x] T030 [US4] Write failing tests in `tests/MarsTown.Carol.Tests/Scenarios/Us4WaitTests.cs` for US4 sc.1 to sc.4 (Hodor working: `approved_waiting` with `waiting_for` `["Hodor"]` and no sweep event; Hodor done or his report expired by `TestClock`: `approved_ready`; nobody working: ready at once; only Picard at the colony center and others asleep: ready), the edge case of an agent starting after approval (back to waiting), and Carol and Watney not counting as working (SC-005). Fields: data-model.md `Beacon.waiting_for`.
- [x] T031 [US4] Run T030; confirm red for the right reason.
- [x] T032 [US4] Implement `src/MarsTown.Carol/WorkingAgents.cs` (store `agents-now` view, not `done`, within expiry, excluding Picard, Carol and Watney; research R7, D6) and the `approved_waiting`, `approved_ready` states and `waiting_for` (data-model.md `Beacon.state`, `Beacon.waiting_for`) in `TrashSection.cs`; T030 green. Also use it for `in_use_by` in `ItemSafety.cs`.

## Phase 8: Integration and drawing (needs 003 and 004)

- [x] T033 Write the failing test that the `trash` (003's array, with this feature's item keys), `trash_pile` and `desk.beacons[]` sections appear in feature 003's colony JSON for the fixture of T010, in the order and keys of contracts/trash-colony-json.md, and that the colony center holds the beacon; run red; register `TrashSection` with feature 003's contribution point; green. Built (2026-12-16): 003's `TrashRules` now applies research R2 (003's trash tests updated) and Carol's deriver builds on it; `CarolContributor` adds the item keys and `trash_pile`; the beacon is `CarolBeaconKind` in 006's registry, whose kinds may now add fields after the items (006 change, its goldens unchanged). Registering both in the app (`FolderSource`, the desk panel) is left to the drawing tasks.
- [ ] T034 Gate (open 2026-12-16: the approved boards in `docs/mockups/2026-12-16` show only a small crate pile with a count label; there is no mockup of the pile above the cap, the remove/keep/ask item lines, the carol-list beacon and its states, or the 48-hour confirmation): the developer approves a detail mockup of the pile (empty, 3, 12 and above, mixed) and the beacon states (awaiting, stale, approved, sweeping) (research P6); record the approval in this file before T035.
- [ ] T035 [P] Write failing tests for `TrashScene` and `CarolBeaconShape` in `tests/MarsTown.Carol.Tests/Scenarios/DrawModelTests.cs`: draw primitives per contracts/trash-colony-json.md (pile size, label with exact count, item lines starting `[remove]`, `[keep]`, `[ask]`, `[not yet listed]`; beacon outline differs per state; empty trash gives no pile and no label) and the without-color check (US2 sc.9, FR-014: remove, keep, ask, pile and beacon all differ by shape, label or texture alone).
- [ ] T036 Run T035; confirm red for the right reason.
- [ ] T037 Implement `Trash/TrashScene.cs` and `Trash/CarolBeaconShape.cs` in feature 004's UI project (shapes by code, no asset files, MonoGame.Framework.DesktopGL 3.8.6.1); the approve action calls `ApprovalService` and shows the 48-hour confirmation naming the items; T035 green.
- [ ] T038 Write the failing golden-image checks (empty, three items, a pile above the cap, mixed remove/keep/ask; SC-006) using feature 004's golden-image check; run red (no golden exists); render, have the developer approve the images, store them; green.

- [ ] T044 (added by converge 2026-12-16) After T034: register `CarolContributor` in the game's colony composition (`src/MarsTown.Game/FolderSource.cs`) and `CarolBeaconKind` in the desk panel's registry (`src/MarsTown.Game/Desk/DeskController.cs`), test-first through the game's colony JSON; the desk panel then draws a new beacon, so it waits for the mockup gate.

## Phase 9: Polish and cross-cutting

- [x] T039 Extend `NoGitWriteTests.cs` to run the whole flow (list, approve, double sweep) with the git shim, asserting the game's own calls (everything except `CarolDouble`) used only read subcommands (FR-008); run it red against a deliberately broken variant, restore, green.
- [x] T040 [P] Write the failing data-not-instructions test in `tests/MarsTown.Carol.Tests/Scenarios/DataOnlyTests.cs`: item names, reasons and messages that look like commands or SQL appear only as text in the JSON and the ticker and cause no action; run red or strengthen until it can fail; green.
- [x] T041 [P] Write the failing test that the repo state (branch tips, worktree list, status) is identical before and after a commander approval (US5 sc.2, SC-004); red-first by making a temporary broken variant; green. Built (2026-12-16) as `Us5PermissionTests.Sc2`: an approval that also ran `git branch` failed it.
- [x] T042 [P] Run `powershell -NoProfile -File tools/check.ps1`, `py tools/complexity.py src/MarsTown.Carol`, and `node tools/check-md-links.mjs specs/010-carol-and-trash`; fix findings.
- [x] T043 Update `specs/010-carol-and-trash/quickstart.md` if any command or step changed during the build; do not change `Status` (the developer marks Planned).

## Phase 10: Convergence

- [ ] T045 (added by converge 2026-12-21) After T044: show Carol's ticker lines (data-model.md Ticker lines: list waiting, approved, waiting for `<names>`, sweep finished with the removed count, each `"Carol could not remove <name>: <reason>"`, the Watney-declining refusal) in the game's ticker, test-first through the game's ticker lines for the fixture of T018 sc.8 (US2 sc.8, FR-007, FR-013). `TrashSection` builds the lines (`TrashView.Ticker`), but nothing in `src/MarsTown.Game` or `src/MarsTown.Scene` reads them; the game's ticker gives Carol's `decision`, `started` and `done` events only the generic verbs. Needs the same game wiring as T044 (the game references `MarsTown.Carol`).

## Dependencies and order

- Phase 1, then Phase 2, then Phases 3 to 7 in order (US3's last test waits for US2 and US5, T017/T025); Phase 8 needs features 003 and 004; Phase 9 last.
- Story order: US1, US3, US2, US5, US4. Each story phase can be tested alone through the harness once Phase 2 is done.
- Parallel: T002 and T003; T020 beside T018; T035 beside T033; T040, T041 and T042.

## Implementation strategy

MVP is Phases 1 to 7 (headless, no drawing): the derived section, beacon, approval and sweep state, all provable through scenario tests. Then wire to 003 and 004 and draw. Stop at any green phase.
