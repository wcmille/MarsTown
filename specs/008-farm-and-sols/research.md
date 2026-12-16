# Research: Farm and Sols

No item is left as NEEDS CLARIFICATION. Items marked PROPOSAL need the developer's decision; the recommendation is what the plan assumes.

## R1 Reading CodeMetrics
- **Decision**: Parse the Markdown tables of `summary.md` and `hotspots.md` with a small hand-written reader (split on `|`, header row names the columns, `n/a` and blanks mean no figure).
- **Rationale**: The spec says the game reads Markdown, never HTML. The format is documented in the CodeMetrics README and seen in real reports (header "Run <date>, commit `<hash>`", the "N commits before this commit" line with a STALE flag, the hotspots table, the "Not measured" table).
- **Alternatives**: Read `code_metrics_cache.json` (private to the tool, can change); parse HTML (forbidden by the spec).
- **Limit**: `hotspots.md` lists only the 40 riskiest files. The farm therefore shows those 40 plus the not-measured files that report lists (top-N). Anything else is not on the farm. PROPOSAL P1 (below).

## R2 Treemap algorithm
- **Decision**: Squarified treemap (Bruls, Huizing, van Wijk), deterministic: sort by weight descending then path; no randomness.
- **Rationale**: Gives near-square plots, which read well as greenhouses, and is a short algorithm (about 60 lines). Same input gives the same layout (SC-001).
- **Alternatives**: Slice-and-dice (long thin plots); a third-party package (a download, not needed).

## R3 Drawing: headless draw list
- **Decision**: The library produces a draw list (rectangles, lines, triangles, each with a fill color and a pattern name) and does not touch MonoGame. Healthy plot: green panes with crop rows (upright lines with leaf triangles). Struggling: yellow-green panes with sparse crops. Broken: red panes with weed triangles and diagonal crack lines. Not measured: gray with a "not measured" label and no crops.
- **Rationale**: Keeps the logic testable without a window; FR-004 and SC-004 are tested on the draw list (a different set of shapes per state, and a grayscale rendering where healthy and broken differ by shape), then once by golden image through feature 4's renderer.
- **Alternatives**: Draw directly with MonoGame (untestable without a GPU window; feature 4 already renders to PNG headless).

## R4 Game test run
- **Decision**: `dotnet test --filter "Category!=Slow"` with a TRX logger; the TRX XML (`UnitTestResult` elements, `testName`, `outcome`) is parsed into red or green per test; `Passed` is green and `Failed` is red; other outcomes are ignored.
- **Rationale**: TRX is stable and parsing it needs no package. The same filter is the project's documented fast suite.
- **Alternatives**: Parse console output (fragile); `--blame`/JSON loggers (extra packages).

## R5 Where game events and the stale marker live
- **Decision**: Record each Start new day outcome as an event in the store with template v1 only: actor `commander`, agent `MarsTown` (reserved name for the game itself), `place_type` `farm`, kind `progress` for each outcome and `narration` for the message line shown in the ticker; `detail` holds `{"event":"new_day_ok"|"new_day_failed", "sol":N,"reason":"..."}`. The farm's stale mark is derived: the latest `new_day_*` event is `new_day_failed`, or the report is stale by flag or age (plan). No private state file.
- **Rationale**: Feature 2 says new kinds need a new template version; free `detail` and existing kinds avoid changing it. The sol counter itself comes from the snapshot files, not events, as the spec requires (FR-013).
- **Open point (PROPOSAL P2)**: feature 3 lists agents with reports but no definition file as unknown with a warning. Feature 3 must treat `MarsTown` as a reserved game name (no warning, no house). Recommendation: accept.

## R6 Snapshot path and format
- **Decision**: `snapshots/sol-0001.json` (four digits, zero padded) at the repository root; JSON with `snapshot_version`, `sol`, `date`, `model_version`, `colony`, `farm`, `tests`, `gone_files`. Details in [contracts/snapshot-v1.md](contracts/snapshot-v1.md). Written to a temp file in the same folder and moved into place, so a failed write never leaves a half file and the day does not advance.
- **Rationale**: A plain, visible folder; easy for Picard to commit and for feature 13 to read. PROPOSAL P3: the folder name `snapshots` at the root (rather than under `docs/` or `.specify/`). Recommendation: accept; the constant is `FarmSettings.SnapshotFolder`.
- **Alternatives**: Under `docs/` (the Markdown trees are definitive documentation, snapshots are data); in the store (snapshots must be git-trackable by Picard, and the database is inside `.git`).

