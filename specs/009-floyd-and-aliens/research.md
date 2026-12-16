# Research: Floyd and Aliens

All items are resolved. Items marked PROPOSAL need the developer's decision; each has a recommendation, and the plan follows the recommendation until told otherwise.

## R1 Aliens as a projection, not a table
- **Decision**: no `aliens` table. Floyd's reports, test results and closes are events; the current picture is a fold over them in `MarsTown.Aliens`.
- **Rationale**: FR-008 asks for stored events with a current picture from a shared view; feature 2 keeps events append-only and derives state. A fold gives the history for US4 and the time-lapse for free, and is testable in memory.
- **Alternatives**: SQL views over the events (rules like "latest test wins" and linking a dead alien to a new one are awkward in SQL, and a view would not be shared with the C# model); a separate alien table (violates append-only and derived state).

## R2 Template v2 in the store (PROPOSAL, cross-feature)
- **Settled by the reconciliation (2026-12-16)**: the rules below now live in the one consolidated v2, [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md), and 002's block "Template v2 (after T036)" builds them; this feature builds no store code. First-draft decision, kept for reasons: feature 2 left alien fields to a template v2; version 2 is accepted beside 1; `bug_found` gets required detail (`count`, `bugs`); new kinds `test_result` and `alien_closed`. The two new kinds and `bug_found` with detail are valid only in v2.
- **Rationale**: the store enforces the template with constraints (feature 2 R3), so malformed alien data is rejected for tool and direct inserts (US4 sc.2). Old v1 reports stay valid.
- **Recommendation**: accept. It edits feature 2's `schema.sql` and validator, which is code in progress under feature 2; build feature 2 first (the roadmap already does).
- **Alternatives**: keep aliens in free `detail` JSON with no checks (malformed data would be stored, FR-012 fails); a second database (breaks one store per repository).

## R3 Presence views ignore the new kinds (PROPOSAL, cross-feature)
- **Decision**: the latest-event-per-agent views of feature 2 skip kinds `test_result` and `alien_closed`.
- **Rationale**: a test result or a close is not the agent being at a place; without this, Floyd reporting a test would show as "on" something and the game's `alien_closed` events would need a fake agent to be silent.
- **Recommendation**: accept (small view change, tested in phase 2).
- **Alternatives**: report those events under an agent name and let presence show it (wrong picture).

## R4 One test_result event holds a batch
- **Decision**: `test_result` detail is `{source, outcome, results:[{test, result, bug?}]}`; `outcome` is `ok` or `unreadable` (unreadable has no results).
- **Rationale**: the game's run at Start new day covers many tests; one event per test would flood the store. The 64 KiB report limit still holds, so the game (feature 8) records the red tests and the green results for tests that have an active alien (`AlienColony.TrackedTests`), not every passing test.
- **Alternatives**: one event per test (thousands of rows a day).

## R5 Matching a Floyd bug to a test (spec moved this to the plan)
- **Decision**: by exact, case-sensitive full test name, within one worktree and branch. A bug may name its test when Floyd reports it, or get one later through a red result that carries the bug's id (A6). A failing test with an active alien of that name is the same alien; a failing test with none becomes a new alien from the test.
- **Rationale**: FR-007 says the name from Floyd's report is the match. A rename is a new test (spec Assumptions).
- **Alternatives**: fuzzy or file-based matching (spec rules it out).

## R6 What "a full sol" means for lost aliens (PROPOSAL)
- **Decision**: follow the spec's own wording: an open alien with no test is closed as lost at the first Start new day after it was reported, if the game's run of that day has no matching test.
- **Rationale**: US3 sc.6 says "for a full sol (until the next Start new day)".
- **Recommendation**: consider the stricter reading, closing only aliens that already survived one Start new day (a bug reported ten minutes before the day button would not be lost at once). The code keeps the rule in one method, so either is a one-line change. Needs the developer's choice.
- **Alternatives**: a clock time limit (the sol is the game's clock; feature 8).

## R7 Hand-off of Start new day (PROPOSAL, cross-feature)
- **Decision**: feature 8 builds the Start new day sequence and owns the game's test run. This feature supplies `LostAlienCloser.Close(...)`, and feature 8's sequence calls it after recording test results (008 contracts/ports.md, "Steps that later features join", records the run as a `test_result` event with agent `MarsTown`). Tracked tests come from `AlienColony.TrackedTests`.
- **Rationale**: the spec says feature 8 sets when failing-test aliens are current and closes lost aliens, but feature 8 does not depend on 009. So 009 supplies the closing rule and 008 calls it.
- **Recommendation**: accept; a task here adds the call once 008 exists. Feature 8's plan should name a list of "new day steps" that 009 joins.
- **Alternatives**: feature 8 imports 009 (reverses the dependency).

## R8 Drawing and golden images (needs developer approval)
- **Decision**: layout is headless (`AlienSiteLayout`): up to 12 shapes, order open, wounded, dead, closed (most recent first inside each), and a label with the exact number of open and wounded aliens. Shapes: open upright and filled, wounded tilted with a cross mark, dead lying flat, closed as an outline only; so grayscale tells them apart (FR-009). Test-sourced aliens in a stale state are hatched. Drawing code is added to feature 4's UI project.
- **Rationale**: constitution and Hodor rule: new UI needs an approved mockup first; golden images need the developer's approval.
- **Recommendation**: the developer approves a mockup of the attack site (3 aliens, then 12 with label 20) before the drawing task; the golden images are stored when approved.
- **Alternatives**: draw first, review later (breaks the mockup rule).

## R9 Test project and harness sharing
- **Decision**: `MarsTown.Aliens.Tests` links the feature 2 harness source files (`Harness/*.cs`) instead of referencing the other test project.
- **Rationale**: avoids a test-to-test project reference; feature 3 owns the common harness and may move it, and then the links change to a reference.
- **Alternatives**: put the tests in `MarsTown.Store.Tests` (mixes features).

## R10 Floyd's presence and expiry
- **Decision**: this feature derives Floyd's state (home, hunting, at the attack site); feature 5 decides how a silent agent expires and walks home. A hunt with no report that expires is shown home by feature 5.
- **Rationale**: one expiry rule (feature 5), no copy here.

## R11 Stored text is data
- **Decision**: bug descriptions and test names are shown as text only; never evaluated, run or used as paths (the same rule as feature 2 R10).
