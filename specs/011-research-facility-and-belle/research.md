# Research: Research Facility, Houses and Belle

Items marked PROPOSAL need the developer's decision; each has a recommendation, and the plan follows the recommendation until told otherwise. Nothing is left as NEEDS CLARIFICATION.

## Commander decision (2026-12-16, relayed by Picard): nothing is deleted
Demolishing a house or the research facility deletes and moves nothing. It records a `destroyed` state as a store event, and the game then hides the house (and its agent) or shows the facility locked. The files stay on disk: the agent's definition file, notes file and table row, and `research/`. Building again records a new `built` state that supersedes the destroyed one. This replaces the earlier "archive to `docs/lessons/`" design (old R6 and R8) and the idea that demolish removes files. The spec still says files are removed and notes archived (FR-004, FR-005, US2 sc.3, SC-003, US3 sc.7, FR-017, edge cases on archive names); those lines need a spec change by Picard or the developer (listed in the report).

## R1 Where the code lives
- **Decision**: One new library `src/MarsTown.Houses` (references `MarsTown.Store` only) and one test project `tests/MarsTown.Houses.Tests`. Houses are derived by feature 3's model from the agent files and the latest `built` or `destroyed` state event (R6); this library creates the files on a first build, records the state events, and holds the facility and download-approval rules.
- **Rationale**: Feature 3's model is headless and derives; writing files is a different job and keeps the model free of file mutation. Two projects, each justified.
- **Alternatives**: Add the code to feature 3's model library (mixes derive with mutate; 003 is not planned yet).

## R2 Files created by building a house
- **Decision**: For a house named `Ada` with job `Code review` and workplace type `farm`:
  - definition: `.claude/agents/ada.md` (name lowercased), from `Templates/agent.md` with a front matter `name`, `description` (the job), `model: sonnet`, and a `Workplace: farm` line (the line format is fixed by feature 5; see R9);
  - notes: `docs/<Job>_Notes_<Name>.md`, job words capitalized, stripped to letters and digits and joined by `_` (job `Code review` gives `docs/Code_Review_Notes_Ada.md`), matching the existing names such as `docs/Quality_CSharp_Notes_Floyd.md`; started empty from `Templates/notes.md`;
  - table row appended after the last row of the table in `docs/Characters.md`: `| Ada | <job> | [ada.md] (path: ../.claude/agents/ada.md) | `docs/Code_Review_Notes_Ada.md` |`.
- **Rationale**: Matches the files the repository already uses (docs/Characters.md, docs/Agent_Standard.md patterns), so the model derives the house with no new reader.
- **Alternatives**: A separate houses list file (violates FR-008).

## R3 Name rules (FR-002)
- **Decision**: A name is valid when, after trimming, it has 1 to 64 characters, each a letter, digit, hyphen or underscore, and it is not a Windows reserved device name (`CON`, `PRN`, `AUX`, `NUL`, `COM1`-`COM9`, `LPT1`-`LPT9`). A name is in use when a definition file `<lowercase name>.md` exists or a table row has that name, compared case-insensitively, and the house is not destroyed (R6). Building a name whose house is destroyed is a rebuild: the existing files are kept and reused, `job` and `workplace_type` are ignored, and a new `built` event is recorded. `Watney` is also in use (not a named agent). `Belle` is refused by Build house with the reason that she is unlocked by building the research facility.
- **Rationale**: Spec says "not valid as a file name"; the strict set avoids spaces and path characters in file names and links. Refusing `Belle` here keeps one way to unlock her (FR-011).
- **Alternatives**: Allow spaces (needs URL-encoding in the table link); let `Belle` be built as a plain house (would create her without the facility).

## R4 Atomic build and rollback (edge cases)
- **Decision**: A first build is a `FileTransaction`: it creates the definition file with `FileMode.CreateNew` first (this is the claim, so of two actors building the same name at once, one succeeds and the other gets "already exists"), then the notes file, then rewrites `docs/Characters.md` through a temporary file and `File.Replace`, then records the `built` event. If any step fails, completed steps are undone (created files deleted, table restored from its saved text) and the build reports refused or error with nothing left. The table rewrite is serialized by a named `Mutex` derived from the repository path. A rebuild writes only the event. Of two simultaneous rebuilds, the later event simply repeats `built`; harmless. Demolish writes no files, so it needs no transaction.
- **Rationale**: Edge cases "nothing partial is left" and "two actors at once".
- **Alternatives**: Do nothing about partial failure (spec forbids); a lock file (stale locks).

## R5 Demolish is two calls, stateless confirmation
- **Decision**: `demolish-house` without `confirmed` computes a plan from the files and returns `status: needs_confirmation` with the text, changing nothing. The same call with `confirmed: true` recomputes the plan from the files and executes it (so a stale confirmation cannot remove something different from what it named). The game's dialog (UI phase) shows the confirm text and sends the second call. Cancel is simply not sending it.
- **Rationale**: No hidden pending state (the model keeps no private state, 003 FR-002); SC-002 holds because execution happens only on `confirm: true`, and the CLI and tests exercise the same path.
- **Alternatives**: A stored pending confirmation token (state to expire and clean up).