## R7 Sol counter across worktrees
- **Decision**: Counter = highest sol in the main checkout's `snapshots`. The next number to write = max(main checkout, this worktree) + 1, and the file is written to the current worktree's folder.
- **Rationale**: Spec FR-013 and US4.4 say the counter follows the main checkout. But a worktree that has written sol 6 (uncommitted, not yet in the main checkout) would otherwise write sol 6 again and overwrite it on the next day. The extra max changes no spec scenario (US4.4: main 1 to 5, worktree 1 to 3 gives 5) and prevents the overwrite.
- **PROPOSAL P4** (a small reading of the spec the developer may want to see): recommendation: accept.
- **Alternatives**: Write into the main checkout's folder (the game would edit another worktree's files); strictly the main counter (overwrites).

## R8 Staleness limits
- **Decision**: 7 days or the report's own STALE flag (30 commits), plus the failed-run mark. PROPOSAL P5: the 7-day limit is a guess; the developer may prefer another number. Recommendation: accept; it is one constant.

## R9 CodeMetrics options
- **Decision**: `--fast --no-html --no-open` as in the plan. `--fast` refreshes fast coverage and keeps the saved full-suite coverage, which keeps the run short. PROPOSAL P6: the game runs the fast tests twice (once inside CodeMetrics, once itself for per-test results). Accepting the double run is simpler than reading CodeMetrics' private test results file. Recommendation: accept.

## R10 Asynchronous run and the double press
- **Decision**: `NewDay.StartAsync` takes an `Interlocked` guard; a second call while the first runs returns `AlreadyRunning` at once. The run is a `Task` the UI awaits, with a `CancellationToken`; `IsRunning` is exposed for the "run in progress" display.
- **Rationale**: Edge cases in the spec; no threads of our own.

## R11 Test-first for a missing feature 3
- **Decision**: Feature 3 is not built yet. The plan defines two small ports (`IColonySource`, `IPermissionGate`) and tests use fakes; the adapters are the final tasks and wait for feature 3. If feature 3's real names differ, only the adapters change.
- **Rationale**: Keeps this feature plannable and buildable in order without waiting, while following the roadmap (008 after 003 to 006).

## R12 Golden image and the mockup
- **Decision**: The golden image for the farm needs feature 4's headless renderer and the developer's approval of a farm mockup (Hodor's rule for new UI). The task is last in US1 and is blocked until both exist. All other farm tests run on the draw list.

## R14 The farm's depth follows the building rows (2026-12-16, US5)
- **Decision**: depth = max(4, 3 x rows + 3) tiles along ty (from `BuildingFirstY` 8; it was 3 x rows + 1 while the first row was at ty 6, changed 2026-12-16 by 004 T081), width 4, top tile fixed (plan.md "Farm depth"; FR-018 to FR-021).
- **Rationale**: the buildings' rows grow toward larger ty at a pitch of 3 with a footprint of 2, so the last row ends at ty 3 x rows + 7 (first row at ty 8); the farm's top ty is 4. Growing only toward larger ty at tx -6 to -3 meets nothing (the colony center, house row, offices, buildings and alien sites are all outside that column), which the style guide already allowed.
- **Packing**: the squarified treemap fits any rectangle; giving it the farm's real shape (4 : depth) keeps plots near-square. Alternatives: keep the unit square and stretch it (plots become long slabs); stack fixed 4 by 4 treemaps by row (a plot's neighbors would depend on the row, and plot sizes could not be compared across the farm).
- **Decisions D1 to D5** are in spec.md (no cap; rows not buildings; area-shaped treemap; same figure order; top labels and whole-footprint stale or empty), decided by Picard with the developer's "Just do it". Open risk: with 3 or more rows the farm's lower left corner is left of the default view; the map already pans (004).
