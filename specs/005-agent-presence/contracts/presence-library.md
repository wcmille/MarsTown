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
