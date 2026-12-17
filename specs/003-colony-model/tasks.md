---

description: "Task list for Colony Model (feature 003)"
---

# Tasks: Colony Model

**Input**: Design documents from `specs/003-colony-model/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: REQUIRED (constitution III, FR-021). Every code task is preceded by its test task and a "run, see red for the right reason" task. Before the test is run, add stubs that throw `NotImplementedException` so the failure is an assertion about behavior, not a missing member. Run with `pwsh tools/check.ps1 -Only MarsTown.Colony.Tests`.

**Organization**: Grouped by user story in the plan's Red-Green order. Tasks marked "needs 002" use the real store and run after feature 002's T020 to T027; until then they use the in-memory `IStoreReader` fake.

## Format: `[ID] [P?] [Story] Description`

Field constraints are cited as `data-model.md` `Entity.field`.

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Colony` (library, references `MarsTown.Store`) and `tests/MarsTown.Colony.Tests` (xUnit, references Colony, Store and Cli; links `../MarsTown.Store.Tests/Harness/FixtureRepo.cs`, `JsonAssert.cs`, `TestClock.cs`), add both to `MarsTown.sln`, and reference Colony from `src/MarsTown.Cli`. Local NuGet cache only; net10.0 comes from `Directory.Build.props` (plan, research R13).
- [x] T002 [P] Confirm `pwsh tools/check.ps1 -Only MarsTown.Colony.Tests` builds clean (warnings as errors, format check) on the empty projects.

## Phase 2: Foundational - scenario harness (US6, P1)

**Goal**: acceptance scenarios can be written as files and compared exactly.
**Independent test**: a sample scenario passes; a wrong expected value fails with path and difference.

- [x] T003 [US6] Write failing tests in `tests/MarsTown.Colony.Tests/Scenarios/HarnessTests.cs` (US6 sc.1-4): a scenario file (`fixture` files map, `script` steps `write-file`, `commit`, `add-worktree`, `add-branch`, `report`, `act`, `set-clock`, `sync`, and `expected` colony) run against a stub deriver passes when equal; a wrong expected value fails and the message holds the JSON path, expected and actual; running twice gives identical output; the runner builds its repository in a temp folder and the real repository's files and store are unchanged (FR-017). Built (2026-12-16): all steps but `act` and `sync`, which are owed to T025 and T028 (they need `ActionService` and `StatusSync`); `report` goes to the in-memory `Harness/FakeStore.cs`.
- [x] T004 [US6] Run T003; confirm red because the runner is not written, with the stubs in place.
- [x] T005 [US6] Implement `tests/MarsTown.Colony.Tests/Harness/ColonyFixture.cs` (writes files into a `FixtureRepo`, commits, adds worktrees and branches) and `Harness/ScenarioRunner.cs` (loads `Scenarios/*.scenario.json`, plays the script, compares with `JsonAssert`); T003 green. Built with `Harness/JsonDiff.cs` instead of `JsonAssert`, because `JsonAssert` prints both documents and not the path.

## Phase 3: User Story 5 - Open any project folder (P2, built first: every other story derives through it)

**Goal**: a folder with `specs/` opens; one without is refused; a non-git folder gives a smaller colony.
**Independent test**: three fixture folders (with agent files, without, no `specs/`).

