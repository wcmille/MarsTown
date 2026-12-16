# Contract: `Workplace:` line in agent definition files

This feature fixes the format (spec assumption).

- One line in the agent's definition file in `.claude/agents/`: `Workplace: <type>[, <type>...]`.
- Types are the place registry names (003), lowercase, separated by commas: `feature construction site`, `colony center`, `farm`, `architecture place`, `alien attack site`, `research facility`, `trash area`.
- Order does not matter. Examples: Hodor `Workplace: feature construction site`; Picard `Workplace: colony center`; Wright `Workplace: farm, architecture place`.
- A report names its place with `place_type` (002). With one listed type, `place_type` may be omitted. With several it is required; a missing one puts the agent at its house with a note.
- A type not in the list, or one the map does not have yet, puts the agent at its house with a note, never lost or hidden.
- A missing line means no place: the agent stays at its house (003 warns).
