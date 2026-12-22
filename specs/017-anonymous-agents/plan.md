# Implementation Plan: Anonymous agents (017)

**Spec**: [spec.md](spec.md) | **Date**: 2026-12-22 | **Status of the spec**: Draft (the developer moves it to Planned)

## Summary

Helpers with no definition file are recorded today with a warning and never drawn. This feature turns their reports into presence rows of a new kind (anonymous), carries them in the colony JSON beside the named agents, and draws each as a bright red figure that is created at the colony center, walks to the plot of its file, the building of its feature or stays at the center, and walks back to the center and vanishes when it is done or goes quiet. The Claude Code hook (016) is extended so that subagents with no definition file report `started` and `done`. No report template change: the file and the instance id ride in free `detail` keys.

## Technical context

- C# on .NET, Windows only (constitution II). xUnit, fast and headless; no new project, no new package, no asset file (004 FR-013).
- Touched projects: `MarsTown.Presence` (rules, rows, ticker), `MarsTown.Colony` (the JSON field), `MarsTown.Scene` (reader, view, palette, spots, drawing, labels), `MarsTown.Projects` (hook script, template), `MarsTown.Game` (golden candidates only), `MarsTown.Store` (pin test only).
- Landing order: Floyd's fixes of 2026-12-22 come first (agent names match case-insensitively everywhere; `PresenceRules.IsPicard` replaces `IsCenterOnly`). The hook lowercases names, so anonymous names are compared case-insensitively from the start. T001 checks that the base has them.

## Constitution check

- I: it shows work the map knew about and hid. Pass.
- II: Windows desktop, C#. Pass.
- III: every task below starts with a failing test (or, for a pin, shows the pin can fail by breaking the code on purpose). The hook script is PowerShell, tested through the existing shim harness. Pass.
- IV: the style guide gains the anonymous figure and its red (`docs/style-guide/agents.md`, Markdown first) and the HTML mirror is regenerated; the spec's decisions are recorded in `spec.md`.

## Design

### Facts that shaped the plan (research.md has the lines)

- An agent with no definition is built as `AgentInfo(known: false)` with an `agent-unknown` warning (`ColonyDeriver.AddAgents`) and has no house, place or map object. The warning stays (FR-001).
- Presence groups reports by `agents.Find(r.Agent)?.Name`, so reports with no definition fall under the null key (`PresenceCalculator.Snapshot`), where today they only become `agent-unknown:` strings.
- Farm plots are per file, not per folder (`FarmDeriver`: one `Plot(Path, Label, Weight, State, Rect, Members)` per file, small files grouped as `group:N` with `Members`). The spec says "that file's plot" and the plan keeps it: match the reported path to `Plot.Path` or `Members`.
- `StoredReport` does not carry `detail`; it needs `File` and `InstanceId`.
- The store accepts unlisted `detail` keys for `started` and `progress` (no `DetailRules` entry), so no template change.
- The scene keeps its own reserved-name copy (`ColonyReader`), `MapPlaces.NoHouse` is a separate list, and the scene's agent code (`AgentSpots`, `PresenceDrawing`) iterates `view.Agents` with a house fallback.

### Anonymous rows (US1, US4, US5; FR-001 to FR-005, FR-010, FR-011, FR-015)

- `AnonymousAgents` (new, `src/MarsTown.Presence/AnonymousAgents.cs`): picks from `reports[null]` the reports whose name is not reserved (shared `Colony.Registry.ReservedNames`, case-insensitive, trimmed), and groups them by worktree, lower-cased name and instance id (D1: `detail.agent_id` when given; without it one figure per name and worktree). A blank name groups under the display name "" (drawn "Anonymous").
- `AnonymousRules` (new, `src/MarsTown.Presence/AnonymousRules.cs`) turns one group's reports (oldest first) into at most one `PresenceRow`, from the same clock and settings as `PresenceRules` (expiry 30 minutes, walk 10 seconds):
  - Place of one report: file known and inside the repository (`RepoPath.Normalize`, FR-010) gives `farm`; else a feature that has a building (`IPlaceDirectory.Resolve("construction-site", feature)` non-null, FR-011) gives that place; else none.
  - The agent's place is the place of its latest report that gives one (D4); a later report with none leaves it. With no place it stays at `colony-center`.
  - The first report in the group starts a walk `colony-center` to place (`WalkReason.Arrival`) of the walking time; a later changed place starts a walk from the previous place. With no place there is no walk.
  - `done` or expiry gives a walk place to `colony-center` (`WalkReason.Done` or `Expiry`) ending at `at + walk`; after `EndsAt` there is no row. An agent already at the center and done has no walk and no row from the next refresh. A group read after its end (a game opened late) gives no row (US5 sc.5).
  - A developer question (005 FR-016) gives state `WaitingForDecision` at the place.
  - Never `Sleeping`, never `AtHouse`, never `InsideBuilding` (a figure at a building shows the cutaway like a named one, so `InsideBuilding` follows the named rule for working at a building).
