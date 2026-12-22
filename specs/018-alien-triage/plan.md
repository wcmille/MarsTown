# Implementation Plan: Alien triage (018)

**Spec**: [spec.md](spec.md) | **Date**: 2026-12-22 | **Status of the spec**: Draft (clarified 2026-12-22; the developer moves it to Planned)

## Summary

Every alien gets a priority: high (1), medium (2), low (3) or unknown. Floyd gives it in the `bug_found` report (`detail.bugs[].priority`); the projection carries it; the colony JSON and the scene read it; the drawing scales the alien about its feet (high 1.4, low 0.7, medium and unknown 1.0) and fills an unknown alien dark green. Nothing else about aliens changes: states, order, the 12-shape cap, the count label and the sites keep their rules.

## Technical context

- C# on .NET, Windows only (constitution II). xUnit, fast and headless. No new project, no new package, no asset file.
- Touched projects: `MarsTown.Store` (one detail rule), `MarsTown.Aliens` (the priority on an alien, its JSON), `MarsTown.Scene` (reader, view record, drawing, tooltip), `MarsTown.Game.Tests` (candidates). Tests in `MarsTown.Store.Tests`, `MarsTown.Aliens.Tests`, `MarsTown.Scene.Tests`, `MarsTown.Game.Tests`.
- Base: this plan was written on main at `49050a0`. Floyd's fix of 2026-12-22 (agent names match without case; `StoreEventReader.IsFloyd`, commits `f995f04`, `5075d5c`) is not on this base. It edits the three agent compares at the top of `AlienProjector.Apply`; this feature edits `AlienProjector.BugFound`, so the merge should be clean. Build 018 after that fix lands, so that hook-reported `floyd` bug reports reach the projector at all.

## Constitution check

