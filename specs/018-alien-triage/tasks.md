---

description: "Tasks for Alien triage (feature 018)"
---

# Tasks: Alien triage

Draft: the developer moves the spec to Planned before any of this is built. Design: [plan.md](plan.md); the facts are in [research.md](research.md). Every code task is Red-Green: write the test, run it, see it fail for the right reason, then make it pass. All tests are headless and fast. Build after Floyd's agent-name fix (2026-12-22) is on main.

## Phase 1: Setup

- [x] T001 Baseline, no code: run `tools/check.ps1 -Only Store`, `-Only Aliens`, `-Only Scene` and note the counts; list the seven approved alien images and the `aliens/*` lines of `tests/MarsTown.Scene.Tests/Pins/scene-pins.txt` in the lesson or report.

## Phase 2: The report field (US2, FR-005, FR-006)

- [x] T002 [US2] Failing tests in `tests/MarsTown.Store.Tests/` (beside the bug_found rule tests): a version 2 `bug_found` with bug priorities 1, 2, 3 and none is accepted; 0, 4, 1.5, `"high"`, `true` and `null` are rejected with the reason naming `priority` and the colony unchanged (SC-004); a version 1 `bug_found` with any priority is accepted.
- [x] T003 [US2] Add the optional `priority` element rule (integer 1 to 3) to `DetailRules.BugFound` in `src/MarsTown.Store/Schema/DetailRules.cs`; regenerate `schema.sql`; record `TriggerSqlTests.RecordedSha256` again with the reason in its comment (first see it fail, then record). `user_version` stays 2.
- [x] T004 [US2] Failing test, then the text: the CLI help and `docs/colony-report-template.md`, `specs/002-colony-store/contracts/template-v2.md` and `report-template-v2.schema.json` name `detail.bugs[].priority` (a docs check or the existing schema test); copy the wording of [contracts/bug-found-priority.md](contracts/bug-found-priority.md).

## Phase 3: The projection (US2, FR-001, FR-006, FR-007, FR-010)

- [x] T005 [US2] Failing tests in `tests/MarsTown.Aliens.Tests/Floyd/ProjectorPriorityTests.cs`: a report with bugs 1, 2, 3 and none gives high, medium, low, unknown; a bad or text value reads unknown without an error; a version 1 report reads priority softly; a bug naming the test of an alien already fighting replaces its priority only when it gives one; a failing-test alien is unknown; an old report with no priority gives unknown.
- [x] T006 [US2] `AlienPriority` and `AlienNames.Of` in `src/MarsTown.Aliens`; `Alien.Priority` (default `Unknown`) and `Builder.Priority`; read it in `AlienProjector.BugFound`.
- [x] T007 [US2] Failing tests, then `AlienColony.ToJson` and `AlienShape.ToJson` (`src/MarsTown.Aliens/AlienSiteLayout.cs`): each alien and each shape carries `priority`; a pin test that two colonies differing only in priority give equal state, order, count label, site listing and retirement (FR-007, US4 sc.2 and 3), and that the shape order is still state then newest.

## Phase 4: The scene reads it (FR-010)

- [x] T008 Failing tests in `tests/MarsTown.Scene.Tests/ColonyReaderTests.cs` (or `AlienSiteTests.cs`): `aliens.sites[].shapes[].priority` of `high`, `medium`, `low`, `unknown` reads into `AlienShapeView.Priority`; missing and unrecognised words read `unknown`; the rest of the shape is unchanged.
- [x] T009 `AlienShapeView.Priority` (default `"unknown"`) in `src/MarsTown.Scene/AlienSiteView.cs` and `ColonyReader.ReadAlienShape`.

## Phase 5: The look (US1, US4, FR-002 to FR-004, FR-008, FR-011)

