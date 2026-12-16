# Agent workplaces

Where each named agent works in the colony. This file is the colony model's source for workplaces, so the agent definition files in `.claude/agents/` are not edited for it. Markdown is definitive.

## Format

- One line per agent: `- <agent file name without .md>: <place>[, <place>...]`
- The agent name is the file name in `.claude/agents/`, lowercase (`hodor`).
- Places are registry names, lowercase and hyphenated. The first place is where the agent stands when it works. Order otherwise does not matter.
- A `Workplace:` line inside an agent definition file, if one ever exists, takes precedence over this file for that agent.
- An agent with no entry, or a place not in the registry, is shown at its house and the colony model records a warning.

## Workplaces

- picard: colony-center
- hodor: construction-site
- wright: farm
- floyd: alien-attack-site
- carol: trash-area
- scrooge: audit-office
- xavier: review-office

Wright works only at the farm (developer decision, spec 014 D11). Scrooge stands at the building of the feature his report names, as Hodor does; the audit office is where he works when the report names no feature or one with no building (spec 014 FR-012). Xavier works at the review office.
