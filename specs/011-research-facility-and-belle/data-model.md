# Data Model: Research Facility, Houses and Belle

The game keeps no table of its own (FR-008, FR-017). Everything is a file in the project folder or an event in the store.

## House (derived, owned by feature 3)

A house exists when `.claude/agents/<name>.md` exists. Houses are not stored here; this feature creates or removes the files.

## Agent template (written by Build house)

| Artifact | Path | Content |
|---|---|---|
| Definition file | `.claude/agents/<lowercase name>.md` | front matter `name`, `description` (the job), `model`; a `Workplace: <type>` line; short brief |
| Notes file | `docs/<Job>_Notes_<Name>.md` | empty notes heading |
| Table row | `docs/Characters.md` (characters table) | `| Name | Job | [file] (path: ../.claude/agents/file.md) | `notes path` |` |

Input: `name` (R3 rules), `job` (1-100 characters, non-blank, no line breaks, no pipe character), `workplace_type` (a type in feature 3's place registry; not `colony center`, which belongs to Picard).

## Demolition plan (computed, never stored)

| Field | Meaning |
|---|---|
| `agent` | name from the table row or definition file |
| `definition_file` | path to be removed |
| `table_row` | the row text to be removed (or null) |
| `notes_file` | path to be archived (null when none exists) |
| `archive_path` | unique destination under `docs/lessons/<Name>/` |
| `working` | true when the agent is working now (blocks execution) |
| `text` | the confirmation text naming all of the above |

## Research facility

- State `locked` or `built`: `built` when the directory `research/` exists (R8). Derived at every colony derivation.
- Build creates: `research/README.md` plus Belle's three artifacts (definition, notes, table row) from Belle's template, as one transaction.
- Demolish moves `research/` to `docs/lessons/Belle/<date>-archived-research/` (proposal 1).
- Rules: build is refused when built already or Belle's name is in use; demolish is refused when locked, or while `.claude/agents/belle.md` exists (FR-018).

## Download request and approval (store events, no new tables)

| Event | kind | place_type | detail |
|---|---|---|---|
| request (by Belle) | `question` | `research facility` | `request: "download"`, `download_id`, `title`, `size_kb` |
| approval (by developer) | `decision` | `research facility` | `approval: "download"`, `download_id` |

Pending = a request whose `download_id` has no approval event. State: pending -> approved (never back). Beacon `download-approval` is shown at the colony center while any are pending.

## Action events (store, kind `decision`, actor `commander`, agent `Developer`)

`detail.action` is one of `build-house`, `demolish-house`, `build-facility`, `demolish-facility`, `approve-download`; `detail.result` is `done`, or `refused` with `detail.reason`.

## State transitions

- House: absent -> (build) present -> (demolish confirmed and agent idle) absent.
- Facility: locked -> (build) built, Belle present -> (demolish Belle's house) built, no Belle -> (demolish facility confirmed) locked.
