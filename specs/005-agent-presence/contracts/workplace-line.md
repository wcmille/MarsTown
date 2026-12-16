# Contract: `Workplace:` line in agent definition files

This feature fixes the format (spec assumption). Since 2026-12-16 the per-agent lists live in `docs/Agent_Workplaces.md` (`- <agent>: <type>[, <type>...]`), and a `Workplace:` line in an agent file, if present, takes precedence.

- One line in the agent's definition file in `.claude/agents/`: `Workplace: <type>[, <type>...]`.
- Types are the place registry names of 003 (lowercase, hyphenated: `construction-site`, `colony-center`, `farm`, `architecture-place`, `alien-attack-site`, `research-facility`, `trash-area`, and from 014 `audit-office`, `review-office`), separated by commas. The line may also spell a name with spaces (`construction site`); 003's parser lowercases it and joins words with hyphens, so both forms mean the same type. Write the hyphenated form in new lines. The words `feature construction site` earlier in this plan are not a type: the type is `construction-site` and the place id is `construction-site:<feature>`.
- Order does not matter. Examples: Hodor `Workplace: construction-site`; Picard `Workplace: colony-center`; Wright `Workplace: farm, architecture-place`.
- A report names its place with `place_type` (002), written as the registry name; readers normalize case, spaces and underscores before comparing. With one listed type, `place_type` may be omitted. With several it is required; a missing one puts the agent at its house with a note.
- A type not in the list, or one the map does not have yet, puts the agent at its house with a note, never lost or hidden.
- A missing line means no place: the agent stays at its house (003 warns).