- [x] T006 [US5] Write failing tests in `Scenarios/Us5OpenFolderTests.cs` plus scenario files: no agent files gives buildings, `colony-center` and `data-core` places and objects, no houses, no error (sc.1); no `specs/` is refused with "no specs/ directory found" (sc.2); not a git repository gives buildings and houses, empty store parts and warning `not-a-git-repository` (sc.3, FR-019); a missing store gives warning `store-missing`; a store from a newer template version is read as unavailable with warning `store-unreadable` (edge case).
- [x] T007 [US5] Run T006; confirm red.
- [x] T008 [US5] Implement `Model/` records (Colony, Feature, AgentInfo, Place, MapObject, TrashItem, Warning, ReviewFlag per data-model.md), `Registry/PlaceTypes.cs` and `Registry/ObjectKinds.cs` (the nine place types, nine object kinds, FR-006), `Sources/GitReader.cs` (is repository, via `git rev-parse`), `ColonyOpener.cs` (folder check, `NoSpecsException`) and a skeleton `ColonyDeriver.cs`; T006 green. Built (2026-12-16): the record is `ColonyModel` (`Colony` is the namespace); `Sources/IStoreReader.cs` exists early with only `State` (missing, available, unreadable), the rest comes in T019. The skeleton reads the title and raw status text only; status, stage and counts are T012, agent parsing is T015.
- [x] T009 Write the failing test and implement `ColonyJson.cs` (contracts/colony-json.md: fixed property order, compact, LF, relative paths, nulls emitted, `progress` rounded to 4 decimals, lists ordered per research R12) in `Unit/ColonyJsonTests.cs`; scenario comparison uses it from here on (FR-018).

## Phase 4: User Story 1 - Derive the colony from a project folder (P1)

**Goal**: features with status, stage and counts; houses; trash.
**Independent test**: fixture with two specs, two agent files and one stale worktree equals the expected colony file.

- [x] T010 [US1] Write failing tests in `Unit/SpecReaderTests.cs` and `Scenarios/Us1FeaturesTests.cs` plus scenario files: status Draft and Planned and order (sc.1); stage blueprint, hologram, annotated hologram, solid and counts, placeholder height when no tasks, progress (sc.2); spec status per research R2 (`In progress` gives Planned, missing line gives Draft and `status-missing`); no-number directory and duplicate numbers give warnings and name order; a tasks file with zero tasks; a very large task count reported true (edge cases, FR-003, FR-004).
- [x] T011 [US1] Run T010; confirm red.
- [x] T012 [US1] Implement `Sources/SpecReader.cs` and the feature part of `ColonyDeriver.cs` (data-model.md `Feature.status`, `Feature.stage`, `Feature.tasks_done`, `Feature.tasks_remaining`, `Feature.placeholder_height`, `Feature.progress`, `Feature.number`, `Feature.name`), plus one `building` object per feature; T010 green. Built (2026-12-16) with two more warnings from data-model.md: `status-unrecognized` (a status word not in R2) and `spec-file-missing` (a folder with no `spec.md`, shown as Draft; no `status-missing` beside it).
- [x] T013 [US1] Write failing tests in `Unit/AgentFileReaderTests.cs` and `Scenarios/Us1HousesTests.cs`: two agent files (Hodor with `construction site`, Picard with `colony center`) give two houses naming agent and workplace types (sc.3); name from front matter capitalized; comma and "and" separated `Workplace:` values; missing name or missing workplace line gives `agent-name-missing` or `agent-workplace-missing` and an agent with no place (research R4).
- [x] T014 [US1] Run T013; confirm red.
- [x] T015 [US1] Implement `Sources/AgentFileReader.cs` and the agent and house derivation (data-model.md `Agent.name`, `Agent.house`, `Agent.workplace_types`, `Place.type`) in `ColonyDeriver.cs`; T013 green. Built (2026-12-16): "no place" is read as data-model.md `Agent.place` ("the house when ... unplaceable") and US2 sc.5, so such an agent is at its house; a file with no name is named from its file name, capitalized; the `Workplace:` key matches in any case, in front matter or body.
- [x] T016 [US1] Write failing tests in `Scenarios/Us1TrashTests.cs` (real worktrees and branches from `ColonyFixture`): a worktree whose folder was deleted and a merged branch with a different tip each give one trash item naming it (sc.4); the opened worktree, the default branch, a fresh branch at the default tip, a live-agent worktree and an unmerged branch give none; `default-branch-missing` warning (research R5; data-model.md `TrashItem.kind`, `TrashItem.reason`).
- [x] T017 [US1] Run T016; confirm red.
- [x] T018 [US1] Implement worktree and branch listing in `Sources/GitReader.cs` (`git worktree list --porcelain`, `git branch --merged`, tips) and the trash derivation plus `trash-item` objects and the `trash-area` place in `ColonyDeriver.cs`; T016 green. Built (2026-12-16): the rule is in `TrashRules.cs`, called by the deriver; a worktree on the default branch is never trash (R5 does not say; the default branch is not "merged into" itself); live worktrees come from `IStoreReader.LiveWorktrees()` on the in-memory fake (the real reader is T022, needs 002). The live and opened-worktree cases passed at once (nothing was trash yet) and were seen to fail by removing each exclusion on purpose.

