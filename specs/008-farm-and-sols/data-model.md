# Data Model: Farm and Sols

## Report (read from CodeMetrics Markdown)

| Field | Source | Notes |
|---|---|---|
| `run_date` | `summary.md` header "Run yyyy-mm-dd hh:mm" | |
| `commit` | `summary.md` header | short hash |
| `flagged_stale` | `summary.md` coverage line containing `STALE` | CodeMetrics' 30-commit rule |
| `files[]` | `hotspots.md` table | see ReportFile |
| `not_measured[]` | `hotspots.md` "Not measured" table | file, cx, loc, reason |

**ReportFile**: `path`, `loc`, `cx` (nullable), `line_coverage` (percent, nullable), `branch_coverage` (nullable), `fast_coverage` (nullable). A figure of `n/a` or blank is null.

## Plot

| Field | Type | Rule |
|---|---|---|
| `path` | string | file path, or `group:<n>` for the grouped small files |
| `label` | string | file name; `no complexity` when cx is zero or missing; `N small files` for a group |
| `weight` | number | cx, or 1 when zero or missing |
| `state` | `healthy` / `struggling` / `broken` / `not_measured` | by line coverage (plan thresholds 50 and 80) |
| `rect` | x, y, width, height | treemap inside the farm area (4 tiles wide, `FarmDepth` deep, US5); areas proportional to weight |
| `members` | string[] | only for a group |

State rule: no line coverage figure gives `not_measured`; under 50 gives `broken`; 50 to under 80 gives `struggling`; 80 and above gives `healthy`. A group takes its worst member's state, where `broken` is worse than `struggling`, which is worse than `healthy`; `not_measured` members are ignored unless all are.

## Farm state

`fresh` (a report, not stale), `stale` (a report that is flagged, older than 7 days, or after a failed run), `empty` (no report ever). A farm in any state is shown; none is an error.

## Draw list

An ordered list of items: `Rect(x,y,w,h,fill,pattern)`, `Line(x1,y1,x2,y2,color)`, `Triangle(p1,p2,p3,fill)`, `Label(x,y,text)`. Patterns: `crops`, `sparse_crops`, `weeds_cracks`, `fallow`. The same farm gives the same list.

## Sol and Snapshot

- **Sol**: number (from 1) and date (the clock's UTC date).
- **Snapshot**: see [contracts/snapshot-v1.md](contracts/snapshot-v1.md).
- Counter = highest sol number among `snapshots/sol-NNNN.json` in the main checkout; next = max(main, this worktree) + 1.

## Test result

Fields `name`, `outcome` (`green` or `red`) per test, and for the run `status` (`ran` or `unreadable`) and `as_of` (sol and date). When `unreadable`, `tests` is empty and consumers show it as stale.

## New-day outcome

`started_ok(sol)`, `failed_codemetrics(message)`, `refused(actor, reason)` (returned only; the refusal event is recorded by the permission gate, feature 3), `already_running`, `snapshot_write_failed(message)`.

## State transitions

```text
idle --StartAsync(commander)--> running --CodeMetrics ok--> tests --> snapshot written --> idle, sol+1
running --CodeMetrics fails--> idle, farm stale, sol unchanged, message
running --snapshot write fails--> idle, sol unchanged, message
idle --StartAsync(other actor)--> refused, nothing runs
running --StartAsync--> ignored (already running)
```

## Test result event (optional, template v2)

Written by `NewDay` after the fast tests: `source` `game`, `outcome` `ok` or `unreadable` (the run `status` above, `ran` maps to `ok`), `sol`, and `results`: every red result plus the green results of tests with an active alien (empty when unreadable; changed by 009 T019, research R13, so a red test with no alien yet becomes one). Names longer than 256 characters are left out, and untracked reds beyond 200 results are dropped with a message, so the event stays under the 64 KiB report limit. The snapshot keeps the full list.

## Farm area (US5)

`width` = 4 tiles (tx), `depth` = max(4, 3 x rows + 3) tiles (ty; `BuildingFirstY` + `BuildingPitch` x (rows - 1) + `BuildingSize` - 4, first row at ty 8) where rows = ceil(buildings / 4); top tile (-6, 4). Given to the deriver by the scene; the farm library does not read buildings. The snapshot format is unchanged: `rect` is in the area's own coordinates, so a later reader of a snapshot needs the sol's building count (or the area) to draw it; the contract is not touched.

Amended 2026-12-18 (not built): `width` = 4 + 3 x (N - 4), top tile (-2 - width, 4), rows = ceil(buildings / N), N from 004 FR-029. Plot and farm text is hover-only (FR-024).