- `PresenceRow` gains `Anonymous` (bool, default false) and `File` (string?, the normalized file when the place came from a file); `ToJson` writes them only when set, so named rows keep their exact JSON. `Label` is the display name; `Agent` is the lower-case name.
- `PresenceCalculator.Snapshot` appends the anonymous rows after the named rows, ordered as the farm orders its rows (worktree path ordinal, a row with no path first, then name) so spots are stable.
- The `agent-unknown` warning in `UnknownAgents` and in `ColonyDeriver` stays word for word.

### Colony JSON (FR-014, contracts/)

- `PresenceContributor` writes a top-level `anonymous_presence` array of the anonymous rows (the row JSON plus `"anonymous": true`, `"name"` and `"file"` when set), absent when empty. Named agents' `agents[].presence` is untouched. See `contracts/colony-anonymous-presence.md`.

### Scene (US1 to US6; FR-006 to FR-009, FR-012)

- `ColonyReader` reads `anonymous_presence` into `ColonyView.Anonymous` (a list of `PresenceView` with `Name`, `File`); missing means empty (an older colony JSON). Its reserved-name copy is replaced by the shared list.
- `AgentSpots.Rows()` and `FarmSlots` take the anonymous rows as extra rows after the named rows at each place, in the order above; the place anchor of `farm` with a `File` is the center of that plot's rectangle when the farm layer has the plot (`AnonymousPlot.Find(file, farm)`), else `FarmFigureTile` as today; a figure alone at a place stands where a named one would (005 FR-027).
- `PresenceDrawing.Figures` draws anonymous rows with no house: `AtHouse` never applies; the walk ends resolve `colony-center` through `ColonyCenterDrawing.Spot`.
- `Palette.Anonymous` = `#FF2A2A` (D5), set once. Not-by-color-alone (004 FR-016): the figure has no initial letter and carries a small white mark chosen in the mockup (T013), and no state tag differs from named ones (`>>`, `*`, `?` stay).
- `FigureLabels`: object id `anon:<name>:<row>`; hover text "Anonymous · <name> · <branch>" and "at <place>" when it has one; "Anonymous" alone with no name. No text otherwise (hover-only).
- No existing golden changes: anonymous rows exist only when the colony JSON has them.

### Hook (US7; FR-014, D2, D3)

- `marstown-hook.ps1` (and its template copy in `src/MarsTown.Projects/Templates/`, kept byte-identical): when `<project>\.claude\agents\<name>.md` is absent the script no longer exits; it reports `started` or `done` with `agent` = the name, `detail.agent_id` when the input has `agent_id`, and the message "<name> started (reported by the MarsTown hook)". The name check stays strict (`^[A-Za-z0-9][A-Za-z0-9_-]*$`); a missing or unusable name reports under the name `anonymous`. Named agents behave exactly as today.
- File from the hook (D3, US7 sc.2): the SubagentStart and SubagentStop inputs carry no file. The plan reads a file path only from a field the input is documented to carry (`tool_input.file_path`) and treats it as unverified until the documentation check of T022 (as 016 R15 did). If the documented events do not carry it, hook-reported helpers have no file, go by feature or stay at the center, and the file path comes only from agents that report `detail.file`. Nothing else of any tool input is ever read or sent.
- The hook always exits 0 and prints nothing Claude Code reads as a decision (016 FR-032).

### Ticker (FR-013, D7)

`TickerLines.Diff` gives anonymous rows the same Arrival and Departure lines with a fixed template and the display name, and folds more than 3 arrivals in one refresh into "N helpers arrived". Expiry uses the Expiry kind.

### Documents and images

- Mockup `docs/mockups/2026-12-22/Anonymous.html` and `.png` (US6; the gate before drawing, as 010 T034): the red figure beside a named agent at the center, on a building, on a plot, walking, hovered, in grayscale, and crowded (12).
- `docs/style-guide/agents.md` section "Anonymous agents" with the red, the mark, the hover text; the HTML mirror regenerated; the red also named in `docs/style-guide/index.md` color notes if it has a color list.
- Golden candidates in `tests/MarsTown.Game.Tests/Golden/candidates/` (`anonymous-center`, `anonymous-building`, `anonymous-plot`, `anonymous-crowd`, `anonymous-hover`), their tests skipped by name; Picard promotes under the optimistic image policy.

## Risks and notes

- The Claude Code hook event fields are not verified here (016 R15 is still owed a live run); the plan degrades to no file from the hook, and says so.
- A subagent started by Picard and one started by a named agent look the same to the hook; the spec's D2 answer (any agent created by Picard that is not named) is read as "any subagent with no definition file in the project".
- A start event that never gets a stop leaves a figure until the 30-minute expiry (seen in Starcross at 07:08 on 2026-12-22); the expiry walk handles it.
- `PresenceRow` is a positional record used widely; the two new members are init properties with defaults so no call site changes.
