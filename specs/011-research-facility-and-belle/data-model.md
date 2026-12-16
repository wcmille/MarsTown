# Data Model: Research Facility, Houses and Belle

The game keeps no table of its own (FR-008, FR-017). Everything is a file in the project folder or an event in the store. Nothing is ever deleted by this feature: a demolished house or facility is a `destroyed` state event, and the files stay (commander decision, research.md).

## House (derived, owned by feature 3)

A house is shown when `.claude/agents/<name>.md` exists and the agent's latest house state event is not `destroyed` (no event counts as built). A destroyed house and its agent are hidden. Houses are not stored here.

## Agent template (written by the first build of a house)

| Artifact | Path | Content |
|---|---|---|
| Definition file | `.claude/agents/<lowercase name>.md` | front matter `name`, `description` (the job), `model`; a `Workplace: <type>` line; short brief |
| Notes file | `docs/<Job>_Notes_<Name>.md` | empty notes heading |
| Table row | `docs/Characters.md` (characters table) | `| Name | Job | [file] (path: ../.claude/agents/file.md) | `notes path` |` |

Input: `name` (R3 rules), `job` (1-100 characters, non-blank, no line breaks, no pipe character), `workplace_type` (a type in feature 3's place registry; not `colony center`, which belongs to Picard). A rebuild of a destroyed house reuses the existing files and ignores `job` and `workplace_type`.

## State event (store, kind `decision`; changes a house or the facility)

| Event field | Value |
|---|---|
| `actor` | `commander` |
| `agent` | `Commander` (never the house's agent) |
| `detail.action` | `build-house`, `demolish-house`, `build-facility` or `demolish-facility` |
| `detail.subject` | `house` or `facility` |
| `detail.agent` | the house's agent name (houses only; Belle's for the facility's house event) |
| `detail.state` | `built` or `destroyed` |
| `detail.result` | `done` |

State per (`subject`, `agent`): the latest event by id wins; no event means built for a house, and for the facility see below. A later `built` supersedes `destroyed` and the reverse. Refusals are events with `detail.result` `refused` and `detail.reason`, and no `detail.state`.

## Demolition plan (computed, never stored)

| Field | Meaning |
|---|---|
| `agent` | name from the table row or definition file (houses) |
| `kept_files` | definition file, notes file (or null if none exists), table row: all stay on disk |
| `working` | true when the agent is working now (blocks execution) |
| `text` | the confirmation text: names the agent, says the house will be destroyed and hidden, lists each kept file and the table row, says nothing is deleted and that building it again restores it |

## Research facility

- State `locked` or `built`: the latest facility state event wins; with no event, `built` when the directory `research/` exists and `locked` otherwise (a `research/` folder with no `built` event counts as built).
- First build creates (only what is missing) `research/README.md`, Belle's definition, notes and table row from Belle's template as one transaction, then records a facility `built` event and a `built` event for Belle's house. A rebuild after a demolition records those two events only.
- Demolish records a facility `destroyed` event; `research/` and Belle's files stay.
- Rules: build is refused when the facility is built already; demolish is refused when locked, or while Belle's house stands (her definition file exists and her latest house event is not `destroyed`) (FR-018).

## Download request and approval (store events, no new tables)

| Event | kind | place_type | detail |
|---|---|---|---|
| request (by Belle) | `question` | `research-facility` | `request: "download"`, `download_id`, `title`, `size_kb` |
| approval (by developer) | `decision` | `research-facility` | `approval: "download"`, `download_id` |

Pending = a request whose `download_id` has no approval event. State: pending -> approved (never back). Beacon `download-approval` is shown at the colony center while any are pending.

## State transitions

- House: absent -> (first build) built -> (demolish confirmed, agent idle) destroyed, files stay -> (build again) built.
- Facility: locked -> (build) built, Belle built -> (destroy Belle's house) built, no Belle -> (demolish confirmed) locked, `research/` stays -> (build again) built.
