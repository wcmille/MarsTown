# Research: Watney Acts

No NEEDS CLARIFICATION remain. Choices that are technology or tough decisions are written as proposals with a recommendation, for the developer.

## R1 Where the new actions live
- **Decision**: Add `report` and `code-change` as handlers in the `act` registry that feature 3 builds, code in `src/MarsTown.Colony/Watney/`. No new project, no new report kind.
- **Rationale**: The permission table and refusal recorder are 003's; a second place deciding permissions would break "one table".
- **Alternatives**: A separate `MarsTown.Watney` project (more projects, no gain); handling in `ColonyStore` (002 deliberately does not enforce permissions).

## R2 Allowed paths for a code change (FR-016)
- **Decision**: Normalize the path against the worktree root (resolve `.` and `..`, accept `/` and `\`, case-insensitive, reject absolute paths, drive letters, UNC paths and any path that resolves outside the worktree or through a junction). Allow when the first segment is `src` or `tests`, or when the file is a project file (`*.sln`, `*.csproj`, `*.props`, `*.targets`). Refuse first, whatever else matches, when the first segment is `docs`, `specs`, `.claude`, `.specify` or `.git`, or the path is the colony database (`colony.db` under the common dir).
- **Rationale**: FR-016 names the allowed and forbidden trees; the normalization closes `src/../docs/x`, `SRC\..\SPECS` and similar tricks. Project files under `src/` are covered by the first rule already.
- **Proposal (low risk)**: "Project files" is read as the four extensions above. Recommendation: accept. If the developer also wants `Directory.Build.props` at the root, it is covered by `*.props`; `global.json`, `nuget.config` and `tools/` are not allowed.
- **Alternatives**: An allow-list of exact names (brittle); trusting the caller's path (unsafe).

## R3 Shape of a code change
- **Decision**: One call changes one file by whole-file replacement: `{actor, path, content, test, behavior}`. The game writes the file with no commit and no staging.
- **Rationale**: The simplest thing that is testable by comparing file bytes; a diff or patch format needs a parser and more tests for no spec benefit.
- **Alternatives**: Unified diff (more code, more failure modes); several files per call (the spec asks for no batching).

## R4 Recording the failing test first (FR-008, FR-017)
- **Decision**: The agent reports red with `act report` kind `progress` and `detail.red = {test, behavior, reason}`. Template v1 allows any `detail` object for `progress`, so no template change is needed. The gate looks for such an event by the same actor in the same worktree, with a lower event id than the change, and the same `behavior`. The game's own test results (feature 8) come through `IGameTestResults` (an adapter over 008's `ITestResults`); a green result for the named test refuses the change. Until feature 8 exists the implementation returns "no result".
- **Rationale**: Follows the DECIDED lines: the report is the quick signal, the game's run is the check and wins on disagreement.
- **Proposal (developer, optional)**: A dedicated `test_red` report kind needs template v2 in feature 2 and would let the store validate the three fields. Recommendation: do not add it now; `detail.red` is enough, and the keys are checked by the gate. Settled in the reconciliation: not added; `detail.red` and `detail.code_change` are listed as conventions in [002 template-v2.md](../002-colony-store/contracts/template-v2.md) 4.11.
- **Alternatives**: Reading the repo's test results directly (needs running tests; owned by feature 8); trusting a free-text claim (no evidence).

## R5 "Right reason" check
- **Decision**: Only that `reason` is non-blank. No text heuristic for "missing member" and similar.
- **Rationale**: A text heuristic is brittle and easy to defeat; the check the spec decided on is the game's own run.
- **Proposal (developer)**: If wanted later, a small deny-list of compile-error phrases could be added; recommendation: no.

## R6 Actor attribution
- **Decision**: `act report` takes the actor from the caller's declared actor (as `act` does in 003) and checks the report's `agent` against it by the rule in plan A7. The plain `marstown report` command stays as 002 defined it (it records the claimed actor and does not enforce permissions); the instruction to Claude is to use `act`.
- **Rationale**: 002 assumption A5 gives enforcement to feature 3 and after. Calling `act` is the controlled path; direct SQL stays a documented back door that 002 chose to allow.
- **Proposal (developer, tough decision)**: A direct SQL insert or plain `marstown report` can still claim any actor, so a determined agent can forge attribution. Closing it means moving the actor check into the store's triggers, which cannot know who the caller is. Recommendation: accept the gap (agents are trusted to follow their definitions; this feature makes honest mistakes visible and refuses the developer-only actions through the game).

## R7 Watney's lines and the ticker
- **Decision**: A Watney line is a `narration` event, actor `watney`, agent `Watney`, with optional `detail.replaces_event_id` naming the event it replaces on the ticker. The ticker rule (a Watney line replaces the template line for that event) is feature 4's; this feature tests it with scenarios and adds no code to the ticker.
- **Rationale**: Reuses the report template (FR-012) and 004's FR-010.
- **Alternatives**: A new `watney_lines` table (second place for events, breaks append-only history).

## R8 Never launch Claude, never hold a key (FR-010, FR-011)
- **Decision**: No code path for it, proven by tests: `act` offers no launch action; a scan test over `src/**/*.cs` fails on `ANTHROPIC_API_KEY`, `api.anthropic.com`, or a process start whose file name is `claude`.
- **Rationale**: A negative requirement can only be tested by scanning and by checking the command's action list.
- **Alternatives**: Review only (not a test).

## R9 No commit, merge or push (FR-009)
- **Decision**: Tests record the commit list (`git rev-list --all`), the branch tips, the remote refs and the index state before and after a whole scripted session; after an accepted code change, the file shows as an uncommitted change only. The `act` action list has no git action.
- **Rationale**: SC-003 is about the repo state, so test the repo state.

## R10 Stored text is data (FR-014)
- **Decision**: The decision functions take only `(actor, action, normalized path, evidence fields)`; no stored message is passed to them. Tests store instruction-like text in a message, in `detail.reason` and in a refusal event, read it back, and assert the same decision as without it. Each such test is first shown failing by temporarily making the code read the text.
- **Rationale**: Matches 002 R10 and 002 US6.
