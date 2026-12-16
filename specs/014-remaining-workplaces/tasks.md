---

description: "Task list for Remaining Workplaces (feature 014)"
---

# Tasks: Remaining Workplaces

**Input**: Design documents from `specs/014-remaining-workplaces/` (plan.md, spec.md, research.md, data-model.md, contracts/workplace-data.md, quickstart.md)

**Tests**: REQUIRED (constitution III, spec FR-009). Every code task is preceded by its test task and a "run, see red for the right reason" step. Run with `powershell -NoProfile -File tools/check.ps1 -Only <test project>`. A test that passes at once because feature 5 or 6 already does the work is strengthened by breaking the rule on purpose (see red), then reverting.

**Blocked until**: features 2, 3, 4, 5, 6 and 8 are built (see plan, "Interfaces assumed"). Do not start before T001 passes.

**Organization**: Grouped by user story in the plan's Red-Green order. Data-model field citations are to `data-model.md`.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Reconcile the plan with the built features 2 to 6 and 8: confirm project names and paths (`src/MarsTown.Colony`, `src/MarsTown.App`, test projects), the place registry entry type, beacon kind registry, colony JSON key names, warning codes of feature 5, and 4's golden-image tool; edit plan.md "Source Code" and `contracts/workplace-data.md` where names differ. If a needed interface does not exist, stop and report.
- [ ] T002 [P] Confirm `powershell -NoProfile -File tools/check.ps1` builds clean and the fast suite is green before any change.

## Phase 2: Foundational (new report kinds, template v2; proposal P1 accepted)

**Gate**: do T003 onward only if the developer accepted P1 in research.md R3. If P1 was changed, redo this phase to the accepted shape.

- [ ] T003 Write failing tests in `tests/MarsTown.Store.Tests/Constraints/WorkplaceKindsTests.cs`: a v2 report of kind `suggestion`, `finding` and `resolved` is stored; invalid ones are rejected naming the problem (missing or blank `detail.id`/`detail.title` per data-model.md `suggestion.detail.id`, `suggestion.detail.title`; `finding.detail.needs_decision` not boolean; `resolved.detail.ref` missing); the same cases through a direct SQL insert; a v1 report with these kinds is rejected.
- [ ] T004 Run T003; confirm each fails because the kinds are unknown (rejected as unknown kind), not because of a compile error.
- [ ] T005 Add template v2 with the three kinds and their detail rules to `src/MarsTown.Store/ReportValidator.cs` and the schema/triggers (data-model.md `suggestion.detail.id`, `suggestion.detail.title`, `finding.detail.id`, `finding.detail.title`, `finding.detail.needs_decision`, `resolved.detail.ref`), and add `2` to `template_versions`; if feature 9 already created v2, add to it. T003 green.
- [ ] T006 [P] Write the failing doc test (every kind and field in the validator appears in `docs/colony-report-template.md`), run it red, then document the three kinds in `docs/colony-report-template.md`; green.

## Phase 3: User Story 1 - See Scrooge, Xavier and Wright at work (P1)

**Goal**: three new places in the registry; agents stand there while their reports are current.

**Independent test**: scenario files in `tests/MarsTown.Colony.Tests/Scenarios/Workplaces/` with fixture agent definitions, event script and expected colony JSON.

