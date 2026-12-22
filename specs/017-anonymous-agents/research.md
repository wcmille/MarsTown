# Research: Anonymous agents (017)

Facts read from the code at `main` 49050a0 (2026-12-22) and decisions taken from them. Lines are as of that commit.

## R1 Where an unknown agent is dropped

- `src/MarsTown.Colony/ColonyDeriver.cs:213-252` (`AddAgents`): an agent in the store with no definition and not reserved becomes `AgentInfo(known false)` with the `agent-unknown` warning; `AddAgentObject` (254-263) runs only for known agents, so it has no house, place or map object.
- `src/MarsTown.Colony/Registry/ReservedNames.cs:7-12`: `Commander`, `Watney`, `StatusSync`, `MarsTown`, case-insensitive. `PresenceCalculator.cs:19-20` reads the same list.
- `src/MarsTown.Scene/ColonyReader.cs:17-20` keeps its own copy and `ReadAgent` (147-157) drops reserved or blank names; `MapPlaces.NoHouse = {"Watney"}`.
- `PresenceCalculator.Snapshot` (27-70) groups with `ToLookup(r => agents.Find(r.Agent)?.Name)`; reports with no definition land under the null key and only become `agent-unknown: <name>` strings (73-81). Decision: route the null group (minus reserved names) to the new anonymous rules; keep the strings.

## R2 Presence rules and rows

- `PresenceRow` (`PresenceSnapshot.cs:30-47`): Agent, WorktreePath, Branch, State, Place, AtHouse, InsideBuilding, Walk, Since, Live, Note, Label. `Walk(From, To, StartedAt, EndsAt, Reason)`, `WalkReason {Arrival, Done, Expiry}`. `AgentState {Sleeping, Walking, Working, WaitingForDecision}`.
- `PresenceRules` (`Row`, `Place`, `Finished`, `Present`, `Expired`, `ReadStart`, `Make`) turns reports into rows for a defined agent and assumes a house for every walk. Decision: do not bend it; add `AnonymousRules` beside it, reusing `PresenceSettings` (expiry, walk), `IPlaceDirectory` and the clock (FR-015).
- `ReadStart` is twice the expiry plus the walk, so a finished anonymous agent's last walk is always inside the read window.
- Floyd's fixes of 2026-12-22 (Picard-only `IsPicard`, case-insensitive agent filter) are prerequisites; the hook lowercases names.

## R3 Scene

- Figures: `PresenceDrawing.Figures` (:50-85), `PresenceFigure` (:93-141), `WalkSpot` (:188-201), `Fraction` (:232-241), `Frame` (:158, 4 frames of 125 ms). Spots: `AgentSpots.Rows()` (:90-113), `FarmSlots` (:191-199), `PlaceAnchor` (:131-160). Standard figure: `AgentDrawing.Standing` (:54-62, body in `color`, helmet, visor, initial letter). Colors: `Palette.Agent(name, index)` (`Palette.cs:84-86`).
- Labels: `FigureLabels.Add` (:9-35), ids `"agent:" + name.ToLower()`, `FigureId.Agent`, `Hover.cs`.
- Not by color alone is a project rule with its own tests (`NotByColorAloneTests`, `SleepingNotByColorTests`). `Pins/SceneOutputPinTests` and `scene-pins.txt` pin draw lists per object kind; anonymous rows add no named-kind output.
- Decision: anonymous rows are separate from `view.Agents` (no house, no `AgentInfo`), carried as `ColonyView.Anonymous`, and fed into the same spot ordering as extra rows.

## R4 Farm plots

- `FarmDeriver.cs:62-83`: one `Plot` per file (`Path`, `Label`, `Weight`, `State`, `Rect`, `Members`); files under the small fraction are one plot `group:N` (:88-97). `FarmDrawing`/`FarmLayer`: object id prefix `farm-plot:<path>`.
- There is no folder-to-plot lookup. Decision: `AnonymousPlot.Find(file, farm)` matches a normalized path to `Plot.Path` (ordinal, case-insensitive on Windows) or a member; the figure stands at the center of that plot's rectangle on the ground; a stale or empty farm or no match gives the farm's own spot (`FarmFigureTile`). This corrects the first draft of the spec, which said "folder".

## R5 Store

