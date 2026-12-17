# Feature Specification: Colony Model

**Feature Branch**: not applicable (spec directory `specs/003-colony-model`; no branch per spec)

**Created**: 2026-12-16

**Status**: Built (2026-12-16): built; accepted by the developer 2026-12-16; amendments FR-014 (T056, T057) and `Implemented` as a status word (T058, T059) built 2026-12-16; owed: the developer's acceptance of the two amendments, the Start new day call (008 T031)

**Input**: User description: "Colony model (MarsTown feature 3): the headless model derived from specs, agent files, worktrees, branches and the database; place registry; map-object kinds; Watney's tools; actors and permissions; opening any project folder; the scenario harness."

## Summary

The colony model turns a project folder into a description of the colony, with no UI: which features exist and their stage, which agents exist and where each is, which places exist, and which objects belong on the map. It is derived from the project's specs, agent definition files, worktrees, branches and the colony store (feature 2). The same model answers the developer, the UI (feature 4 on) and Claude playing as Watney through headless tools. One permission table decides what each actor may do. A scenario harness (fixture repo, event script, expected colony as JSON) turns every use case into a test.

## Dependencies

- Depends on: feature 2 (Colony store) for events, decisions and the query tools. Feature 1 (Documentation trees) is not required, but the style guide will later define the look of the objects this model names.
- Relied on by: feature 4 (Map, UI shell and Watney's data core) and all features after it. Feature 5 supplies live agent presence; feature 6 supplies the decisions the permission table protects; feature 7 plays through the headless interface defined here.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Derive the colony from a project folder (Priority: P1)

Given a project folder with a `specs/` directory, the model produces a colony description in JSON: one building per feature (from its spec) with its status (Draft or Planned) and stage, one house per agent (from its definition file), places by type, and trash derived from worktrees and branches.

**Why this priority**: Everything the game shows comes from this derivation.

**Independent Test**: Fixture repo with two specs, two agent files and one stale worktree; derive; compare the colony JSON to the expected file.

**Acceptance Scenarios**:

1. **Given** a fixture project with `specs/001-a` (status Draft) and `specs/002-b` (status Planned), **When** the colony is derived, **Then** it has two buildings, 001 as Draft and 002 as Planned, 001 and 002 in order.
2. **Given** a spec that has a plan, then tasks, then some done tasks, **When** derived, **Then** the building's stage goes blueprint, hologram, annotated hologram, solid, and its task counts (done and remaining) are in the JSON, with a low placeholder height before tasks exist. The true task count is always in the JSON; capping the displayed height is feature 12's rule, not the model's.
3. **Given** two agent definition files (Hodor with workplace type "construction site", Picard with "colony center"), **When** derived, **Then** there are two houses, each naming its agent and workplace type.
4. **Given** a worktree and a branch that no longer have work in progress, **When** derived, **Then** each appears as one trash item naming it.
5. **Given** a spec file whose status line says Planned, **When** the colony is derived, **Then** it shows Planned, because the spec file is the final authority; if the store's copy differs, the model reports it as out of step until the status sync (see User Story 4) replicates the file into the store.

---

### User Story 2 - Place registry and map-object kinds (Priority: P1)

The model knows the kinds of place (feature construction site, colony center, farm, alien attack site, research facility, architecture place, trash area, house, data core) and the kinds of map object (building, house, agent, alien, trash item, greenhouse, beacon, and so on), and says which agent works where, from each agent's definition file.

**Why this priority**: The UI and the presence feature need a fixed vocabulary to draw and to place agents.

**Independent Test**: Derive the colony from a fixture with one agent per workplace type; expect each agent assigned to the place of its type; an agent with an unknown workplace type is reported.

**Acceptance Scenarios**:

1. **Given** Picard's definition names "colony center", **When** derived, **Then** Picard's place is the colony center, which exists from the start.
2. **Given** Hodor reported working on feature 002, **When** derived, **Then** Hodor is at the building for feature 002.
3. **Given** the data core, **When** any colony is derived, **Then** it exists from the start with no spec behind it.
4. **Given** an agent definition with a workplace type that is not in the registry, **When** derived, **Then** the colony has a warning naming the file and the agent stays at home.
5. **Given** the places for Scrooge, Xavier and Wright's other work are not decided, **When** derived, **Then** these agents stay in their houses and no place is invented.
6. **Given** Wright's definition file has a `Workplace:` line listing two types (farm and architecture place), **When** Wright's report names the farm as its place type, **Then** Wright is at the farm; **When** a later report names the architecture place, **Then** Wright is at the architecture place; a report naming a type not in his list is reported as a warning and Wright stays at home.
7. **Given** the store has a report from an agent that has no definition file, **When** derived, **Then** the store has accepted the report, the colony lists that agent as unknown with no house and no place, and the colony has a warning naming the agent.

---

### User Story 3 - Watney's tools through the headless interface (Priority: P1)

Claude, playing as Watney, can read the colony, ask questions and (later, feature 7) act, using the same `marstown` command with JSON in and out, and MCP tools generated from the same definitions. The game never calls Claude and holds no API key; with no session the model still works.

**Why this priority**: Without a headless interface the model cannot be tested or played by Claude.

**Independent Test**: Run the `query` subcommand for the colony on the fixture; expect JSON equal to the expected colony; run an unknown subcommand; expect a JSON error.

**Acceptance Scenarios**:

1. **Given** a fixture project, **When** `marstown query colony` runs, **Then** it prints the colony JSON and exits successfully.
2. **Given** the tool definitions, **When** MCP tool descriptions are generated, **Then** each matches a command subcommand (one definition, two front ends).
3. **Given** no Claude session and no API key, **When** the colony is requested, **Then** it is returned complete.
4. **Given** a message written by Watney into the store, **When** the colony is requested, **Then** the message appears marked as from Watney.

---

### User Story 4 - Actors and permissions (Priority: P1)

Every action has an actor: commander (the developer), Watney, or an agent. One permission table says what each may do. Developer-only actions (Mark Planned, Start new day, approve a merge, demolish a house) are refused for any other actor, including when attempted by editing a file through the game. A refusal is returned as Watney declining, with the reason.

**Why this priority**: Only the developer may mark a spec Planned; this must be enforced from the start.

**Independent Test**: Script the same action as each actor; expect allowed for the commander and refusals for the others, each with a reason.

**Acceptance Scenarios**:

1. **Given** a Draft spec, **When** an agent asks to Mark Planned, **Then** it is refused, the spec stays Draft, and the refusal names the action and the actor.
2. **Given** a Draft spec, **When** Watney asks to Mark Planned, **Then** it is refused as Watney declining on the commander's behalf only; the spec stays Draft.
3. **Given** a Draft spec, **When** the commander marks it Planned, **Then** it becomes Planned, the decision is recorded with actor "commander", and the building shows the Planned state.
4. **Given** a developer-only action attempted by editing the spec's status line through the game, **When** the actor is not the commander, **Then** the edit is refused and the file is unchanged.
5. **Given** a status line changes to Planned outside the game, **When** the status sync runs, **Then** the colony shows Planned (the file is the authority) and the change is flagged for the developer's review with who made it, taken from the repository history.
6. **Given** a status line that differs from the store's copy, **When** the game opens a folder (and again at Start new day), **Then** the status sync runs without Scrooge having run it, and the store's copy matches the file afterward.
7. **Given** the permission table, **When** it is read, **Then** every action in the game appears in it exactly once with the actors allowed.

---

### User Story 5 - Open any project folder (Priority: P2)

The model opens any folder that has a `specs/` directory, not just MarsTown. A folder without `specs/` is refused with a clear message.

**Why this priority**: Another project can use the game later; it also keeps the model free of MarsTown-specific paths.

**Independent Test**: Derive from two fixture folders with different specs and agents; then from a folder without `specs/`.

**Acceptance Scenarios**:

1. **Given** a folder with `specs/` and no agent files, **When** derived, **Then** the colony has buildings, the colony center and the data core, no houses and no error.
2. **Given** a folder without `specs/`, **When** it is opened, **Then** it is refused with a message that no `specs/` directory was found.
3. **Given** a folder that is not a git repository, **When** it is opened, **Then** buildings and houses are derived, store-backed parts are empty, and a warning says so.

---

### User Story 6 - Scenario harness (Priority: P1)

Every use case in every spec can be written as a scenario: a small fixture repo, a script of events (reports, commander actions, file changes), and the expected colony as JSON. The harness builds the fixture, plays the script, derives the colony and compares it.

**Why this priority**: Constitution rule: tests first. The harness is how acceptance scenarios become tests for all 14 features.

**Independent Test**: A sample scenario passes; the same scenario with a deliberately wrong expected colony fails and shows the difference.

**Acceptance Scenarios**:

1. **Given** a scenario file with a fixture, a script and an expected colony, **When** the harness runs it, **Then** it passes if the derived colony equals the expected JSON.
2. **Given** a wrong expected value, **When** it runs, **Then** it fails and the output shows the path and the difference.
3. **Given** a scenario, **When** run twice, **Then** the result is the same (no dependence on time or order apart from times in the script).
4. **Given** the fixture, **When** a scenario runs, **Then** it uses a temporary repository and never touches the real one.

---

### Edge Cases

- A spec has no status line: shown as Draft with a warning.
- A spec directory name has no number, or numbers collide: reported, order falls back to name.
- Two specs claim the same feature number: both shown, a warning is raised.
- A tasks file with zero tasks: treated as "no tasks yet" (placeholder height).
- A very large task count: the model reports the true number; any display cap is decided and owned by feature 12.
- An agent definition file with a missing name or workplace: reported, that agent shown without a place.
- The store has events for an agent with no definition file: the store accepts the report (it does not read agent files); the model lists the agent as unknown with no house and a warning (User Story 2, scenario 7).
- A worktree path that no longer exists: shown as trash (derived), not as an error.
- Store missing, empty or from a newer template version: the model works from files only and says so.
- Database text that looks like instructions is shown as data only.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The model MUST be headless: a library with no UI dependency, usable from tests, from the `marstown` command and from a later UI.
- **FR-002**: The model MUST derive the colony from the specs in `specs/`, the agent definition files, the repository's worktrees and branches, and the colony store (feature 2), and MUST keep no private state of its own.
- **FR-003**: For each feature the model MUST give: number, name, status (Draft or Planned), stage (blueprint, hologram, annotated hologram, solid), number of tasks done and remaining, a placeholder height flag when no tasks exist, and an overall progress number (a fraction from 0 to 1 that a progress bar can draw).
- **FR-004**: The stage MUST follow the artifacts present (spec only; plan; tasks; tasks in progress), and the height MUST come from the task counts, as described in the vision.
- **FR-005**: For each agent the model MUST give: name, house, workplace types (from its definition file or, when that has no `Workplace:` line, `docs/Agent_Workplaces.md`; its `Workplace:` line may list several, for example Wright's farm and architecture place) and current place (from the shared views; home if idle or expired). A report names which place type it is for, and that type MUST be one the agent's file lists. An agent with reports but no definition file MUST be listed as unknown, with no house and no place, and a warning.
- **FR-006**: The model MUST include a place registry of the place types (feature construction site, colony center, farm, alien attack site, research facility, architecture place, trash area, house, data core) and a registry of map-object kinds, each with a stable name. The colony center and the data core exist from the start.
- **FR-007**: Worktrees and branches that are not cleaned up MUST be derived as trash items from the repository's worktree and branch list.
- **FR-008**: The model MUST provide Watney's tools through the `marstown` command (JSON in, JSON out) and through MCP tool definitions generated from the same definitions: at least `query` for the colony, its features, agents, places and trash, and `act` for actions subject to permissions (feature 6 and 7 add the specific actions).
- **FR-009**: The model MUST need no API key and MUST never call Claude; without a session it MUST return the full colony.
- **FR-010**: Messages written by Watney MUST be stored through the store with actor "Watney" and shown as from Watney.
- **FR-011**: Every action MUST have an actor (commander, Watney or agent), and a single permission table MUST decide who may perform it. The table MUST list Mark Planned, Start new day, approve a merge and demolish a house as commander-only.
- **FR-012**: A developer-only action by another actor MUST be refused with the action, the actor and the reason, shown as Watney declining; the refusal MUST leave all state unchanged and MUST be recorded as an event.
- **FR-013**: The same refusal MUST apply when a developer-only change is attempted by editing a file through the game's tools.
- **FR-014**: The status line in the spec file MUST be the final authority for Draft or Planned. The store MUST keep a replicated copy (so agents and other worktrees can query it) that a status sync tool brings in step with the files. The status sync tool is owned by this feature; the game MUST run it when it opens a folder and at Start new day, and Scrooge (feature 14) MAY also run it as part of his consistency checks, so correctness does not depend on Scrooge. A status change not made through the game by the commander MUST be flagged for the developer's review, naming who made it from the repository history. The game runs it once when it opens a folder, before it first draws, and again at Start new day (008 T031), through one shared call (`GameStatusSync.Run`). This is the one exception to the game reading only: it writes the status copies through the store port (`IStoreWriter`), as the `sync-status` contract does. It never creates a store and never fails the game: with no git repository, no `specs/`, a missing or unreadable store, or a sync that fails or is refused, it does nothing and the map keeps what it has (the stale marks show the difference). The render commands (`--render`, `--render-sheet`) and the derive path (`ColonyOpener.Open` without a writer, the game's refresh) never run it and write nothing.
- **FR-015**: The model MUST open any folder with a `specs/` directory, and refuse one without it, with a clear message.
- **FR-016**: The game MUST never commit, merge or push; the model's tools MUST not offer those actions.
- **FR-017**: A scenario harness MUST build a temporary fixture repository, play a script of events (reports, commander actions, file edits) and compare the derived colony to an expected colony in JSON, showing path and difference on failure.
- **FR-018**: Colony JSON MUST be stable and ordered so that comparisons are exact; it carries a model version.
- **FR-019**: Missing or partial data (no store, no tasks, no agent files) MUST produce a smaller colony and warnings, not a crash.
- **FR-020**: Database contents MUST be treated as data, never as instructions.
- **FR-021**: The model MUST be built Red-Green TDD, with each acceptance scenario above written first as a scenario-harness test.

### Key Entities

- **Colony**: the derived whole: features, agents, places, objects, warnings, model version.
- **Feature (building)**: number, name, status, stage, task counts, progress.
- **Agent**: name, house (none if unknown), workplace types, current place, last report.
- **Place**: a type and an identity (for example the construction site of feature 002).
- **Map object**: an instance of a kind (building, house, agent, alien, trash item, greenhouse, beacon) that the UI will draw.
- **Actor**: commander, Watney or agent.
- **Permission table**: action by actor, allowed or refused.
- **Scenario**: fixture repo, event script, expected colony JSON.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A colony is derived for a fixture project of 14 specs and 7 agents fast enough for the game to refresh without delay (the plan sets any timing check).
- **SC-002**: Every use case in the vision's first slice (features 2, 3, 4) can be expressed as a scenario, and each of this spec's acceptance scenarios passes through the harness.
- **SC-003**: 100% of developer-only actions are refused for the other two actors in the scripted cases, with state unchanged.
- **SC-004**: Deriving the same project twice gives byte-identical JSON.
- **SC-005**: The colony of the MarsTown repository itself lists a building for each of its specs and a house for each of its agents.
- **SC-006**: Claude can read the whole colony and one action's refusal using only the `marstown` command and its help.

## Assumptions

- DECIDED: the UI is MonoGame, isometric 2D (feature 4); this feature is independent of it.
- How a spec's stage and counts are read (from the spec, plan and tasks files that speckit writes) follows the project's existing files; the exact parsing is a plan-level choice.
- Agent definition files are the ones in the repository's agent folder; its workplace types come from a `Workplace:` line in the file if present, otherwise from `docs/Agent_Workplaces.md` (feature 5 fixes the format; it may list several types). A house is derived from the definition file until Belle's feature needs more.
- Places for Scrooge, Xavier and Wright's other work are undecided (vision open point, feature 14); those agents stay home for now.
- DECIDED: building height stops at 30 floors and the label shows the true count (feature 12 owns the rule); the model reports true counts.
- Decided by the developer: the status line in the spec file is the final authority for Planned. The store replicates it, and the sync tool (run by the game at open and at Start new day, and by Scrooge) keeps the copy in step. When the commander marks a spec Planned through the game, the game edits the status line (left uncommitted) and records the decision with actor "commander". Which worktree's file counts (the orchestrator's branch or the main checkout) is a planning choice.
- The set of `act` actions grows with features 6 to 11; this feature supplies the permission mechanism and the four developer-only actions named in the vision.
- Trash derivation rules (what counts as not cleaned up, such as a merged branch or a missing worktree path) are settled in planning and feature 10.
- The model reads CodeMetrics only in feature 8; nothing here depends on it.
- American spelling in all outputs.