- [ ] T007 [US1] Add fixture agent definitions (Scrooge `audit_office`; Xavier `review_office`; Wright `farm, architecture_office`) under `tests/MarsTown.Colony.Tests/Scenarios/Workplaces/fixtures/agents/`, valid frontmatter with a `Workplace:` line.
- [ ] T008 [US1] Write failing scenario tests in `tests/MarsTown.Colony.Tests/Scenarios/Workplaces/WorkplaceScenarioTests.cs` plus expected JSON: US1.1 (Scrooge at his place), US1.2 (expiry with test clock, 29:59 on and 30:00 home asleep), US1.3 (Xavier), US1.4 (Wright architecture, then farm), US1.5 (type not in the `Workplace:` line: stays home, warning `workplace_not_listed`), and a registry test that the registry lists the three types beside the existing ones (spec US3.2, SC-002).
- [ ] T009 [US1] Run T008; confirm red because the place types are not in the registry (the unknown-type warning appears instead of the place), not because a file is missing.
- [ ] T010 [US1] Add the three registry entries with label, shape id, and layout slots (research R1, R2; data-model.md `Workplace type.name`, `Workplace type.label`, `Workplace type.shape`) in `src/MarsTown.Colony/Places/WorkplaceTypes.cs` and register them; T008 green. Scenarios that already pass (US1.2, US1.5 depend on 5) are strengthened: break 5's expiry or listed-type check on purpose, see red, revert.
- [ ] T011 [US1] Write the failing golden-image check for US1.6 in `tests/MarsTown.Colony.Tests/Golden/` (scene with the three agents at work, using 4's golden tool); run it red (no shapes drawn).
- [ ] T012 [US1] Implement labeled shapes by code in `src/MarsTown.App/Drawing/WorkplaceShapes.cs` (rectangle AUDIT OFFICE, hexagon REVIEW OFFICE, trapezoid ARCHITECTURE OFFICE, label text, research R9); make the candidate image.
- [ ] T013 [US1] GATE: the developer approves the candidate golden image `Golden/workplaces-at-work.png` (Hodor's UI rule); only then commit it as golden; T011 green. Without approval, report and leave T011 red.

## Phase 4: User Story 2 - Findings and suggestions are visible (P2)

**Goal**: Xavier beacons, Scrooge findings at his place, Scrooge decision beacon.

**Independent test**: fixture repo with recorded suggestion, finding and resolved events; expected colony JSON lists the beacons and place findings.

- [ ] T014 [US2] Write failing scenario tests and expected JSON: US2.1 (two suggestions give one `xavier_suggestion` beacon, count 2, label "Xavier: 2"), US2.2 (a `resolved` event removes one), US2.3 (finding without decision: listed in `audit_office.findings`, no beacon), US2.4 (finding with `needs_decision`: listed and one labeled `scrooge_finding` beacon); also edge cases: `resolved` naming no open item is ignored, repeated `id` is one item, resolving a decision finding clears both list entry and beacon, report text with markup shown as data (contracts/workplace-data.md).
- [ ] T015 [US2] Run T014; confirm red because no beacon kind or findings list exists.
- [ ] T016 [US2] Implement open-item derivation from events (research R4; data-model.md Open item) in `src/MarsTown.Colony/Places/PlaceFindings.cs`.
- [ ] T017 [US2] Register beacon kinds `xavier_suggestion` and `scrooge_finding` with 6's registry in `src/MarsTown.Colony/Beacons/WorkplaceBeacons.cs` (research R6); wire `findings` into the `audit_office` place JSON; T014 green.
- [ ] T018 [US2] Write failing golden/drawing test, run red, then draw the finding count tag, "!" and "decision" mark at the audit office and the beacon labels at the colony center in `src/MarsTown.App/Drawing/WorkplaceShapes.cs`; the developer approves the candidate image as in T013; green. Includes SC-004 check: a test that the beacon label text names Xavier or Scrooge and the count.

## Phase 5: User Story 3 - Unknown workplace falls back safely (P3)

**Goal**: made-up workplace type never errors.

- [ ] T019 [US3] Add fixture agent with workplace `moon_base` and write scenario tests: US3.1 (reports starting work, stays at house, warning `unknown_workplace_type` lists the type, no error), plus an agent whose place kind exists in the registry but is not built (spec Edge Case) and report text treated as data; run; if green at once, strengthen by breaking 5's fallback on purpose, see red, revert.
- [ ] T020 [US3] Fix any gap found by T019 in `src/MarsTown.Colony/Places/WorkplaceTypes.cs` (no change expected: feature 5 owns the fallback); if a change in 5's code is needed, report it instead of editing it.

## Phase 6: Polish

- [ ] T021 Run `powershell -NoProfile -File tools/check.ps1` (build -warnaserror, format check, fast suite) and `powershell -NoProfile -File tools/tdd_check.ps1`; fix findings.
- [ ] T022 [P] Run `node tools/check-md-links.mjs specs/014-remaining-workplaces docs`.
- [ ] T023 [P] Update the place and report kind documentation in the Markdown trees (`docs/`) so the three places and three kinds are described (constitution IV).

## Dependencies and order

- T001, T002 first. Phase 2 before Phases 3 to 5 (Phase 4 needs the kinds). Phase 3 and Phase 5 need only the registry (T010).
- Parallel: T002 with T001; T006 with T005 (different files); T022 with T023.
- Within a phase the order is test, run red, code, green.

## Implementation strategy

MVP is Phase 1 to 3 (places and presence). Phase 2 can be built beside it since Phase 3 needs no new kinds. Stop at any gate (T013, T018) that needs the developer.