## Phase 5: User Story 2 - Place registry and map-object kinds (P1)

**Goal**: each agent sits at the place its live report names.
**Independent test**: fixture with one agent per workplace type.

- [x] T019 [US2] Write failing tests in `Scenarios/Us2PlacesTests.cs` using the in-memory store fake (`Sources/IStoreReader.cs` and `IStoreWriter.cs` with stubs, research R11; the fake lives in `Harness/FakeStore.cs`): Picard at `colony-center` (sc.1); Hodor reporting feature 002 is at `construction-site:002-...` (sc.2); `data-core` exists with no spec (sc.3); unknown workplace type gives `workplace-unknown-type` and the agent stays home (sc.4); agents with no `Workplace:` line stay in their houses and no place is invented (sc.5); Wright with `farm` and `architecture-place`: reports naming each go to that place, a type not in his list gives `place-type-not-listed` and home (sc.6); a report from an agent with no definition file lists it with `known` false, no house, no place and warning `agent-unknown` (sc.7); an expired or `done` report leaves the agent home (boundary: age 30 minutes is expired); a construction site for a missing spec gives `place-feature-missing` (research R6; data-model.md `Agent.place`, `Agent.known`, `Agent.last_report`).
- [x] T020 [US2] Run T019; confirm red.
- [x] T021 [US2] Implement place resolution, the place list and the `agent` and `house` objects in `ColonyDeriver.cs`; T019 green. Spec FR-006 already lists `architecture-place` (amended in the planning pass).
- [x] T022 [US2] needs 002: write a failing scenario test `Scenarios/Us2StoreTests.cs` that the same sc.2 and sc.7 results come from real reports through the store, then implement `Sources/StoreReader.cs` and `Sources/StoreWriter.cs` over the 002 library (latest event per agent, live by the store's expiry and `IClock`; research R11, data-model.md `Agent.last_report`); green.

## Phase 6: User Story 4 - Actors and permissions (P1)

**Goal**: developer-only actions are refused for everyone but the commander.
**Independent test**: the same action scripted as each actor.

- [x] T023 [US4] Write failing tests in `Unit/PermissionTableTests.cs`: every `GameAction` appears in the table exactly once with its allowed actors (sc.7); `mark-planned`, `start-new-day`, `approve-merge`, `demolish-house` are commander-only; there is no commit, merge or push action (FR-011, FR-016).
- [x] T024 [US4] Run T023; confirm red. Then implement `Permissions/GameAction.cs`, `Actor.cs`, `PermissionTable.cs`; green.
- [x] T025 [US4] Write failing tests in `Scenarios/Us4PermissionTests.cs`: an agent and then Watney asking to mark a Draft spec Planned are refused (sc.1, sc.2), the spec file is byte-unchanged, the refusal names action, actor and reason, "by Watney", and one `decision` event is recorded (research R8); the commander marks it Planned: the status line becomes `Planned (<UTC date from the clock>)`, a `spec_status` event with actor `commander` is stored, and the colony shows Planned (sc.3); an edit of the status line through `SpecStatusEditor` by a non-commander is refused with the file unchanged (sc.4, FR-013); developer-only actions allowed for the commander and not offered to others return `unavailable` or refusal respectively (SC-003).
- [x] T026 [US4] Run T025; confirm red.
- [x] T027 [US4] Implement `Permissions/ActionService.cs` (check table, record refusal and decisions through the store's report path), `SpecStatusEditor.cs` (the only place the game edits a status line; `**Status**:` line only, newline style kept, left uncommitted); T025 green.

## Phase 7: User Story 4 continued - Status sync (P1)

**Goal**: the spec file is the authority; the store copy is brought in step and outside changes are flagged.

- [x] T028 [US4] Write failing tests in `Scenarios/Us4SyncTests.cs`: a status line changed to Planned outside the game, then the sync, shows Planned, writes a `spec_status` event and adds a review flag with `changed_by` from the repository history (committed author, or `uncommitted`) (sc.5, US1 sc.5); the first sync of a spec with no store copy writes a baseline and no flag; an unchanged status writes nothing; sync at `ColonyOpener` open runs without Scrooge and leaves the store copy equal to the file (sc.6); a later commander decision clears the flag (research R10; data-model.md `ReviewFlag.changed_by`, `Feature.status_synced`); `query colony` alone writes nothing and shows `status_synced` false with warning `status-out-of-step`.
- [x] T029 [US4] Run T028; confirm red. Then implement `StatusSync.cs` (uses `git blame --porcelain` for the status line in `Sources/GitReader.cs`), the review flags, `status_synced` and the sync call in `ColonyOpener.Open`; green. Needs 002's `spec-status` view for the real-store variant (T022 prerequisite).

## Phase 8: User Story 3 - Watney's tools through the headless interface (P1)

**Goal**: the same definitions drive the command and the MCP tool list.
**Independent test**: `query colony` on the fixture equals the expected colony; an unknown subcommand gives a JSON error.

- [x] T030 [US3] Write failing tests in `tests/MarsTown.Colony.Tests/Scenarios/Us3ToolsTests.cs` (run the CLI entry point in process): `query colony` prints the colony JSON and exits 0 (sc.1) and `query features|agents|places|trash` print their lists; an unknown subcommand or action gives exit 2 and a JSON error listing the known ones; `tools` prints definitions and each one maps to exactly one subcommand (sc.2); with no API key or session environment variables the colony is complete (sc.3, FR-009); `act` with action `say` stores a `narration` event with actor `watney` and the colony `messages` lists it with `from` Watney (sc.4, FR-010; data-model.md `Colony.messages`); a message text that reads like an instruction is returned as text only (FR-020); no `commit`, `merge` or `push` subcommand exists (FR-016); `--root` and `--pretty` work (contracts/marstown-cli.md).
- [x] T031 [US3] Run T030; confirm red.
- [x] T032 [US3] Implement `Tools/ToolDefinitions.cs` and extend `src/MarsTown.Cli/Program.cs` (dispatch on the definitions: `query colony|features|agents|places|trash`, `act`, `sync-status`, `tools`, help text; unchanged 002 paths still reach the store) ; T030 green. `say` needs the 002 report path (needs 002).

## Phase 9: Cross-cutting (each test red first)

- [x] T033 [P] Write failing tests in `Scenarios/DeterminismTests.cs`: deriving the same fixture twice gives byte-identical JSON, including after unrelated files change (SC-004); then fix any ordering gap.
- [x] T034 [P] Write failing test in `Scenarios/RepositoryColonyTests.cs`: find the repository root by walking up from the test assembly to a folder with `specs/`, derive it read-only, and expect a building per `specs/*/` folder and a house per `.claude/agents/*.md` (SC-005). It must be seen red (run it against the skeleton deriver of T008 first); if it passes at once, strengthen it until it can fail.
- [x] T035 [P] Write the timing test `Scenarios/PerformanceTests.cs` marked `[Trait("Category","Slow")]`: a 14-spec, 7-agent fixture derives in under 1 second after one warm-up derive (SC-001). List it as owed to the orchestrator's slow run.
- [x] T036 [P] Write failing test `Scenarios/NoNetworkTests.cs` that the Colony assembly references no network namespace and no API-key setting and never starts a process other than `git` (FR-009, FR-016, FR-020); then fix any violation.
- [x] T037 [P] Write the failing test that `marstown --help` and `marstown tools` mention every subcommand and action in the permission table (SC-006), then update the help text.
- [x] T038 Run `pwsh tools/check.ps1`, the quickstart steps in `quickstart.md`, and `node tools/check-md-links.mjs specs`. Done (2026-12-16): check ok; quickstart steps 1, 2, 4 and 6 run; steps 3 and 5 write this repository's real store and were run on fixtures only (`Us3ToolsTests`); 2 dead links in specs, both examples in 001's files.
- [x] T039 Confirm every FR (FR-001 to FR-021) and SC (SC-001 to SC-006) has a passing test named in the task list above; list gaps. Report the `Workplace:` format decision still owed to feature 5 and the proposals in research.md. Done (2026-12-16): coverage is listed in the T039 report to the orchestrator; gaps: SC-002 is shown only for this spec's scenarios; SC-001's timing test is Slow and owed to the orchestrator's slow run.

## Dependencies and order

- T001 to T002, then T003 to T005 (harness) before everything.
- T006 to T009 (open, models, JSON) before Phase 4 and 5.
- Phase 4 (US1) before Phase 5 (US2, which needs agents); Phase 5 before Phase 6 (the permission scenarios use features); Phase 6 before Phase 7 (sync uses the editor and event recording).
- Phase 8 (US3) needs Phases 4 to 7. Phase 9 last. Tasks marked "needs 002" wait for feature 002's T020 to T027; the fake store covers everything else.
- Parallel: T002; T033 to T037.

## Implementation strategy

MVP is US6, US5, US1 (T001 to T018): the colony from files and git, no store. Then US2, US4 and US3 add presence, permissions and the command. Each phase ends green and committed by the orchestrator, not by the agent running the task.

## Phase 10: Asks from feature 002's template v2 (appended; after the T001-T018 slice)

Source: `specs/002-colony-store/contracts/template-v2.md` section 9. Plan section "Template v2 asks" and research R14 to R18 describe the design. Each ask is test, run red, code. Tasks marked "needs 002" use the real store and run after 002's template v2 block; the in-memory fake covers the rest.

- [x] T040 [US2] Write failing tests in `Scenarios/ReservedNamesTests.cs`: reports from `Commander`, `Watney`, `StatusSync` and `MarsTown` (matched case-insensitively) give no `agent-unknown` warning, no agent entry with a house or place, and no `house` object; an unreserved unknown agent still warns (US2 sc.7 unchanged); the reserved list is in `Registry/ReservedNames.cs` (research R14).
- [x] T041 [US2] Run T040; confirm red. Implement `Registry/ReservedNames.cs` and skip reserved names in the agent derivation of `ColonyDeriver.cs`; green.
- [x] T042 [US4] Write failing tests in `Unit/PermissionRegistrationTests.cs`: `PermissionTable.Register(action, allowedActors)` adds a row; registering an existing name or a name not in kebab-case is refused with an exception naming it; the built-in rows stay (`mark-planned`, `start-new-day`, `approve-merge`, `demolish-house`, `say`, `sync-status`); the later rows named in template-v2 section 9 (`back-to-draft`, `ask-question`, `answer-question`, `reject-merge`, `defer-merge`, `report`, `code-change`, `approve-carol-list`, `build-house`, `build-facility`, `demolish-facility`, `approve-download`) can be registered with their actors and an `act` call for each is allowed or refused by the table; the `act` payload field `feature` names the feature (research R15).
- [x] T043 [US4] Run T042; confirm red. Implement an instance `PermissionTable` with `Register`, a default instance holding the six built-in rows, and `ActionService` taking the table; T023 and T025 tests still green.
- [x] T044 [US4] Write failing tests in `Unit/ActionGateTests.cs`: an optional `IActionGate` given to `ActionService` is asked first with (action, actor, feature) and can refuse with a reason, which returns the normal refusal shape and records the `decision` event; with no gate, behavior is unchanged; a gate cannot allow what the table refuses (research R16).
- [x] T045 [US4] Run T044; confirm red. Implement `Permissions/IActionGate.cs` and the call in `ActionService`; green.
- [x] T046 [US2] Write failing tests in `Scenarios/ContributorTests.cs`: an `IColonyContributor` registered with the deriver is called after derivation with the finished colony and a writer for extra JSON; its output appears under the named top-level key or under `agents[].<field>`, `places[].<field>` or as extra `trash[]` fields and extra `objects[]` of a registered kind; contributors run in registration order; a contributor that throws adds warning `contributor-failed` and the rest of the colony is unchanged; with none registered the JSON is byte-identical to before (SC-004); an object kind not in `ObjectKinds` is refused with a warning (research R17; contracts/colony-json.md).
- [x] T047 [US2] Run T046; confirm red. Implement `Contributors/IColonyContributor.cs`, `ColonyContext` (read-only colony plus `IStoreReader`), the extension slots in `Model/` and `ColonyJson.cs`, and the registration list in `ColonyDeriver`; green. Update `contracts/colony-json.md` slots (already described there).
- [x] T048 [US2] Write failing tests in `Scenarios/DestroyedHouseTests.cs` (needs 002 for the real view; the fake first): an agent whose house has a latest `v_subject_state` of `destroyed` has no `house` object and `house` null in `agents[]` while the agent stays listed; a later `built` event restores the house; the facility place (`research-facility`) carries `locked: true` when its latest state is `destroyed` and false otherwise; files on disk are untouched (research R18; data-model.md `Place.locked`, `Agent.house`).
- [x] T049 [US2] Run T048; confirm red. Add `SubjectStates()` to `IStoreReader`, the fake and `StoreReader`, and the hiding and `locked` logic in `ColonyDeriver.cs`; green.
- [x] T050 [US2] Write failing tests in `Unit/RegistryTests.cs`: `PlaceTypes` now holds eleven names including `audit-office` and `review-office` (template-v2 section 9 item 6) with stable names; an agent whose `Workplace:` line lists `audit office` resolves to `audit-office` with no `workplace-unknown-type` warning; the offices are listed as places only when an agent is there (research R6).
- [x] T051 [US2] Run T050; confirm red. Add the two types to `Registry/PlaceTypes.cs`; green.
- [x] T052 Run `pwsh tools/check.ps1 -Only MarsTown.Colony.Tests` and `node tools/check-md-links.mjs specs`; confirm T033 determinism and T034 repository tests still pass with the new code.

## Dependencies for Phase 10

T040 to T052 start only after T018. T042 to T045 are independent of T046 to T051. T048 needs the 002 template v2 block for its real-store variant. Existing T001 to T039 keep their numbers.

## Phase 11: Workplaces from docs/Agent_Workplaces.md (developer decision, 2026-12-16)

Agent definition files are not edited; workplaces live in `docs/Agent_Workplaces.md` (one line per agent, `- <agent file name without .md>: <place>[, <place>...]`). A `Workplace:` line in an agent file, if present, takes precedence (spec FR-005 and assumption, amended).

- [x] T053 [US1] Write failing tests in `Unit/AgentWorkplacesTests.cs`, then implement the fallback in `Sources/AgentFileReader.cs`: an agent file with no `Workplace:` line takes its types from the opened folder's `docs/Agent_Workplaces.md` entry for its file name; a `Workplace:` line in the file wins; an entry for an agent with no file is ignored; with no docs file, or no entry, the agent keeps the current behavior (`agent-workplace-missing`, at its house). Values are parsed by the same rule as the `Workplace:` line (005 `WorkplaceLine.cs`: commas, normalized names).
- [x] T054 [US1] Status vocabulary (developer decision, 2026-12-16): write failing tests in `Unit/SpecReaderTests.cs` (`Built`, `Done` and `In progress` with a date and notes, any case, give Planned; an unknown word still warns) and `Scenarios/RepositoryColonyTests.cs` (this repository's colony has no `status-unrecognized` or `status-missing`), then add `Built` to R2's Planned words in `Sources/SpecReader.cs`; update research R2 and data-model.md `Feature.status`; document `detail.from` of the status sync in 002's docs.
- [x] T055 [US1] Tentative progress (developer decision, 2026-12-16): the merged `tasks.md` stays definitive (Principle IV), but an agent's own `progress` report may carry `detail.tasks_done` (a whole number, 0 or more) for its `feature`. Write failing tests in `Unit/TentativeProgressTests.cs`, then implement: each feature in the colony JSON gets `tasks_tentative_done` (a whole number or null). It is the `detail.tasks_done` of the latest live (not expired) `progress` report for that feature, capped at the feature's total task count, and only when it is greater than the markdown `tasks_done`; otherwise null. When the merge makes the markdown count reach the report's, the value is null again. Edge cases: no store or no such report gives null; a non-integer or negative value is ignored with no warning; a feature with no task lines gives null. Update `data-model.md` (Feature) and `docs/colony-report-template.md` (the progress convention: `detail.tasks_done`).

## Phase 12: The game runs the status sync (developer decision, 2026-12-16: "Do the second one, run it in the game. New day and at launch.")

FR-014 as amended. The shared call is here; the game's launch is 004 T087 and T088; Start new day calls it in 008 T031.

- [x] T056 [US4] **Red**: write failing tests in `tests/MarsTown.Colony.Tests/Scenarios/GameStatusSyncTests.cs` against a real fixture repository and store: `GameStatusSync.Run(folder, clock)` with an available store and a spec with no copy writes the baseline and the colony then shows `status_synced` true (sc.6); a second run writes nothing; a folder that is not a git repository, a folder without `specs/`, a missing store (no database file is created) and an unreadable store each return null, throw nothing and write nothing; a store that refuses the report returns null and throws nothing.
- [x] T057 [US4] Run T056; confirm red. Implement `src/MarsTown.Colony/GameStatusSync.cs` over `StatusSync`, `StoreReader` and `StoreWriter`; green.

## Phase 13: `Implemented` as a status word (developer goal, 2026-12-16: make other repositories MarsTown-ready without bespoke changes)

Starcross writes `**Status**: Implemented` for 47 of its 56 specs; MarsTown shows them as Draft with a `status-unrecognized` warning. `Implemented` is a generic speckit word for a finished spec and is a synonym of `Built`. No code names Starcross.

- [x] T058 [US1] **Red**: add cases to `tests/MarsTown.Colony.Tests/Unit/SpecReaderTests.cs`: `**Status**: Implemented`, `**Status**: implemented (2026-11-02)` and `**Status**: Implemented; notes` give Planned with the raw text as `StatusLine.Text` and no warning code; `Implementedness` and `Not implemented` still give Draft with `status-unrecognized` (whole-word match, as for the other words); a `ColonyDeriver` scenario with one spec of each of Draft, Built and Implemented shows Planned for the last two with no warning and `status_text` verbatim. Run; confirm red because `Implemented` gives Draft with the warning (an assertion, not a missing member).
- [x] T059 [US1] Add `Implemented` to `PlannedWords` in `src/MarsTown.Colony/Sources/SpecReader.cs` and to the warning text in `ColonyDeriver.cs` ("not Draft, Planned, In progress, Built, Implemented or Done"); update research R2 and data-model `Feature.status` (the word list); run `tools/check.ps1 -Only MarsTown.Colony.Tests`; green. The spec status line of 003 is not changed by this task.