- `DetailRules` (`Schema/DetailRules.cs:57-71`) has no rule for `started` and `progress`, so `detail.file` and `detail.agent_id` are accepted at template 1 and 2; `ReportValidator.CheckDetail` only needs an object without duplicate keys. Decision: no template change; add a pin test that proves it. `StoredReport` (`Presence/StoredReport.cs:7-17`) drops `detail`; add `File` and `InstanceId` read in `From(row)`.
- `schema.sql` insert trigger: the validator runs the same `DetailRules` SQL; T001 confirms by an insert through the harness.

## R6 Hook

- `.marstown/tools/marstown-hook.ps1` is byte-identical to `src/MarsTown.Projects/Templates/marstown-hook.ps1`. It takes `$Kind` `started` or `done`, reads `agent_type` (regex `^[A-Za-z0-9][A-Za-z0-9_-]*$`) and `cwd`, exits 0 at line 33 when `.claude\agents\<name>.md` is missing, lowercases the name, and sends `{template_version 2, actor agent, agent, kind, message}` from the project folder. It sends no feature, place or detail.
- Tests: `tests/MarsTown.Projects.Tests/HookScriptTests.cs` (shim `marstown.ps1` logging args, cwd and stdin); `An_agent_without_a_definition_file_sends_nothing` (general-purpose, `..\..\tester`, `tester.md`, "") must change: a plain name now reports, a path-like or blank-after-trim name still sends nothing or reports as `anonymous` (decision: unusable names report as `anonymous`; the path-like ones are the injection cases and send the name `anonymous`, never the raw text).
- The provisioned `.claude/settings.local.json` already has SubagentStart and SubagentStop hooks (016 P13); no new event is provisioned in this feature.
- Unverified: whether the hook input carries `agent_id` or a tool file path. 016 R15 documents only `agent_type` and `cwd` as read. Decision: read `agent_id` when present, a file only if T022's documentation check finds it (R8: it does not, for these events).

## R7 Tests and images

- Presence scenario harness: `tests/MarsTown.Store.Tests/Scenarios/Presence/` with `Fakes.cs` (`FakeAgentDirectory`, `FakePlaceDirectory`), `PresenceScenario`, `TestClock`. Colony: `tests/MarsTown.Colony.Tests`. Scene: `tests/MarsTown.Scene.Tests` (Fixture, `ColonyReaderTests`). Goldens: `tests/MarsTown.Game.Tests` (`GoldenTests.AssertGolden`, candidates in `Golden/candidates/`, tests skipped by name until promoted).

## R8 What the hook input carries (T022, documentation check, 2026-12-22)

Read: the Claude Code hooks reference, https://code.claude.com/docs/en/hooks (sections SubagentStart, SubagentStop, PreToolUse, PostToolUse and the common input fields), on 2026-12-22. No live run.

- SubagentStart: the common fields (`session_id`, `transcript_path`, `cwd`, `hook_event_name`) plus `agent_id` ("the unique identifier for the subagent") and `agent_type`. No file path.
- SubagentStop: `stop_hook_active`, `agent_id`, `agent_type`, `agent_transcript_path`, `last_assistant_message` (and the parent session's background tasks). No file path of a tool; `last_assistant_message` is text and is never read.
- PreToolUse and PostToolUse: `tool_name`, `tool_input`, `tool_use_id` (PostToolUse adds `tool_response`); `tool_input.file_path` is documented for Write, Edit and Read and is always absolute. Inside a subagent these events carry `agent_id` and `agent_type`.
- Decision: the provisioned SubagentStart and SubagentStop hooks carry no file, so the hook sends no `detail.file`; hook-reported helpers go by feature or stay at the colony center, and `detail.file` comes only from helpers that report it (the spec's fallback, D3). A file from the hook would need a new PostToolUse hook (a report on every tool call, an absolute path made relative to the project); that is a new provisioned event, outside this feature's plan, and is left as decision D8 for the developer. `agent_id` is read (D1).
- Owed: a live Claude Code run with a subagent that has no definition file (with 016 T046).

## Decisions taken (beyond the spec's D1 to D7)

- E1: rows are anonymous when the name has no definition, is not reserved, after trim and case-insensitive match; a blank name is displayed "Anonymous".
- E2: the colony JSON carries a separate `anonymous_presence` array (R1, contracts).
- E3: a path-like or illegal `agent_type` is never sent; the hook reports `anonymous` instead.
- E4: the hook sends `detail.agent_id` only when it is a string of 1 to 64 safe characters.