- I: it shows which bugs matter, as a game picture. Pass.
- II: Windows desktop, C#. Pass.
- III: every task starts with a failing test; the only code with no test of its own is none (the drawing is checked by scene tests, as 009's is).
- IV: Markdown first: the style guide `docs/style-guide/aliens.md` and the report template page gain the rules and their HTML mirrors are regenerated.

## Design

### The report field (FR-005, FR-006; research R1, R2)

- `bug_found` bugs gain an optional `priority`: a whole number 1, 2 or 3. In `DetailRules.BugFound` it is one more element rule next to `id`, `description` and `test` (rejected with the field named when it is not an integer or is outside 1 to 3). The rule applies to template version 2 only, as the other `bug_found` rules do; a version 1 `bug_found` keeps a free `detail` and the projector reads its `priority` softly (a bad value reads unknown, never an error).
- No new template version (the template only grows an optional key; old reports stay valid) and no schema bump (`PRAGMA user_version` stays 2): the C# validator runs the same rules as the trigger, so every report written through the tool is checked; an older store keeps its older trigger until it is next rebuilt, and it only lacks the extra check for a writer that bypasses the tool. The trigger SQL changes, so `TriggerSqlTests.RecordedSha256` is recorded again (the PR 6 and PR 8 precedent, with the reason written in the test).
- Documents that carry the field list change with it: `docs/colony-report-template.md`, `specs/002-colony-store/contracts/template-v2.md`, `report-template-v2.schema.json`, the CLI help text.

### The projection (FR-001, FR-006, FR-007, FR-010; research R3)

- `AlienPriority { Unknown, High, Medium, Low }` in `MarsTown.Aliens`, with `AlienNames.Of` for `unknown`, `high`, `medium`, `low`. `Alien` gains `Priority` (default `Unknown`, so existing constructions and tests compile); `Builder` gets it.
- `AlienProjector.BugFound` reads `priority` from each bug: 1 high, 2 medium, 3 low, anything else or missing unknown. A bug that names the test of an alien already fighting updates that alien's priority only when it gives one (the latest report that gives a priority wins; a later report with none leaves it). A failing-test alien (no Floyd report) is unknown.
- Priority never feeds a state transition, the order, the count, the listing of a site or its retirement (FR-007): a test compares two projections that differ only in priority and expects equal output apart from the `priority` keys.
- JSON: `AlienColony.ToJson` writes `priority` on each alien; `AlienShape` (the site layout) and its JSON carry `priority` on each shape. The layout order is unchanged: it stays state, then newest.

### The reader and the view (FR-010; research R3)

`AlienShapeView` gains `string Priority = "unknown"`; `ColonyReader.ReadAlienShape` reads `priority` and maps a missing or unrecognised value to `"unknown"`. An older colony JSON therefore reads as all unknown.

### The look (FR-002 to FR-004, FR-008, FR-011; research R4, R5)

- One new internal class `AlienLook` in `MarsTown.Scene`: `Scale(priority)` (high 1.4, low 0.7, medium and unknown 1.0) and `Unknown` (the one dark green; proposed `#2A7F3A`, to be approved on the candidate), the only places the factors and the green exist. `AlienDrawing` calls it; no other file mentions them.
- `AlienDrawing.Body` scales everything it draws for one alien about its feet: dome width and height (`BodyHalfWidth`, `BodyHeight`), the eyes, the antennae, the wound cross, the dead alien's flat ellipse, `xx` eyes and tick. The feet stay on the slot, so the grid, the slot spacing and Floyd's place are unchanged. Floyd's hit lines end at the scaled mid-height.
- Colors: for an unknown alien the body fill of open, wounded and dead is `AlienLook.Unknown`; high, medium and low keep today's `AlienOpen`, `AlienWounded` and `AlienDead`; the closed outline, the red disc, the white cross and the stale hatch are unchanged. Posture, marks and outline still tell the state (FR-008).
- Order of drawing stays back to front by slot, so a big alien in front overlaps the one behind it only at its feet; see the risk below.

### The tooltip (FR-009; research R6)

`AlienDrawing.Tooltip` appends ` · High (1)`, ` · Medium (2)`, ` · Low (3)` or ` · Unknown` to its existing "worktree · branch" text. No other text is drawn.

### Candidates and documents (FR-013)

- Every existing alien is unknown, so the seven approved alien images (`alien-12-of-20`, `alien-3-open`, `alien-five-states`, `alien-floyd-at-site`, `alien-one-site`, `alien-three-sites`, `alien-two-sites`) would change to dark green. An agent never edits an approved image, so the new renders go to `Golden/candidates/` with their tests skipped by name and the seven approved-image tests are skipped by name with the reason "018: awaiting approval"; Picard promotes the candidates over them on the developer's word (the image policy). New candidates show each priority and the 12-big and 12-small sites.
- `scene-pins.txt` (`aliens/alien`) is pinned by `SceneOutputPinTests`: it fails on purpose when the drawing changes, and is recorded again after the change is reviewed (the reason is written beside it).
- A mockup (`docs/mockups/2026-12-22/triage.html` and `triage.png`) shows the three sizes, the dark green, a grayscale strip and the hover text, before the developer approves the look.

## Risks and notes

- **Overlap in the grid (needs the developer's call).** Rows are 24 px apart and a high alien is 18 × 1.4 = 25.2 px tall, so a high alien in the front row touches the feet of a high alien behind it by 1.2 px; its antennae (7 px) and wound cross reach into the row behind. The test (T012) measures the dome bodies only and allows contact of at most 2 px; the antennae and cross are marks, not bodies. If the developer wants strictly none, the choices are a smaller high factor (1.33) or a wider row step, which moves existing aliens and so changes the approved images further. Recommended: accept contact of at most 2 px.
- **The wording "no approved golden image may change" (spec FR-013, SC-003)** cannot hold for the seven alien images, since every existing alien turns dark green by the developer's own rule. This plan changes the spec's wording to say the seven are re-approved candidates (see the spec's History).
- **Same bug twice.** An alien's identity is its test (or its event and index). "The same bug reported again" in US2 therefore means a report that names the test of an alien that is already fighting; a bug with no test makes a new alien, as in 009. The tests use the test-matched path.
- **Old stores keep the old trigger** (see the report field above). Reports through the tool are always checked.
- The dark green on the dark crater must stay readable: the candidate image and the grayscale strip are the check; the value is the developer's to approve.
- Floyd's own instructions (`.claude/agents/floyd.md`) should ask him to give a priority; that file is not edited by this feature (agents never edit agent files); the developer or Xavier does it.
