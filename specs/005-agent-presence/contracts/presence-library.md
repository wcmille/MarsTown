# Contract: presence library

Headless API of `MarsTown.Presence`. No command is added by this feature; the 003 `marstown query colony` output carries the rows (P5). Shapes are fixed here, names in code may follow 003's conventions.

```text
interface IAgentDirectory   // implemented by 003; fakes in tests
    AgentDefinition? Find(string agentName)       // name, house, workplace types
    IReadOnlyList<AgentDefinition> All()

interface IPlaceDirectory   // implemented by 003
    PlaceRef? Resolve(string placeType, string? feature)   // null = type not on the map yet
    // PlaceRef: type, id, IsGeneric (no spec behind the feature)

PresenceCalculator(ColonyStore store, IAgentDirectory agents, IPlaceDirectory places, IClock clock)
    PresenceSnapshot Snapshot()
    PresenceAnswer Ask(OnWhat what, string value)   // OnWhat: Feature | Worktree

TickerLines.Diff(PresenceSnapshot previous, PresenceSnapshot next) -> IReadOnlyList<TickerLine>   // arrival, departure, expiry

AnimationTable.For(AgentState state) -> AnimationId
```

Behavior fixed by the spec: the expiry and walking boundaries (A1, R2), place validation against the agent's `Workplace:` types, Picard rule (R5), the data-not-instructions rule (report text never reaches `note`). Reading never writes.

## Ticker line shape

`{ "source": "<agent>", "kind": "arrival" | "departure" | "expiry", "text": "<template text>" }`; 004 renders it in the ticker.

## Colony JSON read by the map (added while building T026, T027)

- `agents[].presence`: an array of presence rows (one per worktree where the agent is awake, or its one house row), each as `PresenceRow` JSON: `state`, `animation` (from `AnimationTable`: `sleeping`, `walking`, `welding`, `standing_with_question_mark`), `place`, `at_house`, `inside_building`, `walk` (`from`, `to`, `started_at`, `ends_at`, `reason`: `arrival`, `done` or `expiry`), `since`, `live`, `note`, `label`.
- `presence_at`: top-level, the snapshot time; the map places a walking figure by it (research R9).
- The map draws by `animation`, so the table stays the one mapping (FR-007), and cuts a roof away by `inside_building` (FR-003). Rows without `state` or `animation` are skipped. Agents with no `presence` are drawn as 004 draws them.

## Amendment 2026-12-16: sleepers (US7)

- **Settings**: `PresenceSettings` also reads `sleep_minutes` from `settings` (default 60 when absent, no schema change), next to `expiry_minutes` and `walk_seconds`. The read window of `PresenceCalculator.Snapshot` is expiry + walk + `sleep_minutes` before now.
- **Rows**: `Snapshot()` keeps, for an agent that has an awake or walking row, a `Sleeping` row (`animation` `sleeping`, `at_house` true, `live` false, labelled by branch) for each worktree whose walk home ended less than `sleep_minutes` ago; an agent with none awake or walking has the one unlabelled sleeping row as before. A center-only agent never has a sleeping row. No field is added to `PresenceRow` or to the colony JSON.
- **The map's reading rule** (added to "Colony JSON read by the map"): a presence row with `animation` `sleeping` is drawn inside the house of its agent: the roof of that house is cut away while at least one such row exists, one figure lies on the floor (the first sleeping row of the agent in worktree-path order, a row with no path first) with the tag `zZZ`; the map draws one sleeper per house (developer, 2026-12-16). A row with any other `animation` is drawn outside the house, in front of it or at its place, and does not open the roof. Rows with no `animation` are skipped as before, and agents with no `presence` array are drawn as 004 draws them (decision D3).
- **Hover** (004's hover-only text rule): a house with a sleeper reads `<Agent> · asleep`; the sleeper reads `<Agent> · <branch> · <worktree path>` (no worktree: `<Agent> · asleep`); an empty house reads `<Agent>`.
- **Ticker lines** are unchanged: arrival, departure and expiry come from place changes, and a sleeper going in or out adds no line.

## Amendment 2026-12-16 (later): no sleepers beside an awake sibling

The developer: "if at least one Hodor is awake, no Hodors should be sleeping." SUPERSEDED 2026-12-16: the **Settings** bullet (`sleep_minutes`, read window expiry + walk + `sleep_minutes`) and the first half of the **Rows** bullet (a `Sleeping` row per worktree that went home within `sleep_minutes`). Now: `PresenceSettings` reads `expiry_minutes` and `walk_seconds` only, the read window is expiry + walk, and `Snapshot()` for an agent that has an awake, walking or waiting row has only those rows, no sleeping row for any other worktree; a worktree walking home keeps its `walking` row until the walk ends and then has no row. An agent with none awake or walking has the one unlabelled sleeping row. The map's reading rule, hover and ticker lines are unchanged.