- [x] T010 [US1] Failing tests in `tests/MarsTown.Scene.Tests/AlienPriorityDrawingTests.cs`: from the dome polygon of an alien at the same slot, height and width ratios are high 1.4, low 0.7, medium and unknown 1.0 (feet unchanged); an unknown open, wounded and dead body is the one `AlienLook.Unknown` green and no other object uses it; high, medium and low keep today's colors; a closed alien keeps its outline; the factors and the green are defined only in `AlienLook` (a source-scan test that no other file in `src/MarsTown.Scene` holds `1.4`, `0.7` or the green literal).
- [x] T011 [US1] `AlienLook` (`Scale`, `Unknown`) in `src/MarsTown.Scene/AlienLook.cs`; scale `AlienDrawing.Body` about the feet (dome, eyes, antennae, wound cross, flat ellipse, `xx` and tick, stale hatch) and Floyd's hit lines to the scaled mid-height; unknown body fill.
- [ ] T012 [US4] Failing tests, then the fit: 12 high aliens at one site have all bodies inside the site's ground and pairwise body contact of at most 2 px (plan, Risks); one of each priority is ordered high > medium = unknown > low by size at all 8 views; a mix of states and priorities keeps the 009 slot order. If the developer decides the bound differently, only this task's number changes. Built 2026-12-22 except one case: domes touch by 1.0 px at all 8 views and every body stands on the ground, but twelve high dead bodies side by side touch by 2.7 px; that theory is skipped by name until the developer decides.
- [x] T013 [US1] Extend `AlienNotByColorAloneTests`: at each priority the four states still give four signatures; high, normal and low differ by size alone in a color-free signature (US1 sc.6).
- [x] T014 Re-record `aliens/alien` (and any other line that fails) in `tests/MarsTown.Scene.Tests/Pins/scene-pins.txt`: first run `SceneOutputPinTests` and see it fail for the new drawing only, review that no other object kind changed, then record, with the reason beside it.

## Phase 6: Hover (US3, FR-009)

- [x] T015 [US3] Failing tests, then `AlienDrawing.Tooltip` and the shape view: "worktree · branch · High (1)", "Medium (2)", "Low (3)", "Unknown"; no priority text on the map when nothing is hovered; a shape with no worktree reads just the priority.

## Phase 7: Whole folder and images (FR-013, SC-003)

- [x] T016 Failing end-to-end test in `tests/MarsTown.Game.Tests/FolderAlienTests.cs`: a Floyd report with priorities 1, 3 and none, stored through the real store in a fixture folder, reaches the scene as a big, a small and a normal dark green alien (US2, US1).
- [x] T017 Candidates in `tests/MarsTown.Game.Tests/Golden/candidates/`, their tests skipped by name: `triage-unknown`, `triage-three-sizes`, `triage-twelve-high`, `triage-twelve-low`, `triage-mixed-states`, and new renders of the seven approved scenes (`triage-alien-12-of-20`, `-3-open`, `-five-states`, `-floyd-at-site`, `-one-site`, `-three-sites`, `-two-sites`). Skip the seven approved-image tests in `AlienGoldenTests.cs` by name with the reason "018: awaiting approval of the triage candidates"; never edit an approved image. Picard promotes the candidates over them on the developer's word.

## Phase 8: Documents

- [x] T018 Mockup `docs/mockups/2026-12-22/triage.html` and `triage.png`: one site with a high, a medium, a low and an unknown alien in each state, the dark green, a grayscale strip and the hover text; drawn before T011 is judged by the developer.
- [x] T019 `docs/style-guide/aliens.md`: priority, the sizes, the dark green, the hover text and the grid contact bound; regenerate the HTML mirror; add the History line to the spec.
- [x] T020 Spec upkeep: amend FR-013 and SC-003 of `spec.md` to say that the seven approved alien images change by design and are re-approved as candidates (the plan's finding); add the plan's History line.

## Phase 9: Checks

- [x] T021 `tools/check.ps1`, `tools/tdd_check.ps1`, `node tools/check-md-links.mjs`, the slow tests of the changed projects; write the lesson file under `docs/lessons/<agent>/`.

Owed by the developer, not tasks: moving the spec to Planned; the mockup and the dark green value; re-approving the seven alien images; the 2 px contact bound (or a smaller high factor); accepting the feature; asking Floyd (his agent file) to give a priority in each bug of his reports.
