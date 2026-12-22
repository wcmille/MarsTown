# Research: Floyd and Aliens

Re-scoped 2026-12-16 against what is built (specs 001-006, 008, 010 and 012). Items marked PROPOSAL or QUESTION need the developer's decision; each has a recommendation, and the plan follows the recommendation until told otherwise.

## R0 Audit against what is built (2026-12-16)

Read-only check of `src/` and `tests/` at the merge of 012. Status: BUILT, PARTLY, NOT BUILT.

| 009 asks for | Status | Evidence |
|---|---|---|
| Template v2: `bug_found` detail (`count`, `bugs`), `test_result`, `alien_closed` | BUILT (002) | `DetailRules.cs` (`alien_closed` `alien`, `reason` lost), `ReportTemplate.cs`, `schema.sql` triggers; `tests/MarsTown.Store.Tests/Scenarios/TemplateV2/RecordKindTests.cs`, `Constraints/TemplateV2/RecordKindInsertTests.cs` |
| Presence views skip `test_result` and `alien_closed` | BUILT (002) | `ReportTemplate.NonPresenceKinds`, `schema.sql` views, `TemplateV2/ViewTests.cs` |
| Template v2 documentation (`marstown --help`, `docs/colony-report-template.md`) | BUILT (002) | `HelpText.cs`, `DocumentationV2Tests.cs`, `docs/colony-report-template.md` |
| Reserved agent `MarsTown`, actor `commander` for the game's events | BUILT (002, 003) | `ReservedNames.cs`, `ActorAndNarrationTests.cs` |
| Place type `alien-attack-site`; object kind `alien` | BUILT (003) | `PlaceTypes.cs`, `ObjectKinds.cs`, `RegistryTests.cs`; `alien` is registered but nothing derives it |
| Floyd's workplace `alien-attack-site` | BUILT (003, 005) | `docs/Agent_Workplaces.md`; `ArrivalScenarios.cs` (Floyd's `bug_found` at the site) |
| Colony contributor hook for the alien objects and a section | BUILT (003) | `IColonyContributor`, `ColonyExtensions.AddObject`; precedents `CarolContributor`, `DeskContributor`, `PresenceContributor` |
| Presence puts Floyd at `alien-attack-site` | PARTLY (005) | `ColonyPlaceDirectory` resolves any registry type to a place id; test fakes still say "not on the map yet" for the site (`Presence/Fakes.cs`); nothing derives a hunt state |
| Floyd drawn at the site | NOT BUILT | `SceneBuilder.Presence.cs`: any place that is not a construction-site building leaves the figure at its house; 004 contract "colony-input.md" says so; the walk ends are building or house only |
| Alien site ground or placeholder in the scene | NOT BUILT | no `AlienSite` in `src/MarsTown.Scene`; `Layout.cs` has `FarmTile` and `DataCoreTile` but no site tile; `SampleSheet.LaterFeatureKinds` lists `alien` as a kind a later feature draws. 004 spec: "alien site ... not drawn here" |
| Ticker verbs | PARTLY (004) | `Ticker.Verbs` has `bug_found` ("found a bug"); `test_result` and `alien_closed` fall to "reported test_result" and "reported alien_closed" |
| Game's test run at Start new day | BUILT (008) | `NewDay.RunTestsAsync`, `FastTestRunner`, `TrxParser`; `Us2TestResultsTests` |
| Game records the run as `test_result` (agent `MarsTown`, `sol`, `outcome`) | PARTLY (008) | `NewDay.RecordTestResult` and `StoreGameEvents.RecordTestResult`; keeps only tests in `ITrackedTests` (`tests.Tests.Where(t => tracked.Contains(t.Name))`), so a red test with no alien is never recorded (R13) |
| `ITrackedTests` and `ILostAlienCloser` ports and the call order | BUILT (008) | `Ports.cs`; `NewDay.CloseLostAliens`; `LostAlienCloserTests` (fakes): one call per good day, none on a failed day or refusal, a throw is a message |
| Adapters to 009 (`LostAlienCloserAdapter`, a tracked-tests adapter) | NOT BUILT | 008 T037 open, "BLOCKED on 009"; no `LostAlienCloserAdapter.cs`; no adapter for `ITrackedTests` |
| Registering the contributor in the game | NOT BUILT | `FolderSource` registers only `PresenceContributor`; Carol's registration is 010 T044 |
| Projection into aliens, hunt state, layout, closer, drawing, golden images | NOT BUILT | no `MarsTown.Aliens` project; nothing under `tests/` for aliens |
| Alien mockup | PARTLY | the approved concept board `docs/mockups/2026-12-16/colony.png` shows the site (a crater, an open and a wounded alien, a label "Alien site · 3 bugs found, 1 wounded", Floyd). No board shows dead, closed, stale, the cap of 12 with a label, or the grayscale rule. `docs/style-guide/aliens.md` is an empty stub |

