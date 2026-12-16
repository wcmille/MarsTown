# Research: Research Facility, Houses and Belle

Items marked PROPOSAL need the developer's decision; each has a recommendation, and the plan follows the recommendation until told otherwise. Nothing is left as NEEDS CLARIFICATION.

## R1 Where the code lives
- **Decision**: One new library `src/MarsTown.Houses` (references `MarsTown.Store` only) and one test project `tests/MarsTown.Houses.Tests`. Houses are still derived by feature 3's model from the files (FR-008); this library only creates and removes those files, plus the facility and download-approval rules.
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
- **Decision**: A name is valid when, after trimming, it has 1 to 64 characters, each a letter, digit, hyphen or underscore, and it is not a Windows reserved device name (`CON`, `PRN`, `AUX`, `NUL`, `COM1`-`COM9`, `LPT1`-`LPT9`). A name is in use when a definition file `<lowercase name>.md` exists or a table row has that name, compared case-insensitively. `Watney` is also in use (not a named agent). `Belle` is refused by Build house with the reason that she is unlocked by building the research facility.
- **Rationale**: Spec says "not valid as a file name"; the strict set avoids spaces and path characters in file names and links. Refusing `Belle` here keeps one way to unlock her (FR-011).
- **Alternatives**: Allow spaces (needs URL-encoding in the table link); let `Belle` be built as a plain house (would create her without the facility).

## R4 Atomic build and rollback (edge cases)
- **Decision**: A build is a `FileTransaction`: it creates the definition file with `FileMode.CreateNew` first (this is the claim, so of two actors building the same name at once, one succeeds and the other gets "already exists"), then the notes file, then rewrites `docs/Characters.md` through a temporary file and `File.Replace`. If any step fails, completed steps are undone (created files deleted, table restored from its saved text) and the build reports refused or error with nothing left. The table rewrite is serialized by a named `Mutex` derived from the repository path.
- **Rationale**: Edge cases "nothing partial is left" and "two actors at once".
- **Alternatives**: Do nothing about partial failure (spec forbids); a lock file (stale locks).

## R5 Demolish is two calls, stateless confirmation
- **Decision**: `demolish-house` without `confirm` computes a plan from the files and returns `status: confirm` with the text, changing nothing. The same call with `confirm: true` recomputes the plan from the files and executes it (so a stale confirmation cannot remove something different from what it named). The game's dialog (UI phase) shows the confirm text and sends the second call. Cancel is simply not sending it.
- **Rationale**: No hidden pending state (the model keeps no private state, 003 FR-002); SC-002 holds because execution happens only on `confirm: true`, and the CLI and tests exercise the same path.
- **Alternatives**: A stored pending confirmation token (state to expire and clean up).

## R6 Archive of notes
- **Decision**: The notes file is moved (not copied) to `docs/lessons/<Name>/<yyyy-mm-dd>-archived-notes.md`, following `docs/lessons/README.md`'s layout; if that path exists, `-2`, `-3` and so on is appended before `.md`. The date comes from `IClock`. If the notes file does not exist, nothing is archived and the confirmation says so.
- **Rationale**: Nothing overwritten (edge case); same-name agents archived twice stay distinct.

## R7 What "working" means for demolish (FR-006)
- **Decision**: An agent is working when feature 3's colony model says its current place is not its house (home if idle or expired, per feature 5). This library takes it through a small interface `IAgentActivity.IsWorking(string agent)`; the model supplies the implementation and tests use a fake plus one harness scenario with real reports.
- **Rationale**: One definition of idle shared with feature 5's 30-minute expiry.

## R8 Facility marker and demolish (FR-017, FR-018) - PROPOSAL 1
- **Decision (marker)**: The facility is built when the directory `research/` exists in the project folder (the spec's suggested marker, confirmed). Building it also creates `research/README.md` from a template (a short statement of the library's purpose), because Git does not keep empty folders and a visible file makes the marker obvious. State is derived from the directory only; the game keeps no record.
- **Decision (demolish)**: Demolishing the facility, after Belle's house is gone and the developer confirms, moves `research/` to `docs/lessons/Belle/<yyyy-mm-dd>-archived-research/` (same uniqueness rule as R6), so the marker is gone and the facility is locked, and nothing Belle collected is deleted.
- **Needs the developer**: The spec says only that demolishing "removes the marker". Removing `research/` outright would delete Belle's whole library (papers, index, notes). **Recommendation**: archive it as above. Alternative: delete it, with the confirmation naming the deletion (simpler, destructive). Alternative: leave the contents and only remove the marker file (but then the folder still exists and the facility still reads as built, so a different marker would be needed).

## R9 Interfaces assumed from features 3 to 6 (not yet planned)
- Feature 3: the permission table (this feature adds the commander-only actions `build-house`, `build-facility`, `demolish-facility`, `approve-download`, beside the already listed `demolish-house`; FR-011 there lists only demolish a house, so a small addition to that table is owed), the `act` registration point for handlers (JSON in, JSON out, refusal shown as Watney declining and recorded as an event), the place registry (workplace types offered when building a house; the research facility type), and the scenario harness (fixture repo, event script, expected colony JSON).
- Feature 5: the `Workplace:` line format in the agent definition file. This plan writes `Workplace: <type>[, <type>]` as the line, one line per file; if 005 fixes another format the template changes in one place.
- Feature 6: the colony center's beacon mechanism. This library supplies a beacon source (kind `download-approval`) and 006 draws it.
- Until those plans exist, tasks T002 and T003 pin the real names and add the missing pieces as the smallest interface in this library.

## R10 Events for build, demolish and refusals (FR-009) - no store change
- **Decision**: These actions are stored as store reports of kind `decision` (template v1, no change to feature 2): actor `commander`, agent `Developer`, a message such as `Built house Ada`, and `detail` `{ "action": "build-house", "agent": "Ada", "result": "done" }`. Refusals are recorded by feature 3's refusal path (actor as attempted, `detail.result: "refused"` and the reason). Reports are written with the existing `ColonyStore.Report`, which fills worktree and branch from the current directory.
- **Rationale**: Feature 2's template already allows free `detail` on `decision`; a new kind would need template v2.
- **Alternatives**: New kinds `house_built`, `house_demolished` (needs template version 2).

## R11 Download approval (FR-013) - how it is enforced
- **Decision**: Belle is a Claude Code session; the game cannot physically stop a download, so approval is a recorded fact that her definition requires her to check, and the game shows the wait.
  - Request: Belle reports kind `question`, `place_type` `research facility`, with `detail` `{ "request": "download", "download_id": "arXiv:2401.01234", "title": "...", "size_kb": 900 }` for each candidate (one report per download).
  - Approval: the developer's action `approve-download` (commander-only) stores a `decision` report with `place_type` `research facility` and `detail` `{ "approval": "download", "download_id": "arXiv:2401.01234" }`.
  - A download is approved only if an approval with the same `download_id` exists. A request with no matching approval is pending. There is no standing allowance and no wildcard id.
  - Beacon: while any request is pending, the colony center shows one beacon `download-approval` listing the pending ids. Pending requests do not expire (they stay until approved), unlike presence.
  - Belle's template tells her to run `marstown query --history --place-type "research facility"` and download only ids with an approval record.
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
