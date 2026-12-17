# Research: Colony Model

Choices that are technology choices or tough decisions are marked **PROPOSAL** with a recommendation; the developer decides. All have a working default so the build is not blocked.

## R1 Which worktree's files count (PROPOSAL)
- **Decision**: The folder the game was opened on is the authority: its `specs/`, agent files and git state. The main checkout is not consulted on the side.
- **Recommendation**: accept. The developer opens the orchestrator worktree, where the specs and status lines live while work is under way (see Picard note 2).
- **Alternatives**: always the main checkout (stale during orchestration); newest status across worktrees (needs git plumbing, surprising).

## R2 Status normalization (PROPOSAL)
- **Decision**: `Status` is read from the first `**Status**:` line of `spec.md`. The first word (or `In progress`), in any case, may be followed by a date and notes, as in `Built (2026-12-16); owed: ...` or `Done (2026-12-16): ...`. `Draft` gives Draft; `Planned`, `In progress`, `Built` and `Done` give Planned (the spec has passed the developer's gate). Built and Done do not change the stage, which follows the artifacts (R3), and the store's `spec_status` copy stays Draft or Planned. The raw line text is also returned as `status_text`. A missing line gives Draft and a warning; an unrecognized word gives Draft and a warning. Updated 2026-12-16 (developer decision): `Built` added; a test opens this repository's colony and expects no `status-unrecognized`. Amended 2026-12-16 (developer goal: other repositories viewable without bespoke changes): `Implemented` is a synonym of `Built` and also gives Planned; it is a generic speckit word (Starcross uses it for 47 specs), not a special case; the text is still returned verbatim in `status_text`; tasks T058 and T059.
- **Rationale**: the spec says status is Draft or Planned only, and the store accepts only those two for `spec_status`.
- **Recommendation**: accept. **Alternative**: model more states (not allowed by the spec).

## R3 Stage and counts
- **Decision**: stage from files present in the spec folder: only `spec.md` is blueprint; plus `plan.md` is hologram; plus `tasks.md` is annotated hologram; `tasks.md` with at least one done task is solid. Tasks are lines matching `^\s*- \[( |x|X)\] T\d+`. Zero task lines means "no tasks yet": counts 0/0, `placeholder_height` true. `progress` is done over total, 0 when total is 0. The true count is always reported (no cap).
- **Alternatives**: read speckit's own checklists (not needed by the spec).

## R4 Agent definition files
- **Decision**: files are `.claude/agents/*.md` under the opened folder. Name comes from the front matter `name:` with the first letter capitalized (`hodor` is `Hodor`); reports are matched to agents case-insensitively. `Workplace:` is a line starting with that word; its value is split on commas and the word "and", each part lower-cased and joined with hyphens (`construction site` is `construction-site`). Missing name or missing `Workplace:` line gives a warning and an agent with no place. None of today's files has a `Workplace:` line, so every agent warns until feature 5 adds them.
- **Coordination**: spec 003 says feature 5 fixes the line's format; spec 005 FR-002 and its assumptions say the same. The lenient parse above accepts any reasonable format, so the two do not block each other. Feature 5's tasks must add the lines to the agent files.

## R5 Trash rule (settled here; feature 10 may refine)
- **Decision**: one trash item per (a) git worktree, other than the opened one, whose path no longer exists (git marks it prunable), or whose branch is merged into the default branch and has no live agent report in it; (b) local branch, other than the default branch and other than the opened one's, merged into the default branch with a tip different from the default's and not the branch of a live worktree. The default branch is `main`, else `master`; neither found gives no branch trash and a warning. A worktree item and its branch item are separate items.
- **Refined by feature 010 (2026-12-16)**: `TrashRules` now applies 010 research R2: every linked worktree (its branch counted with it) and every branch no worktree has checked out is trash, with reason `path-missing`, `merged`, `unmerged` or `detached`; a live worktree and the opened one are trash too (010 shows them as keep or ask), so the trash is the same from every worktree. Without a default branch, branches are still left out.
- **Known limit**: a branch cut from the default tip with no commits yet is "merged" but has the same tip, so it is excluded by the tip rule; a fast-forward merged branch is therefore not trash. Feature 10 decides if that matters.
- **Alternatives**: age-based rules (needs clocks, breaks SC-004).

## R6 Place resolution
- **Decision**: an agent's place is its house unless its latest report is live (not `done`, age under the store's expiry, boundary as in 002 A2). With a live report: if `place_type` is present it must be in the agent's `Workplace:` list, else a warning and home; if absent and the report names a feature and the list has `construction-site`, the place is that feature's construction site; if absent and the list has exactly one type, that type; otherwise home. A construction site for a feature with no spec gives a warning and home. Place ids: `construction-site:<feature>`, `house:<agent>`, singletons by type name.
- **Places listed**: always `colony-center` and `data-core`; a `construction-site` per feature; a `house` per agent; `trash-area` when trash exists; any other type only when an agent is there.
- **Registry**: the eight types of FR-006 plus `architecture-place`, which spec US2 scenario 6 needs (Wright). Spec FR-006 is amended in this planning pass to list it.