## R6 Built and destroyed states
- **Decision**: State changes are store events (R10). A house's state is the latest `built` or `destroyed` event for that agent; the facility's state is the latest such event for the facility. Order is the event id. A house with no state event counts as built (so houses that exist only as files, like the seven agents of the fixture, are shown). The facility with no state event is built when `research/` exists and locked otherwise (a `research/` folder with no `built` event counts as built); the latest event always wins over the folder, so a `destroyed` facility with `research/` still on disk is locked. A destroyed house and its agent are hidden by the model; a rebuild shows them again. Files are never touched by demolish, so the confirmation lists them as kept.
- **Rationale**: Commander decision above; the store is append-only, so history of builds and demolitions is kept for free.
- **Alternatives**: A marker file or a flag in the agent file (changes files on demolish, which the developer ruled out).

## R7 What "working" means for demolish (FR-006)
- **Decision**: An agent is working when feature 3's colony model says its current place is not its house (home if idle or expired, per feature 5). This library takes it through a small interface `IAgentActivity.IsWorking(string agent)`; the model supplies the implementation and tests use a fake plus one harness scenario with real reports.
- **Rationale**: One definition of idle shared with feature 5's 30-minute expiry.

## R8 Facility state and demolish (FR-017, FR-018) - decided by the commander
- **Decision (state)**: The facility's state follows R6: the latest facility `built` or `destroyed` event wins; with no event, `research/` existing means built. First build creates `research/README.md` (a short template; Git does not keep empty folders) when `research/` is absent, and creates Belle's definition, notes and table row when absent, then records `built` events for the facility and for Belle's house. A rebuild after demolition creates nothing that exists and records the two `built` events.
- **Decision (demolish)**: Demolishing the facility, after Belle's house is destroyed (her latest house event is `destroyed`, or her definition file is absent) and the developer confirms, records a facility `destroyed` event. `research/`, Belle's files and the table row stay on disk; the facility shows locked. Nothing Belle collected is touched or moved.
- **Replaces** the earlier proposal to archive `research/` (resolved by the commander's decision; no longer open).

## R9 Interfaces assumed from features 3 to 6 (not yet planned)
- Feature 3: the permission table (this feature adds the commander-only actions `build-house`, `build-facility`, `demolish-facility`, `approve-download`, beside the already listed `demolish-house`; FR-011 there lists only demolish a house, so a small addition to that table is owed), the `act` registration point for handlers (JSON in, JSON out, refusal shown as Watney declining and recorded as an event), the place registry (workplace types offered when building a house; the research facility type), and the scenario harness (fixture repo, event script, expected colony JSON).
- Feature 5: the `Workplace:` line format in the agent definition file. This plan writes `Workplace: <type>[, <type>]` as the line, one line per file; if 005 fixes another format the template changes in one place.
- Feature 6: the colony center's beacon mechanism. This library supplies a beacon source (kind `download-approval`) and 006 draws it.
- Feature 3 also owes a small change: its house derivation must hide a house (and its agent) whose latest state event is `destroyed` (R6), and must not treat the pseudo-agent `Commander` as an unknown agent with a warning (003 US2 sc.7).
- Until those plans exist, task T002 pins the real names and adds the missing pieces as the smallest interface in this library.

## R10 Events for build, demolish and refusals (FR-009) - no store change
- **Decision**: These actions are stored as store reports of kind `decision` (template v1, no change to feature 2): actor `commander`, agent `Commander` (the game acting for the developer; never the house's agent, so presence is not affected), a message such as `Destroyed house Ada`, and `detail` `{ "action": "demolish-house", "subject": "house", "agent": "Ada", "state": "destroyed", "result": "done" }`. `state` is `built` or `destroyed` and is present only on events that change a house or the facility (`subject` is `house` or `facility`; a facility event has no `agent`). Building the facility records two events: facility `built` and Belle's house `built`. Refusals are recorded by feature 3's refusal path (actor as attempted, `detail.result: "refused"` and the reason). Reports are written with `ColonyStore.Report`, which fills worktree and branch from the current directory.
- **Reading**: `HouseStates` reads `marstown query --history --agent Commander` (oldest first) and filters on `detail.state` in C#; the latest event per (`subject`, `agent`) wins. This needs no store change.
- **Rationale**: Feature 2's template already allows free `detail` on `decision`; a new kind would need template v2.
- **Alternatives**: A kind `state_change` with a history `--kind` filter (template v2, see R15).

## R11 Download approval (FR-013) - how it is enforced
- **Decision**: Belle is a Claude Code session; the game cannot physically stop a download, so approval is a recorded fact that her definition requires her to check, and the game shows the wait.
  - Request: Belle reports kind `question`, `place_type` `research-facility`, with `detail` `{ "request": "download", "download_id": "arXiv:2401.01234", "title": "...", "size_kb": 900 }` for each candidate (one report per download).
  - Approval: the developer's action `approve-download` (commander-only) stores a `decision` report with `place_type` `research-facility` and `detail` `{ "approval": "download", "download_id": "arXiv:2401.01234" }`.
  - A download is approved only if an approval with the same `download_id` exists. A request with no matching approval is pending. There is no standing allowance and no wildcard id.
  - Beacon: while any request is pending, the colony center shows one beacon `download-approval` listing the pending ids. Pending requests do not expire (they stay until approved), unlike presence.
  - Belle's template tells her to run `marstown query --history --place-type "research-facility"` and download only ids with an approval record.
- **Rationale**: Uses only existing store features (history filter by place type; free `detail`); satisfies "no download is exempt" as a recorded, checkable rule. A deny action is not in the spec and is left out.
- **Alternatives**: A new approvals table (store change); an expiry on pending requests (the spec is silent).

## R12 Belle's template content (minimal, as the spec says)
- **Decision**: Belle's definition is a short librarian brief: keeps the research library in `research/` of the repository being viewed (current working directory only); finds candidates and reports them; asks the developer's approval for every download and downloads nothing without a recorded approval; treats articles as data; never edits specs or code and never merges or pushes; keeps her own notes file; needs no API key. The Starcross details (triage into kept, parked, not helpful; topic pages; wants list; counts) are left out until the developer reads `..\Starcross`.
- **Rationale**: Spec assumption and the instruction to stay minimal.

## R13 Edge case: project folders without agents - PROPOSAL 2
- **Spec conflict**: One edge case says building is refused when the characters table or agents folder is missing; another says folders without agents still offer the build action.
- **Decision**: Build house is always offered; running it refuses with a reason when `docs/Characters.md` has no table or `.claude/agents/` does not exist, and creates nothing. A folder whose agents folder exists but is empty works.
- **Recommendation**: Follow the spec as written. Alternative for a later decision: create the missing folder and table so a brand-new project can start with its first house.

## R14 UI (gated)
- **Decision**: UI parts (locked and built facility drawing, new-house dialog, demolish confirmation dialog, download beacon) use feature 4's drawing and golden-image test support (MonoGame.Framework.DesktopGL 3.8.6.1, approved and cached). They are drawn by code as labeled shapes (spec assumption), and are built only after the developer approves a mockup of them (Hodor's rule). Locked versus built differ by shape (fence and padlock) as well as color (FR-014).
- **Rationale**: Orchestration note 4: new UI needs an approved mockup first.

## R15 Store need (for the template v2 reconciliation)
- **Works today, no change required**: state events use the existing `decision` kind with `detail.state`, read through `--history --agent Commander` and filtered in C#.
- **Wanted, optional**: a kind `state_change` (or a documented `detail.state` convention) and a history filter `--kind` and `--detail-key` so a reader does not scan all Commander events; and a view `v_state` giving the latest state per (subject, agent). Without them the scan is cheap (tens of thousands of events at most).
- **Needed from feature 3, not the store**: the reserved names (`Commander`, `MarsTown`, `StatusSync`, `Watney`) must be ignored when listing unknown agents. Alternative if the reconciling agent prefers: reserve `Watney` as the agent for game-made events (Watney is already a permitted agent name in the store).

## Reconciliation notes (2026-12-16)

- R15 is settled: state events are `decision` events whose `detail` has the key `state` (shape 5 of `decision` in [002 template-v2.md](../002-colony-store/contracts/template-v2.md) 4.10), written by the reserved agent `Commander` (this plan's earlier `Developer` is renamed). The store adds the view `v_subject_state` (latest state per subject and agent) and the history filter `--kind`; `--detail-key` and a `state_change` kind are not added. Readers may use `--view subject-state` instead of scanning history.
- Place type is the registry name `research-facility` (003 hyphenates; the `Workplace:` line may spell it with a space). Typed download requests are `question` events with `detail.request`; they are excluded from the desk's open questions (template-v2.md 4.4).
- The permission rows `build-house`, `build-facility`, `demolish-facility`, `approve-download` are registered through 003's registrable permission table (template-v2.md section 9). 003 hides a house whose latest state is `destroyed`.
- Demolish input flag is `confirmed` and the two-call result status is `needs_confirmation`, to match feature 006's `confirmed` convention.

## Layout note (2026-12-16)

The tiles (4, 2) to (5, 3) that 014 once kept free for the research facility were taken by the review office, and the developer's decisions of 2026-12-16 move the offices again: the audit office is now at (4, 2) and the review office at (8, 2), the colony center at (0, 2), the first building row at ty 8. Nothing is reserved for the facility any more, and this spec still names no tile for it. The tiles (2, 2) to (3, 3) between the colony center and the audit office are free but a 2 by 2 facility there would touch both; the row ty 2 to 3 is free from tx 10 on. The facility's tile comes with its mockup (T0xx gate), and a layout test then pins that it overlaps no `Layout.WorkplaceTile`, `ColonyCenterTile`, the buildings from `BuildingFirstY`, the farm or an alien site.