Dropped as work: every store task (the old Phase 2), the private store scenarios (they are 002's), the alien kind and place type, the Start new day sequence and test run, the old plan's own `schema.sql` edits.

## R1 Aliens as a projection, not a table
- **Decision**: no `aliens` table. Floyd's reports, test results and closes are events; the current picture is a fold over them in `MarsTown.Aliens`.
- **Rationale**: FR-008 asks for stored events with a current picture from a shared view; feature 2 keeps events append-only and derives state. A fold gives the history for US4 and the time-lapse (013) for free, and is testable in memory. 010 does the same for Carol's list.
- **Alternatives**: SQL views (rules like "latest test wins" are awkward in SQL and not shared with C#); a separate alien table (violates append-only and derived state).

## R2 Template v2 (settled, built)
- **Settled**: the rules live in [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md) and are built and accepted. This feature builds no store code and has no store gate. The first draft's R2 and R3 proposals are closed.
- **Check to keep**: a small scenario through the real store proves that the alien reader sees what 002 stores (US4), but it adds no store rule.

## R3 Presence views ignore the new kinds (settled, built)
- 002 built it. Nothing here.

## R4 One test_result event holds a batch
- **Decision**: `test_result` detail is `{source, outcome, sol?, results:[{test, result, bug?}]}`; `outcome` is `ok` or `unreadable` (unreadable has no results). That is the stored shape (template v2 4.2), and 008 writes it.
- **Rationale**: the game's run covers many tests; one event per test would flood the store. The 64 KiB report limit holds, so the game records every red test and the green results only for tests with an active alien (R13).
- **Alternatives**: one event per test (thousands of rows a day).

## R5 Matching a Floyd bug to a test
- **Decision**: by exact, case-sensitive full test name, within one worktree and branch. A bug may name its test when Floyd reports it, or get one later through a red result that carries the bug's id (A6). A failing test with an active alien of that name is the same alien; a failing test with none becomes a new alien from the test.
- **Rationale**: FR-007. A rename is a new test (spec Assumptions).
- **Which name 008 gives**: `TrxParser` yields the test name as the TRX reports it (fully qualified `Namespace.Class.Method`). Floyd must report the same full name; the plan adds a test with a name taken from `TrxParser`'s output so the two meet (task T015, `TestNameTests`).

## R6 What "a full sol" means for lost aliens (PROPOSAL)
- **Decision**: follow the spec's own wording: an open alien with no test is closed as lost at the first Start new day after it was reported, if the game's run of that day has no matching test.
- **Recommendation**: consider the stricter reading, closing only aliens that already survived one Start new day (an alien reported ten minutes before the button would not be lost at once). The code keeps the rule in one method, so either is a one-line change. Needs the developer's choice; the plan builds the spec's wording.

## R7 Hand-off with Start new day (built on 008's side)
- **Built**: 008 owns the sequence and calls the ports after recording the run (`NewDay.cs`).
- **Mismatch to fix**: 008's ports are `ITrackedTests.TrackedTests()` and `ILostAlienCloser.Close()` with no store argument; the old contract here said `LostAlienCloser.Close(ColonyStore store)`. Decision: `LostAlienCloser` takes the store in its constructor, and 008's adapters (in `MarsTown.Farm/Adapters`, as 008 T037 names) hold it and call it. `MarsTown.Aliens` must not reference `MarsTown.Farm`; `MarsTown.Farm` references `MarsTown.Aliens` for the adapters (a one-way reference).
- **Alternative**: put the adapters in `MarsTown.Game` (composition root) so Farm stays free of Aliens. Recommended if the reference from Farm to Aliens is not wanted: 008 T037 named Farm, so the plan follows it and flags the choice (D8).
- **Who is the actor**: the closer writes `alien_closed` with actor `commander` and agent `MarsTown` (template v2 5); the gate was already checked by `NewDay`.

## R8 Drawing and golden images (needs developer approval)
- **Layout is headless** (`AlienSiteLayout` in `MarsTown.Aliens`): up to 12 shapes, order open, wounded, dead, closed (newest first inside each), and a count label with the exact number of open and wounded aliens. The shapes are in the colony JSON (a contributor section), and `MarsTown.Scene` draws them, as 012 did for stakes and flags.
- **Postures**: open upright and filled, wounded tilted with a cross mark, dead lying flat, closed as an outline only, stale hatched (the hatch code exists: `Hatch.cs`). Grayscale tells them apart (FR-009).
- **Mockups**: the concept board `colony.png` (approved 2026-12-16 as a concept; it covers the idea of the site, an open and a wounded alien and a label) exists. A new detail board is needed before any drawing task, as for 010 T034 and 012 T018: all five states at 3 and at 12 shapes with label 20, the hatched stale alien, Floyd at the site (idle, under attack, going home), and a grayscale strip. Without it the drawing tasks stop.
- **Golden images**: new renders go to `tests/MarsTown.Game.Tests/Golden/candidates/` with the test skipped until the developer approves each image individually (the 004, 008 and 012 rule). The site is drawn only when an alien exists or Floyd is out (R15), so no existing golden image changes.

## R9 Test project and harness sharing
- **Decision**: `MarsTown.Aliens.Tests` links the harness files `FixtureRepo.cs`, `JsonAssert.cs` and `TestClock.cs` from `MarsTown.Store.Tests`, as `MarsTown.Carol.Tests` and `MarsTown.Farm.Tests` do (003 research R13). No test-to-test project reference.

## R10 Floyd's presence and expiry
- **Decision**: this feature derives Floyd's hunt state (home, hunting, at the site); feature 5 decides how a silent agent expires and walks home, and a hunt with no report that expires is shown home by 005. The scene draws Floyd from 005's presence row (place `alien-attack-site`, animation) and not from the alien projection, so there is one source for where he stands.
- **Consequence**: the hunt state is used for the site's "attack" posture and the label, not to place Floyd.

## R11 Stored text is data
- **Decision**: bug descriptions and test names are shown as text only; never evaluated, run or used as paths (the same rule as 002 R10).

## R12 Floyd must report (QUESTION for the developer)
- **Finding**: `docs/Agent_Project.md` tells every agent to report `started`, `progress` and `done` through `marstown report`, and `docs/colony-report-template.md` defines `bug_found` with count and bugs and `test_result`. `.claude/agents/floyd.md` does not tell Floyd to report `bug_found` or `test_result`, or to name the test of each bug. Without that no alien ever appears from Floyd.
- **Recommendation**: the developer (or Xavier, with approval) adds three lines to Floyd's definition: send `bug_found` v2 with `detail.count` and `detail.bugs` (with `test` once known), send `test_result` red then green for each bug, and use the full test name. This feature does not edit `.claude/agents/*.md`. A short note in `docs/Agent_Project.md` "Report to the colony" can say the same (task T036, docs only; built).

## R13 The game must record red tests that have no alien yet (cross-feature edit, PROPOSAL)
- **Finding**: US3 sc.1 and FR-006 need a failing test with no Floyd report to become an alien at Start new day. 008 as built records only tests in `ITrackedTests`. A new red test is not tracked, so it never reaches the store, and its alien never appears.
- **Decision**: change 008's `NewDay.RecordTestResult` to record every red result plus the green results of tracked tests. The event stays small (red tests are few; greens only for tracked ones) and within the 64 KiB limit; a cap with a message handles a run with thousands of reds (tasks T018-T019; built: 200 results, names over 256 characters left out).
- **Recommendation**: accept. It changes a built, accepted feature (008 data-model "results limited to tests with an active alien", 008 ports.md); the edit is small and test-first in 008's tests. Alternative: leave 008 and show only aliens from Floyd's reports, which drops US3 sc.1.

## R14 Floyd drawn at the site: a scene extension (QUESTION)
- **Finding**: `SceneBuilder.Presence.cs` places a presence row only at a construction-site building or at the house; `WalkEnds` knows only buildings and houses. So Floyd (and later Wright at the farm, Carol at the trash area) is never drawn away from his house.
- **Decision**: add one place spot to the scene for the alien site (a tile, `Layout.AlienSiteTile`, and a standing spot in the site) and let a standing or walking figure use it. The change is limited to the alien site; the farm and trash area stay as they are (their features add their own). Needs the site's tile (D2) and the detail mockup (D1) first.

## R15 When the site is drawn
- **Decision**: only while an alien exists, or Floyd's hunt state is Hunting or AtSite. An empty colony, and every approved golden image, stay unchanged (as the farm is drawn only when it has data). Alternative: always draw the site's ground; it would change all approved images and every one would need approval again (the 012 situation).

## R16 One colony JSON section
- **Decision**: a `MarsTown.Aliens` contributor adds a top-level `aliens` key (counts, Floyd's state, the shapes) and `alien` map objects in place `alien-attack-site` through the 003 hook, as `CarolContributor` adds `trash_pile`. `MarsTown.Scene.ColonyReader` reads the key into `ColonyView` (an `AlienSiteView`), as 004 reads other sections, and ignores it when absent or malformed. The game registers the contributor in `FolderSource` beside `PresenceContributor` (and Carol's, when 010 T044 does). See [contracts/aliens-colony-json.md](contracts/aliens-colony-json.md).
- **Why not a layer like the farm**: the farm comes from a snapshot file and a separate call; aliens come from the same store the game already reads, and the contributor makes the colony JSON the one source (golden tests need only a JSON fixture).

## R17 One attack site per Floyd (developer decision 2026-12-16, amended)
- **Decision**: several Floyds work like several Hodors. 005 keeps one presence row per agent and worktree path (path compared ignoring case; a row's label is "Agent (branch)" when an agent has more than one row; rows are ordered by agent name, then path, ordinal), and 003 draws one house per named agent. So one Floyd is one worktree path; the branch is a label; all Floyds share one house and the name Floyd. Each gets a site; sites are ordered by worktree path, the order 005 uses, and site k is at tile (15, 5k): 4 by 4 tiles and a 1 tile gap, down and left (a larger ty is down and left on screen: x = (tx - ty) x 32, y = (tx + ty) x 16). The first tile (15, 0) is still the developer's call (D2).
- **Finding**: the store gives it: every alien already carries `WorktreePath` and `Branch` (FR-011) and each Floyd `started`, `done` and `bug_found` row carries the same. Only `AlienColony.Floyd` (a single state) and the single layout are global today; the projector and layout change, the closer does not (it acts on the store's own worktree). Nothing in 002, 003, 004 or 005 changes: the place type `alien-attack-site` and the presence place id stay one; the scene maps a Floyd's presence row to his site by the worktree path (the scene's `PresenceView` reads two more fields, `worktree_path` and `branch`, which 005 already writes).
- **Alternatives**: (a) key by path and branch (FR-011 words): a branch switch in one worktree would make a second site; rejected, 005 groups by path. (b) Order by first appearance: sites never move when a new worktree appears, but it differs from 005's order and needs the first event of every site; the cost of path order is that a new path sorting earlier moves later sites one tile. Choose by the developer (D12). (c) A place id per site in 005 (`alien-attack-site:<index>`): needs 005 to know the aliens; rejected.
- **Cap and retire**: 6 sites (the last sites sit 25 tiles down the ty axis; more is not readable) with a "+N more sites" label on the sixth (D10). A site with only dead or closed aliens and Floyd home is retired at once (D11, amended 2026-12-22 by the developer, replacing "after the next Start new day"); without a rule dead aliens would keep every old worktree's site forever. The dead and closed bodies stay in `AlienColony.Aliens` and the history.
- **Ticker (004)**: lines come from presence rows and are labeled "Floyd (branch)" already; no change. The `test_result` and `alien_closed` verbs (T026) are unchanged.

## R18 A dead alien's body leaves when its fix is on main (developer decision 2026-12-16, PROPOSAL)

Developer: "bug bodies disappear when those bugs have been committed to main"; then: not all the aliens, only the ones associated with check-ins to main. So the rule is per alien and tied to that alien's own fix.

- **What git facts exist**: 003's `GitReader` reads worktrees, branches with tips, the default branch (`main`, else `master`) and `git branch --merged <default>`; Carol (010) adds `GitFacts.IsInDefault(folder, default, head)` = `git merge-base --is-ancestor`. The store events carry worktree path and branch but no commit; `test_result` results carry no commit today.
- **Rejected: branch merged into main** (`Merged` set): a fresh Floyd branch cut from main has its tip on main at once, so every body would vanish the moment it died; and one merged branch would hide every dead alien of that branch, not each one's own fix.
- **Rejected: time guard** (branch tip newer than the green event): depends on clocks and rebases, not on the fix.
- **Chosen**: the green `test_result` that kills an alien carries an optional `commit` (`detail.results[].commit`, hex, 7 to 64 characters, only with `green`), the commit that holds the fix. Floyd commits the fix, then reports the green with `git rev-parse HEAD`. The projector stores it on the alien (`Alien.FixCommit`, null when absent). A dead alien is hidden when `git merge-base --is-ancestor <commit> main` succeeds (exit 0); anything else (exit 1, an unknown commit after a rebase, main missing, git failing) keeps the body.
- **Why a commit is needed**: an alien carries a worktree path and branch, not a fix. The fix is committed on that branch after the red, and the tip moves on with later fixes, so only a commit named by that alien's own green says which fix it is. Floyd already writes the green report, so it costs one field.
- **Squash and rebase merges**: the commit is then not an ancestor of main; the body stays in the data and, while the site has an open or wounded alien, on the map; a site with none is retired at once (D11). Accepted; the project merges, it does not squash. Alternative for later: compare patch ids.
- **The game's own run**: its green results (008, a test with an active alien that went green) can carry the `commit` too: HEAD of the folder it ran in, written only when that folder is clean (`git status --porcelain` empty), else omitted. Optional edit to 008's adapter (T067, D14); without it, an alien killed by the game's run alone keeps its body until its site retires.
- **Port**: `IMainHistory` in `MarsTown.Aliens` with one method taking the distinct fix commits of the dead aliens and returning the subset on main, or null when main cannot be read. The contributor calls it only when a dead alien has a commit, so a colony with none runs no git. Fake in the fast tests (no real git). The real `GitMainHistory(folder)` runs `git merge-base --is-ancestor <commit> main|master` through `GitReader.Run` (read-only), refuses a commit that is not hex before it reaches git, and remembers the commits found on main (once on main, always on main), so a later read asks about the unmerged ones only. A slow test builds a temp repo for it.
- **Where it applies**: the projector is pure and gets the set of landed commits as an optional argument (`Project(rows, landed)`); with it, dead aliens whose `FixCommit` is in the set stay in `AlienColony.Aliens` (the history, the JSON `ToJson`) but are left out when the sites are listed, so they have no shape, take no slot, and a site left with no open or wounded alien is not listed (the retire rule, D11: no open or wounded alien at the site and Floyd home means not listed). Open, wounded and closed aliens never have a commit and are never hidden.
- **Count label**: unchanged; dead aliens are not counted. A site with active aliens keeps its label.
- **Wounded and open aliens, stale**: untouched (they have no fix). Stale marks only failing-test aliens that are active.
- **Unreadable main**: the contributor treats a null or a thrown error as "none landed"; no section change, no warning.
- **Mockup**: not needed. Nothing new is drawn; a body simply is not in the shapes. The style guide gets one line (T069).
- **Goldens**: none changes. The seven candidates (now approved) draw dead bodies only in the five-states fixture, built from the colony JSON with no commit, so no body is hidden there; the fast tests use fakes. A new golden is not needed: the mixed case is a scene test on primitives.
- **Built tests that change**: any test that builds an `Alien` or calls `AlienSites.List` by its constructor or signature (a new last member with a default, so most compile as they are): `AlienProjectorTests`, `AlienSiteLayoutTests`, `LostAlienTests` if they use the constructor; `ContributorTests` gain a constructor argument with a default (no change needed). 002's `ReportValidator` tests gain cases; a test that pins "`commit` is an unknown result field" (if one exists) is changed on purpose by T059.
