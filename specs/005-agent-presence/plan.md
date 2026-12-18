# Implementation Plan: Agent Presence

**Branch**: not applicable (spec directory `specs/005-agent-presence`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/005-agent-presence/spec.md`

## Summary

A headless presence calculator turns the store's reports (002), the agent definitions and place registry (003) and an injected clock into one presence row per agent per worktree: place, state, since when, live or expired. Rules: a live report puts the agent at the place it names (checked against the agent's `Workplace:` types); after the expiry time the agent walks home for a fixed walking time, then sleeps; Picard is always in the colony center; an open question shows "waiting for a decision". The same library answers "is anyone on this feature or worktree?", produces ticker lines by comparing two snapshots, and holds the single animation table (state to placeholder animation). The only UI part is the placeholder drawing of each animation, in the 004 UI project, which waits for an approved mockup. Nothing is stored by this feature: presence is derived at read time (FR-012).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (net10.0).

**Primary Dependencies**: `MarsTown.Store` (002, `IClock`, `ColonyStore` queries). Feature 003 types for agent definitions and the place registry (see "Interfaces with 003 and 004"). MonoGame.Framework.DesktopGL 3.8.6.1 (approved, in the local cache) only through the 004 UI project, for the placeholder drawing. No new packages.

**Storage**: none of its own. Reads the 002 database through `ColonyStore`. The only setting it adds is an optional `walk_seconds` row read from the existing `settings` table (default 10 when absent; no schema change). See research R4.

**Testing**: xUnit, the 002 scenario harness (fixture repo, `TestClock`, JSON compare) is the main style; pure unit tests for the state rules and the animation table; golden images for the placeholders through 004's render-to-PNG test hook.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: headless library `MarsTown.Presence`, plus placeholder drawing code inside the 004 UI project.

**Performance Goals**: none beyond a refresh without delay. Only events newer than expiry plus walking time are read for the picture (R3).

**Constraints**: read-only; never commits, merges, pushes or marks Planned (FR-015); report text is data (FR-011); no private state (FR-012); the clock is injected (FR-013).

**Scale/Scope**: about 10 agents, a few worktrees each.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows who is working where, the first thing the map is for | Pass |
| II. Windows desktop app in C# | C# library, MonoGame placeholder drawing | Pass |
| III. Red-Green TDD (non-negotiable) | Every task pair is test, see red for the right reason, then code (see "Red-Green order") | Pass |
| IV. Markdown is definitive | The `Workplace:` line format and settings are documented in `docs/` Markdown (task T006) | Pass |

Post-design re-check: still pass. One new library project, no new test project (R6). Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Each phase starts with failing tests, run and seen red for the right reason (a missing member is not a reason; stub the type first so the test fails on behavior), then code.

1. **Workplace line and agent file reading** tests, red, then parser (with 003's types if present).
2. **US1 arrive at work** scenarios (US1.1 to 1.6 incl. Wright's two types, waiting for a decision), red, then the state and place rules.
3. **US2 expiry** scenarios at T+E-1s, T+E, T+E+walk, re-report, red, then expiry and walking.
4. **US3 resting states and Picard**, red, then rule.
5. **US4 "is anyone on this"**, red, then the answer query.
6. **US5 bad reports, worktrees apart, text is data**, red (strengthen the data-not-instructions test until it can fail), then green.
7. **FR-014 ticker lines** (snapshot diff), red, then green.
8. **US6 animation table** (every state has an entry; a test that fails naming a state with none), red, then table.
9. **Placeholder drawing and golden images** (waits for approved mockup).

## Project Structure

### Documentation (this feature)

```text
specs/005-agent-presence/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── presence-library.md
│   └── workplace-line.md
└── tasks.md             # Not created by /speckit-plan
```

### Source Code (repository root)

```text
src/
└── MarsTown.Presence/            # new headless library (refs MarsTown.Store)
    ├── PresenceCalculator.cs     # rules: place, state, expiry, walking
    ├── PresenceSettings.cs       # expiry minutes, walk seconds
    ├── WorkplaceLine.cs          # `Workplace:` parser
    ├── PresenceAnswer.cs         # "is anyone on this?"
    ├── TickerLines.cs            # snapshot diff -> arrival/departure/expiry lines
    └── AnimationTable.cs         # AgentState -> AnimationId
tests/MarsTown.Store.Tests/
    └── Scenarios/Presence/       # US1..US6 scenarios and unit tests (R6)
(004 UI project)/Presence/        # placeholder drawing per animation (waits for mockup)
docs/
└── (the Workplace: line format, in the agent documentation)
```

**Structure Decision**: one library so presence stays headless (usable by the CLI, tests and UI). Tests join the existing test project because the harness lives there (proposal P6).

## Interfaces with 003 and 004

- 003 supplies agent definitions (name, house, workplace types) and the place registry (which place types exist on the map and the identity of a place for a feature). 003 is not built yet: Phase 1 first checks whether 003's types exist and uses them; if not, it defines two small interfaces in `MarsTown.Presence` (`IAgentDirectory`, `IPlaceDirectory`, in [contracts/presence-library.md](contracts/presence-library.md)) that 003 then implements. Tests use fakes either way.
- 003's colony JSON `agents[].place` is 003's own rule; this calculator adds `agents[].presence` through 003's contributor hook (research P5, changed in the reconciliation). Types: `IAgentDirectory` and `IPlaceDirectory` are thin adapters over 003's agent info and place registry (`PlaceTypes`); place type names are the hyphenated registry names.
- 004 supplies roof cutaway drawing, the ticker and the PNG render hook; presence only sets `inside_building` and the state.
- The agent files in `.claude/agents/` have no `Workplace:` lines yet; adding them is a task (outside this folder at build time).

## Assumptions (decided in planning)

- **A1**: Expiry rule matches 002: age >= expiry is expired.
- **A2**: Report kinds map to states in [data-model.md](data-model.md); `done` starts the walk home at once.
- **A3**: Other proposals are in [research.md](research.md) (P1 to P6), each with a recommendation; the plan follows the recommendation.

## Amendment 2026-12-16: agents sleep inside their houses (US7)

The developer's decisions: "I would like agents to sleep inside their houses instead of on the ground in front of the house." and "I want the roof cut away if someone is in it, that's consistent with everything else." This is a drawing change plus one small data rule. Requirements FR-017 to FR-023, SC-007; research R11 to R16; the board `docs/mockups/2026-12-16/Sleeping.dc.html` and `sleeping.png` (awaiting approval, guesses G1 to G9, decisions D2 and D3). Tile numbers in Watney coordinates.

### What changes

| Part | Change |
|---|---|
| `src/MarsTown.Presence/PresenceSettings.cs` | reads `sleep_minutes` (60 when absent) |
| `src/MarsTown.Presence/PresenceRules.cs`, `PresenceCalculator.cs` | the read window grows by the sleeper window; sleeping rows of worktrees that went home within the window are kept while a sibling is awake or walking (D2); labels by branch as today |
| `src/MarsTown.Scene/AgentDrawing.cs` | `Houses` takes the set of houses with a sleeper; an occupied house draws no roof triangles but the `cutaway` outline and a `house_floor` polygon; unreadable houses ignore the set |
| `src/MarsTown.Scene/Presence/PresenceDrawing.cs` | `Sleeping` draws one lying figure inside the house (the first sleeping row in path order) and the `state_tag` zZZ above the opening; a new `Sleepers(view, housed)` gives the occupied houses and the drawn row; `Figures` skips the other sleeping rows (one figure per house, developer 2026-12-16); walking, working and waiting figures are as before |
| `src/MarsTown.Scene/SceneBuilder.cs` | passes the occupied houses to `AgentDrawing.Houses` (as it passes occupied buildings to `BuildingDrawing.Buildings`) |
| `src/MarsTown.Scene/Hover.cs` | sleepers hit-test as figures; house and sleeper texts (FR-022); the farm figure text is generalised to any figure with a worktree path |
| Docs | `docs/style-guide/agents.md` (asleep is inside, board, awaiting approval); the README row; `docs/mockups/README.md` |

No new colony JSON field, no store change, no new project. The sprite path is not used for houses (R11).

### Red-Green order (binding on tasks.md, Phase 10)

1. Settings (`sleep_minutes`): RED, GREEN.
2. Sleeper rows for several worktrees (D2): RED scenarios, GREEN calculator, deliberate-break pins.
3. Mockup gate (board approved, D2 and D3 answered); the drawing tasks wait for it.
4. Scene drawing, with a stub first so the tests fail on behavior: RED, GREEN, deliberate-break pins.
5. Hover: RED, GREEN.
6. The built tests that change, edited on purpose; the scene pins; the grayscale check.
7. Golden candidates (new and regenerated), then the developer's approval.

### Built tests that change (on purpose, in the commit that changes the drawing)

- `tests/MarsTown.Scene.Tests/Scenarios/Presence/PresenceSceneTests.cs`: `A_sleeping_agent_lies_in_front_of_its_house_with_zZZ_above_it` (replaced by the US7 tests; it pins the figure on the house spot and no `cutaway`).
- `tests/MarsTown.Scene.Tests/Scenarios/AlienFloydTests.cs`: the `HouseFeet` helper takes the house spot from a sleeping Floyd; it must take it from `MapPlaces.HouseSpot` (or a walk's door end) instead, which changes the tests that use it (`A_Floyd_whose_worktree_has_no_site_...`, `A_figure_at_another_non_building_place_still_stands_at_its_house`). Awake figures at the house do not move.
- `tests/MarsTown.Scene.Tests/Scenarios/WorkplaceFigureTests.cs`: `T026_a_sleeping_agent_stays_at_its_house_and_the_office_stays_closed`, `T028_a_walk_to_the_farm_ends_on_the_rows_tile_and_a_sleeping_Wright_stays_home`, `T053_Scrooge_walks_from_his_house_to_the_building_and_sleeps_at_home` assert the sleeper's feet equal the house spot; they assert the figure is inside the house instead.
- `tests/MarsTown.Game.Tests/WorkplaceGoldenTests.cs`: `Sc004_a_working_walking_and_sleeping_Wright_differ_in_grayscale_at_the_same_spot` crops the house spot for the sleeping case; the crop moves to the house opening.
- `tests/MarsTown.Scene.Tests/WorkplaceNotByColorTests.cs` (`A_Wright_working_walking_and_asleep_...`) and `PresenceSceneTests` (the four-states tag test) are expected to pass unchanged; run them.
- Store scenarios (`tests/MarsTown.Store.Tests/Scenarios/Presence/`): any scenario with one agent that has a sleeping worktree beside an awake one currently expects the sleeping row to be absent; it changes with D2 (the run names them; none is expected in `ExpiryScenarios` for single-worktree cases).
- `tests/MarsTown.Scene.Tests/Pins/scene-pins.txt` (not a golden image; the pin test names the file to copy from): the lines for the kinds `agent` and `house` of every scene that has a sleeping row: `presence`, `presence+ticker`, `presence+sprites`, `presence+somesprites`, `presence-0`, `presence-1`, `presence-2`. If the developer answers D3 yes, also the same two kinds of `agents`, `contract-example`, `cutaway`, `presence-none`, `stale` (each with the four variants) and `sample-sheet`. Scenes with no sleeper (buildings only, the alien scenes, the farm) do not change.

### Golden images: nothing approved is edited

- **Approved files in `tests/MarsTown.Game.Tests/Golden/`**: the only one that draws a sleeping agent is `presence.png`, and its test is skipped (waiting for the candidate); the file stays as it is. Every other approved image has no sleeper, and its test must stay green with no edit: `alien-*` (Floyd is working), `empty.png`, `desk-*.png`. (`cutaway.png` and `stale.png` draw agents with no presence rows: unchanged unless D3 is yes.) Check: `git diff --stat -- tests/MarsTown.Game.Tests/Golden` lists only `Golden/candidates/` paths.
- **Candidates regenerated (they show a sleeping agent)**: `Golden/candidates/presence.png`; `workplaces-idle.png` (Scrooge and Xavier asleep); `workplaces-fallback.png` (Xavier asleep); `workplaces-findings.png` (Xavier asleep). The skipped tests that name them stay skipped until the developer approves. (If D3 is yes: also `cutaway.png`, `stale.png` and `sample-sheet.png`.)
- **New candidates**: `sleeping-one.png` (one sleeper beside an empty house), `sleeping-arrival-walking.png` (a figure at the door, roof on) and `sleeping-arrival-inside.png` (the same agent asleep, roof cut away), each with a skipped golden test in a new `tests/MarsTown.Game.Tests/SleepingGoldenTests.cs` until approved. Mockup: `docs/mockups/2026-12-16/sleeping.png` approves the concept and layout, not the golden images.

### Constitution check (amendment)

Red-Green holds (task pairs, stubs first, deliberate-break pins); Markdown stays definitive (the style guide and the board are updated); no new project; the drawing waits for the approved mockup (the gate). Complexity Tracking: empty.

### Risks

- The D2 rule makes the read window longer (60 minutes more of events); it stays bounded.
- Superseded 2026-12-16: the developer said "There's only ever one agent in a sleeping.": one figure per house, no cap and no count tag.
- Hover and tag wording depend on the 004 amendment made at the same time; if it names the tags otherwise, 004's style guide wins.

## Amendment 2026-12-16 (later): no sleepers beside an awake sibling

The developer: "if at least one Hodor is awake, no Hodors should be sleeping." The D2 sleeper window is withdrawn (SUPERSEDED 2026-12-16: the rows of the table above for `PresenceSettings.cs` ("reads `sleep_minutes`") and `PresenceRules.cs`/`PresenceCalculator.cs` ("the read window grows by the sleeper window; sleeping rows ... are kept while a sibling is awake")). The old text and risk "the D2 rule makes the read window longer" stay as history.

| Part | Change |
|---|---|
| `src/MarsTown.Presence/PresenceSettings.cs` | no `sleep_minutes`: remove `DefaultSleepMinutes`, `SleepMinutes`, `Sleep` and the key in the query; the record is expiry and walk again |
| `src/MarsTown.Presence/PresenceRules.cs` | `ReadStart` is now - expiry - expiry - walk (no `Sleep`) |
| `src/MarsTown.Presence/PresenceCalculator.cs` | with any non-sleeping row the agent's rows are only the non-sleeping ones; `WentHomeWithin` and the `sleepWindow` local are removed; with none, the one sleeping row as before |
| Scene and hover | no change: a Walking row is drawn walking and a missing row draws nothing, so the house stays closed |
| Docs | spec, data-model, research R12, quickstart step 6, contracts/presence-library.md, `docs/style-guide/agents.md` |

Red-Green order (tasks T055 to T059): RED scenarios with a stub that still keeps the rows, GREEN the calculator, then remove the setting (RED: the settings test no longer names it; GREEN: delete), then deliberate-break pins and the check.

Built tests that change on purpose: `tests/MarsTown.Store.Tests/Scenarios/Presence/SleeperScenarios.cs` (scenarios (a), (b), (d), (e), (f) expect kept sleeping rows or the longer read window), `PresenceSettingsTests.cs` (the `sleep_minutes` tests are removed), and any scene pin or fixture built from a snapshot with a sleeper beside an awake sibling (the run names them). No approved golden image shows that case.

## Amendment 2026-12-18: smoother walking and a spot for every agent (US8, US9, FR-024 to FR-027)

Built after 004 Phase 13 (turned projection, buildings per line) and before 012 Phase 13.

- **Why walking jumps**: `PresenceDrawing.WalkSpot` uses `view.PresenceAt`, the time of the last refresh (every 2 seconds), so a 10 second walk moves in about 5 jumps. The draw passes the current time (the session's clock) to the scene for walking figures; no state is stored.
- **Frames**: a 4 frame walk cycle drawn by code (guess: 4 frames, about 8 per second), chosen from the time, so tests set the clock.
- **Spots**: one function in `MapPlaces`, (place footprint, k, count) to a ground point in quarter tiles or finer. Count 1 gives today's point. For more, points are spread inside the footprint (inside the 1.5 by 1.5 body of a feature building), spacing shrinking as the count grows. The farm keeps `FarmFigureTile` and alien sites keep their slots, which are already distinct; the function covers only clashes there. Picard at the colony center counts as one of its agents. Figures in front of a house are spread along the tiles before it.
- **Constitution check**: pass.