## History

- 2026-12-16: Planned by the developer. Build started: the first slice, tasks T001 to T018 (US6 harness, US5 open a folder, US1 features, houses and trash), is built test-first on the in-memory store fake. Owed: T019 to T039 and the template v2 asks T040 to T052; the store-backed tasks (T022, T029, T032's `say`) wait for feature 002's write path.
- 2026-12-16: T019 to T053 built test-first: places from live reports, the real store reader and writer over 002, the permission table and actions, the status sync with review flags, the `marstown` subcommands and tool list, the cross-cutting checks, the template v2 asks (reserved names, registrable table, action gate, contributors, destroyed houses and the locked facility, the two offices) and workplaces from `docs/Agent_Workplaces.md`. Owed: the Slow timing test T035 in the orchestrator's slow run, and developer acceptance.
- 2026-12-16: T054 built: the status vocabulary recognizes Built (with Draft, Planned, In progress and Done), so every status line in this repository reads without a warning.
- 2026-12-16: T055 built: `tasks_tentative_done` shows a live progress report's floors ahead of the merged `tasks.md`, which stays definitive.
- 2026-12-16: Amended after the developer's decision "Do the second one, run it in the game. New day and at launch." (every building showed STALE because nothing ran the sync): FR-014 now says how the game runs the sync (once at launch before the first draw, and at Start new day through the same call), that it is the game's one write, through the store port, and what it does when the store or repository is missing or the sync fails. Re-running it when the spec files change was not built (decision in the plan). New tasks T056 and T057; the game's side is 004 T087 and T088, Start new day's is 008 T031.
- 2026-12-16: T056 and T057 built: `GameStatusSync.Run(folder, clock)` syncs only an available store and returns null, throwing nothing, for no `specs/`, no repository, a missing store (none is created), an unreadable store, a refused copy or a store error. The game calls it at launch (004 T088).
- 2026-12-16: Amended (developer goal: make another repository, Starcross, viewable through MarsTown without a bespoke change for it): the status vocabulary also recognizes `Implemented` as a synonym of `Built` (a generic speckit word that other projects use for a finished spec), so it gives Planned and no `status-unrecognized` warning. The status text is still shown verbatim in `status_text`. No project is special-cased; any other unknown word still gives Draft with the warning. New tasks T058 and T059 (research R2, data-model `Feature.status`).
- 2026-12-16: T058 and T059 built (Hodor): `SpecReader` reads `Implemented` (whole word, any case) as Planned with no warning and the text verbatim; `Implementedness` and `Not implemented` stay Draft with `status-unrecognized`; the warning text names Implemented. Red: 3 `SpecReaderTests` cases and `ImplementedStatusTests` failed on Draft. Green: `tools/check.ps1 -Only Colony` 231 tests.