## R7 Headless interface and MCP (PROPOSAL on scope)
- **Decision**: one list `ToolDefinitions` (name, description, JSON input schema, handler). The command dispatches on it; `marstown tools` prints it in MCP tool-definition shape (`name`, `description`, `inputSchema`). No MCP server is built and no package is added; a stdio server would need a package not in the local cache.
- **Recommendation**: accept; building the server is a later decision when Claude is actually connected (feature 7).
- **Alternatives**: the official C# MCP SDK (a download, so needs approval).

## R8 Recording refusals and decisions
- **Decision**: no new store kinds. A refusal is a `decision` report: `actor` `watney`, `agent` `Watney`, `detail` `{action, actor, refused: true, reason}`, `feature` when the action names one. Mark Planned by the commander is a `spec_status` report: actor `commander`, agent `Commander`, `detail` `{status: "Planned", changed_by: "commander", changed_at}`. A Watney message is a `narration` report with actor `watney`. The status sync writes `spec_status` with actor `watney`, agent `StatusSync` and `detail.changed_by` taken from `git blame` of the status line (author name; `uncommitted` when the line is not committed).
- **Rationale**: 002 A4 and A5 already fit this; no template version 2 needed.

## R9 Actors are claimed (PROPOSAL, security)
- **Decision**: the actor in a command or tool call is the caller's claim, as in 002 A5; the model does not authenticate it. The protection is that game tools refuse non-commander actors, and out-of-game edits are caught by the sync and flagged for review (FR-014).
- **Recommendation**: accept. A real guarantee would need OS-level identity or signed commits and is out of scope.

## R10 Status sync and review flags
- **Decision**: sync compares each spec's file status with `v_spec_status`. A difference writes a `spec_status` event. The first sync of a spec that has no store copy writes a baseline and raises no flag. A change from an existing copy, whose author is not recorded as `commander`, gives a review flag (`feature`, `from`, `to`, `changed_by`) that stays in the colony while the latest `spec_status` event for that feature was written by the sync; a later commander decision for the feature clears it.
- **PROPOSAL**: where the developer acknowledges a flag without changing the status (a button on the colony desk) belongs to feature 6; until then the flag stays. Recommendation: accept.

## R11 Store reader
- **Decision**: `IStoreReader` with four calls: latest event per agent, spec statuses, Watney narration events (latest 50, oldest first, bounded output), live reports per worktree; and `IStoreWriter` with one call, `Report(json)`, used for refusals, decisions, Watney messages and the status sync. `StoreReader` and `StoreWriter` implement them over the 002 library; one in-memory fake implements both for tests. Liveness uses the store's expiry setting and `IClock`.
- **Alternatives**: SQL straight from this library (duplicates 002's views and expiry rule).

## R12 Determinism of the JSON
- **Decision**: written with `Utf8JsonWriter` by hand in fixed property order, LF line endings, no indentation by default (`--pretty` for people). Lists ordered: features by number then name (unnumbered after, by name); agents by name; places by type then id; objects by kind then id; trash by kind then name; warnings by code, subject, message. Paths are relative to the opened folder with `/`; trash names use folder and branch names, never absolute paths.

## R13 Test project layout
- **Decision**: new `MarsTown.Colony.Tests` with the three harness files linked from `MarsTown.Store.Tests/Harness`, because a test project should not reference another test project and copying would drift.
- **Alternative**: move the harness into a shared test-support project (cleaner, touches feature 002's project; suggest to Wright later).

## Template v2 asks (from `specs/002-colony-store/contracts/template-v2.md` section 9)

## R14 Reserved agent names
- **Decision**: `Commander`, `Watney`, `StatusSync`, `MarsTown` (case-insensitive) are reserved. Reports from them stay in the store but the colony gives them no agent entry, no house, no place and no `agent-unknown` warning.

## R15 Registrable permission table
- **Decision**: `PermissionTable` is an instance with `Register(action, actors)`. Names are kebab-case; duplicates and bad names throw. Later features register their rows at start-up (list in tasks T042). The `act` payload names the feature as `feature`.

## R16 Action gate
- **Decision**: optional `IActionGate.Check(action, actor, feature)` is consulted before the table (spec 013 uses it). It can only refuse; a refusal uses the same shape and is recorded as a `decision` event. **Recommendation**: accept.

## R17 Colony JSON contributors
- **Decision**: `IColonyContributor` receives a read-only `ColonyContext` (the derived colony and the store reader) and may add: a top-level key, extra fields on `agents[]`, `places[]` and `trash[]` items, and extra `objects[]` of registered kinds. Order of registration is order of output; a failing contributor yields warning `contributor-failed`. The registry names and `kinds` stay owned by 003. Used by 005 (`agents[].presence`), 006 (`desk`), 009 (alien objects), 010 (`trash_pile`), 011 (facility state), 014 (`places[].findings`).

## R18 Destroyed houses and facility
- **Decision**: `IStoreReader.SubjectStates()` returns the latest shape-5 state per subject (002's `v_subject_state`). A house whose state is `destroyed` is hidden (agent stays, `house` null, no `house` object); the `research-facility` place gets `locked` true when its latest state is `destroyed`. A newer `built` event restores it.
