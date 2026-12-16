# Picard open items

Record of the MarsTown design discussion with the developer. No specs are made yet; the developer said to wait until the description is finished, then use cases come first.

## Decisions so far

- Game: visualizes agents and speckit progress as a Mars colony RTS. Features are buildings; each named agent has a house and sleeps there when idle. Agents appear where they work (roof cuts away).
- One database for the whole repo, shared by all worktrees; rows carry the worktree. Agents report with a fixed versioned JSON template (tool or direct insert, constraints reject bad rows). No AI processes reports.
- The game and repo share the same data (database or repo files); the game keeps no private state.
- Game is headless and UI: Claude plays through the same interface. The game is an input/output tool; it never commits, merges or pushes. Claude may make code changes through it, under the same test-first rules.
- Human-only actions (refused for a Claude actor): Mark Planned, Start new day, approve a merge, demolish a house.
- Draft = being written; Planned = ready to build, human-marked only.
- Construction is a progress bar for now (a 0-1 value in the model).
- Houses: building one creates an agent from a template; demolishing archives notes and removes it. Agent frontmatter fields: verify Claude Code ignores unknown keys, else use a sidecar file.
- Picard always in the colony center. Colony center is the developer's desk.
- Farm: CodeMetrics (..\CodeMetrics) treemap. Size = cyclomatic complexity, picture = code coverage; red is broken/weedy, green is healthy; not colour alone. Player starts each new day (a sol), which runs CodeMetrics.
- Floyd: wanders, reports N bugs, aliens appear and attack, he kills them while writing tests, goes home.
- Carol: leftover worktrees/branches show as trash; she sweeps in one batch after developer approval, only when no other agent is working.
- Belle (from ..\Starcross) is a researcher unlocked by building a research facility.
- Watney is the colony computer: the game's voice and Claude's avatar, not a named agent. No API key: Watney is a Claude Code session using the game's tools; templated narration is the fallback. May change later.
- Docs: multi-file Markdown style guide (definitive) and wiki under docs/, each with a generated HTML mirror; a check fails if they differ.

## Open

- Technology: MonoGame, isometric 2D (recommended, not confirmed).
- Floyd's alien: dies at green (recommended) or when the test is written.
- Does the CodeMetrics report include coverage per file? Check before the farm.
- Read ..\Starcross before the Belle feature.
- Places for Scrooge, Xavier and Wright's other work.
- Watney's building (suggested: data core).
- Whether launching Claude Code non-interactively from the game is allowed by the terms (unverified).
- Next step: developer reviews the revised 16-feature breakdown (Watney, no API), then specs (Draft) for approval.

## Revised breakdown (order)

Agreed by the developer (14 features):

1 Documentation trees; 2 Colony store; 3 Colony model, Watney's tools and actor permissions; 4 Map, UI shell, Watney's data core and messages ticker; 5 Agent presence (explicit report tool); 6 Colony center desk and decisions; 7 Watney acts (code changes, refusals, writes messages); 8 Farm and sols (daily snapshots); 9 Floyd and aliens; 10 Carol and trash; 11 Research facility, houses (build/demolish) and Belle; 12 Building visuals; 13 Time-lapse (replays snapshots); 14 Remaining workplaces. Later: hooks, optional direct API client.

First slice: 2, 3, 4. Features 1 and 2 can run in parallel; 9, 10, 11 can run in parallel after 5 to 7.

## Design rules for every spec (agreed)

- Everything on the map is a map object: kind, id, state, progress, source. A table of kinds says how each looks and where it appears.
- Events are append-only; the current picture comes from SQL views shared by the game, tools and Watney.
- One `marstown` command (report, query, act), JSON in and out; MCP tools generated from the same definitions.
- One scenario harness for tests: fixture repo, event script, expected colony JSON. Use cases are the acceptance scenarios.
- New day stores a JSON snapshot of the derived colony; time-lapse replays snapshots.
- CodeMetrics is read through a small reader interface that tests can fake.
- Floyd's alien dies when its test goes green (wounded when the test is red).
- A building's height is its number of tasks. Solid height = completed tasks; the wireframe above it = remaining tasks. Before tasks exist (spec, plan) the building has no real height: use a fixed low placeholder. Scale for large task counts is undecided (cap or compress).
- MVP graphics are shapes drawn by code (no asset files); rendered to PNG in tests; a sample sheet is shown to the developer in feature 4.

## Specs 001-014 written (Draft), merged into this branch; not yet committed: vision, notes, open items, specs/README.md, specs/roadmap.md

Method note: only some specs went through the speckit-specify skill (001, 004, 010 and the others' first spec); the rest were written by hand in the template. All have checklists/requirements.md. Not yet read in full by Picard.

### Decisions for the developer (from the agents' reports)

1. DECIDED: the status line in spec.md is the final authority for Planned. The database replicates it; Scrooge runs a status sync tool periodically. Changes made outside the game are flagged with who made them. The sync is a fixed script (no AI) run by the game on open and at Start new day, and by Scrooge in his checks; hooks to report edits at once come later. Specs 002, 003, 006 and 014 amended (012 already followed the file). Which worktree's file counts (main checkout or the orchestrator's branch) is left to planning.
2. Is the database local to each clone, or must decisions, aliens and snapshots export to repo files (002)? Where are snapshots stored (008, 013)?
3. Is generated HTML committed or git-ignored, and does staleness use timestamps or a content hash (001)?
4. How the game learns a test went red or green; who owns it (007, 009). May Claude's code changes touch any file or only src/ and tests/ (007)?
5. CodeMetrics coverage per file exists only for the top 40 risky files (hotspots.md). Farm behavior for files with no figure and for deleted files (008).
6. Report expiry (005 assumed 30 minutes); two agents on one feature (005); Planned back to Draft (006); sample sheet shown in game or by test command (004); UI technology (004).
7. Carol: does her 48-hour rest apply to an approved sweep; where is her list stored; trash scale (010).
8. Research facility: cost, demolish after unlock, Belle's download allowance (011). Belle is a research-library librarian (arXiv articles), per ..\Starcross.
9. Building visuals: scaling for large task counts, stakes after completion, done vs solid (012).
10. Snapshot retention and pruning (013); where Scrooge's findings show (014).
11. Vision gaps: agent-state list, who writes ticker lines, source of "awaiting merge decision", workplace line format in agent files, sol numbering start, Watney lines as a report kind in 002.

Agent worktrees (agent-*) remain; Carol removes them after the developer approves.

## Checked: agent frontmatter

Claude Code ignores unknown keys in `.claude/agents/*.md` without an error (docs: code.claude.com/docs/en/sub-agents.md; the agent could not read the last part of the page and did not test a live build). The docs give custom keys no meaning, so the game reads a `Workplace:` value from the file itself. A file is skipped if `name` is missing or the YAML does not parse, so house creation must write valid frontmatter.

## State at 2026-12-16 (end of spec work)

- All 24 questions and the review decisions are written into the specs (see `docs/Orchestration_Question_Queue_Picard.md` and `docs/Spec_Review_Picard.md`). Plans and tasks exist for 001 and 002 and passed `speckit-analyze` (the agents ran the analysis by hand from the skill's steps). Scope-creep removals were applied to all 14 specs.
- All 14 specs are still Draft until committed removals are checked; then 001 and 002 are marked Planned and their Hodors start (002 first: it creates `MarsTown.sln`; 001 adds its projects).
- MVP = specs 001 to 006. Blockers after 003: MonoGame download approval, approved mockups for 004, 005 and 006.
- 011 still needs the developer to read `..\Starcross` before Belle's story is expanded again.
- Carol removes the leftover `agent-*` worktrees only when no other agent works, after the developer approves her list.
- The `docs/Quality_CSharp.md` link to `../tests/README.md` is dead until the tests folder exists.

- 2026-12-16: the developer told Picard in chat to mark specs 001 and 002 Planned and start their Hodors, after Picard checked them for scope creep (recorded as a commander decision; Picard edited the status lines at the developer's instruction, uncommitted by the game).

## State at 2026-12-16 (parallel start)
- Developer approved the MonoGame.Framework.DesktopGL 3.8.6.1 download. It is restored in the local NuGet cache with MonoGame.Library.SDL and MonoGame.Library.OpenAL (about 49 MB in all). Spec 004 may use it.
- Developer asked for all possible speckit work in parallel. Running now: Hodor 002 (hodor/002-colony-store), Hodor 001 (worktree hodor-001, branch hodor/001-documentation-trees, cut from d872266), one plan/tasks/analyze agent per spec 003 to 014 (each writes only its own folder; specs stay Draft), and one mockup agent (building heights, detail mockups).
- Picard commits and merges when each reports. Hodor 002's uncommitted task ticks (T003 to T005) landed in the orchestrator worktree by mistake; the copy is in the scratchpad (tasks-002-wrongtree.md) and the file was reset. Hodor 002 re-ticks on its branch.

## Plan agents, 2026-12-16 (kept alive; resume with SendMessage by id)
Reported so far (plan, tasks and a read-through analyze; specs stay Draft): 004 map-ui-shell (a855fecafe4d6f63c), 005 agent-presence (a5a2aad1c35dc0f7b), 006 colony-center-desk (a51ba37452848a0a2), 007 watney-acts (a9788a2239d849fa9), 012 building-visuals (ae6d19adc33cbe4e8), 013 time-lapse (acafa5a2d800640bc), 014 remaining-workplaces (a910f9e00ce1d047c).
Still running: 003 (a8becb72bf3ef7ab2), 008 (a1e4ad9e007f0fff0), 009 (a8ce0a935f90b3787), 010 (a2f13a56719cde8be), 011 (ade913d6a1d2802f3), Hodor 001 (a1abf1104d2d8200d), Hodor 002 (ac772ce8dbeb30c60), mockups (a6f6ae548c8b2f151).
Lesson: the speckit scripts read `.specify/feature.json` (points at 002), so the agents wrote plans by hand and analyzed by reading. Fix: re-run a real speckit-analyze per feature after pointing feature.json at it.
Accepted under the standing rule: each agent's small proposals (see each research.md).
Open for the developer:
- 007 R6: report and direct SQL can claim any actor name (only `act report` checks). Recommend accepting.
- 012 P1 / 004 P1: if hidden-window headless rendering fails (004 T001), a software rasterizer is a technology choice.
- 012 changed spec SC-005 (cutaway only for buildings with a roof); developer to confirm.
- First golden images and all new-UI mockups need developer approval.
Cross-feature to merge into ONE store template v2 after 002 is done: 006 (answer, decision_request, decision, decision_acted), 014 (suggestion, finding, resolved), 004 P4 (replaces_event_id), 009 (alien fields, if any), and 003 needs a permission-table hook and a `desk` JSON section hook. 013 wants an optional IActionGate in the dispatcher.

## Developer decisions, 2026-12-16 (later)
- No-delete rule: nothing is deleted by the game. Demolishing a house or the research facility records a "destroyed" state in the database and the game hides it; files stay; building again supersedes it. Applied to spec 011 (spec.md lines FR-004, FR-005, FR-008, FR-017, SC-003 and the stories; plan and tasks rewritten, T001 to T045). Still to decide: whether 001's `generate` (orphaned mirror pages) follows the same rule (mark stale instead of delete). Carol's sweep stays git-based and needs the developer's approval of her list.
- "I accept all your recommendations" covers every proposal above that I recommended accepting: 007 R6 (reports can claim any actor; only `act report` checks), 010 P2 (one trash item per worktree plus one per branch not checked out; a worktree and its branch count once) and P5 (48-hour rule per run), 011 R3, R11, R13, 012 SC-005 wording (cutaway only for buildings with a roof), 003 FR-006 ("architecture place"), 009 R2 to R9, 004 P1 (try a hidden window first; a software rasterizer only if T001 fails and then it comes back as a technology choice). The MCP SDK download for spec 007 still needs a separate approval with package, source and size.
- 2026-12-16: Picard marked 003 Planned (standing rule). Scope check: the 14-spec audit and removals were applied earlier; the plan adds only `IStoreReader/IStoreWriter` ports, the CLI `tools` command (MCP-shaped definitions, no server) and the FR-006 "architecture place" wording; no scope creep found. First slice for Hodor: T001 to T018.
- 2026-12-16: Developer approved the four mockup boards ("Mockups look good. Keep rolling."); copied to docs/mockups/2026-12-16/ with a README. New-UI tasks marked [MOCKUP] in 004 to 006 and others are unblocked for the approved scenes; golden images still need approval. Height rule for over 30 tasks: solid = 30 x done/total (as drawn); spec 012's plan R5 says min(done, floors), so 012's plan must be changed to match.
- 2026-12-16: Picard marked 004 Planned (standing rule). Scope check: the plan adds a built-in 5x7 bitmap font (FR-013 forbids asset files), a headless scene library and two small interaction choices; no creep found. Hodor 004 starts at T001 and stops at the first task that needs the real 003 model (T039).
- 2026-12-16: Developer widened the standing rule: for this conversation Picard may switch ANY spec to Planned when it is otherwise ready to start (dependencies buildable, scope checked, decision recorded). Readiness means the spec's first tasks can run against what exists: 010 (T001 to T032) and 008 (ports with fakes) wait until 002 has its report write path and views (T020 to T027); 005, 006, 009, 012, 013 wait for 003/004 names and the merged template v2; 007, 011, 014 are later.
- 2026-12-16: Developer allowed Picard to commit and merge into `main` at will for this conversation. Pushing is NOT included; Picard never pushes. Hodor 001 built spec 001 (36 of 36, check.ps1 ok, 126 tests) and Picard merged it; Picard re-ran tools/check.ps1 in the 001 worktree before merging (Windows PowerShell; `pwsh` is not installed).
- 2026-12-16: Cross-plan reconciliation done: `specs/002-colony-store/contracts/template-v2.md` is the one store v2 contract (new kinds: answer, decision_request, decision_acted, test_result, alien_closed, suggestion, finding, resolved; decision has five shapes; reserved agents Commander, Watney, StatusSync, MarsTown; views v_open_questions, v_pending_decisions, v_decisions, v_pending_actions, v_subject_state). 002 tasks.md has a new Phase 12 (T037 to T057). Project names are now MarsTown.Colony and MarsTown.Game; place names and permission names are hyphenated. Accepted by Picard under the standing rule: 005 P1 exception (a wait ends on an `answer`), 007 code-change permission (watney and commander yes, agent no). Still owed: 003 must provide the items in template-v2 section 9 (tasks to be added to 003), and 008 must add tasks for test_result and LostAlienCloser. Still open for the developer: 009 R6 reading is settled by the spec; 014 text says "three new place types" but only two are new.
- 2026-12-16: Picard marked 005 Planned (standing rule). Scope check: the audit and removals are applied; the plan adds a headless `MarsTown.Presence` library, `walk_seconds` setting (existing settings table), the `Workplace:` format and an AnimationTable; no creep found. T006 (adding `Workplace:` lines to `.claude/agents/*.md`) is left to the Hodor to propose as a diff for Picard to check. Hodor 005 starts on 002's store code merged from hodor/002 (T001 to T030) and stops at the first task needing 003's real types or 004's renderer.
- 2026-12-16: Developer asked to embed the approved mockups in the style guide. The 001 converter rendered an image reference as "!<a>" and the spec said images were out of scope, so Picard amended spec 001 (FR-017, tasks T037 to T040) and started a Hodor for it. The four board PNGs are in docs/mockups/2026-12-16/ (colony, stages, agents, desk) and referenced from docs/style-guide/map.md, buildings.md and agents.md. They are mockups with sample data, labeled as such; golden images replace or join them later.
- 2026-12-16: Hodor 002 reported template v1 built (216 tests, check ok, branch hodor/002-colony-store 1b1ae9d). Merged. Its convergence tasks were renumbered T036a and T036b to avoid a clash with the v2 block T037 to T057, which is still owed. Its four suggestions (what counts as "on a feature"; T009 moved after T017; newer-version events listed as skipped; a SQL client can drop triggers) are accepted under the standing rule. Its worktree was nested under the orchestrator worktree, not beside it. Next: send Hodor 002 on the v2 block, then 008 and 010.
- 2026-12-16: Hodor 003 reported T001-T018 (branch hodor/003-colony-model 6df1e78). Merged. 002's NoNetworkTests scanned all of src/ and failed on Colony code (the ".claude/agents" path and read-only git calls); Picard scoped it to src/MarsTown.Store and src/MarsTown.Cli, and 003's T036 owes its own read-only-git test for the Colony assembly. 003's interpretations accepted under the standing rule: agent without name or Workplace is placed at its house; unnamed file named from its file name; a worktree on the default branch is never trash. Open for feature 10: R5 read literally makes an idle fresh worktree on a merged branch trash.
- 2026-12-16: Spec 006 scope-checked and set to Planned (developer approved). It matches the approved desk mockup and roadmap; later desk additions stay with 008, 010, 011 and 014. Not yet startable by Hodor: needs 003 hooks (IColonyContributor, Phase 10), 005 presence, and 002 template v2 kinds.
- 2026-12-16: Scrooge full audit (commit 2c786d7): no status or task conflicts. Picard fixed stale history text in 001 and 002, the 001 owed line (merge is done), the stray ".." in 009 FR-016, and added 002 to the README dependencies of 004 and 014. Left for the developer: the odd "DECIDED:" phrase in 009 US2 scenario 5 (line 47); whether 012 depends on 002 (nothing suggests it); 014 T003 gates on 002 T037-T054 while its plan says T037-T057.
- 2026-12-16: Hodor 005 reported T001-T025 (branch hodor/005-agent-presence 58b1a4a), merged (493 tests). Accepted: narration and spec_status do not move agents (005 data-model fixed); extra PlaceRef.IsBuilding and walk.reason; wider read window. T006 (Workplace: lines in the seven agent files) NOT applied: the auto-mode classifier blocked the edit to .claude/agents, so it needs the developer. Proposed lines: picard colony-center; hodor construction-site; wright farm, architecture-place; floyd alien-attack-site; carol trash-area; scrooge audit-office; xavier review-office (last two are the 014 assumption). Owed: T016 and T026-T027 (004), T028 (003 hook), T030 (002 v2 answer kind).
- 2026-12-16: Developer decision: workplaces go in a separate file so the agent definitions are not modified. Created docs/Agent_Workplaces.md; amended 005 T006 (done), 005 spec and contract, 003 FR-005 and assumption. Owed to Hodor 003: new task T053 so AgentFileReader falls back to docs/Agent_Workplaces.md when an agent file has no Workplace: line. The earlier .claude/agents edits were never made.
- 2026-12-16: Hodor 006 reported T001-T002 and T008-T009 built (branch hodor/006-colony-center-desk ccd3745), merged. Stopped at T010 (needs 003 PermissionTable). Accepted its recommendation: 006 T016 now uses 003's SpecStatusEditor instead of a second SpecStatusFile; 003's date format wins. The Draft spec beacon waits in task order. Owed to other Hodors: 002 T037-T057, 003 T023-T027 and T040-T052, 004 ticker.
- 2026-12-16: Hodor 002 reported the template v2 block built (branch hodor/002-colony-store 2556997), merged (1074 tests, 6 projects). Its five decisions accepted under the standing rule: the store does not enforce actor and agent pairing (003's permission table does); presence views leave out narration and spec_status; v2 detail rules apply only to version 2 reports; the stated length limits; a defer is not checked against a real decision_request. 002 is Done. Specs 008 and 010 scope-checked against the vision and roadmap and set to Planned; 010 FR-003 now points at docs/Agent_Workplaces.md. Hodors 008 and 010 started.
- 2026-12-16: Hodor 004 round 2 reported T028-T038 built (hodor/004-map-ui-shell 2580521), merged (1132 tests). Decisions for T039: outside a git repository the houses are not marked stale (the not-a-git-repository warning already says it); an agent file with no name: gets one house, marked unreadable by the scene (no second dashed house). Seven golden candidates await the developer's individual approval (three-specs, progress, cutaway, empty, stale, ticker, sample-sheet in tests/MarsTown.Game.Tests/Golden/candidates). T040 waits on 003 finishing and a store history reader.
- 2026-12-16: Developer approved all seven 004 golden candidates (three-specs, progress, cutaway, empty, stale, ticker, sample-sheet). Hodor 004 told to promote them and un-skip the tests. 004's cutaway roof is still a placeholder; the stale render shows the unreadable house in place of a STALE mark.
- 2026-12-16: Hodor 003 reported T001-T053 built (hodor/003-colony-model d7b7f4b), merged. Decisions: (1) the model must recognize the status words in use (Draft, Planned, In progress, Built, Done; a word may be followed by a date and notes), so 001 and 002 stop showing as Draft with a warning: Hodor 003 resumed to do this test-first. (2) 004's two questions answered earlier. (3) The status sync adds a `from` key to its spec_status detail: accepted; 002's docs should mention it (owed, small doc edit for Hodor 002 or Picard). (4) Destroyed house gives place null and no agent object; locked only on the research facility: accepted. Owed: Slow test PerformanceTests (T035) in the next slow run; developer acceptance.
- 2026-12-16: Developer paused 008 and 010. Both stopped at clean points, nothing merged: hodor/008-farm-and-sols 6688133 (T001-T015 built; next T017; T016 blocked: 004's renderer has no farm input and the approved board draws the farm on the isometric map; decisions pending: Check(string actor, string actionId) instead of an Actor type until 003's table is wired, folder names Plots and Days, small files grouped only when two or more) and hodor/010-carol-and-trash 5bb4235 (T001-T002, T004-T008 built; next T009; at T033 003's TrashRules and 010's item rule disagree, so the 003 trash tests change). Both must `git merge` the orchestrator branch on resume; 010 edited 003's GitReader and SourceRecords, so expect conflicts. Hodor 004 golden images promoted (1142 tests then), 004 owed: T040 (history reader), T041-T042. Quota at 57 percent of the 5-hour limit.
- 2026-12-16: Hodor 003 T054 (status vocabulary) merged; check ok, 1271 tests. 003 owed: Slow test T035, developer acceptance.
- 2026-12-16: Hodor 005 T016, T026, T027, T030 merged (conflict in SceneBuilder.cs resolved; candidate presence.png kept in Golden/candidates). Check ok, 1294 tests. Owed: T028, T029, T031, developer approval of presence.png (T032). Accepted: presence JSON shape (presence array, presence_at, animation, walk.reason).
- 2026-12-16: Hodor 004 T040-T042 merged (Built; check ok, 1305 tests; owed: developer acceptance). Developer: MVP needs agents to interact through the CLI. Added 'Report to the colony' to docs/Agent_Project.md (agents read it). Running Hodors told to follow it on their next resume. Decided: keep 004's US1 sc.4 test reading the repo's own colony; unreadable-house STALE mark question left for the developer.
- 2026-12-16: Hodor 005 T028, T029, T031 merged: 005 Built (T001-T031); check ok, 1315 tests. Owed: golden approval T032 (presence.png), developer acceptance. Accepted: places come from 003's registry. Hodor 005 sent its own progress/done reports through the CLI.
- 2026-12-16: Hodor 006 T001-T022, T025-T027 (T023, T024 in part) merged; check ok, 1403 tests. Four desk golden candidates await approval. Decisions: add desk verbs to 004's Ticker table directly; 003's act calls DeskActions through a handler registration; wire the panel into 004's window. Hodor 006 resumed.
- 2026-12-16: Developer approved all five golden candidates (presence and four desk). Presence promoted by Picard, test unskipped, Game tests green (47). Desk four promoted by Hodor 006.
- 2026-12-16: Hodor 006 T001-T030 merged (desk, CLI act for desk rows, ticker verbs, window D key); check ok, 1433 tests; 4 desk goldens promoted. Slow test (003 T035) run: passed. Owed: approval of desk-selected.png, developer acceptance of 001-006. Open: should 004 TickerEvent carry the decision choice (larger edit; not MVP).
- 2026-12-16: Developer approved desk-selected.png and accepted specs 001-006 (MVP). Promoted the image; statuses set to Done in each spec.md and the README. Merged to main for launch. Not pushed.
- 2026-12-16: Added MarsTown.bat in the root: builds the game in Release and opens it on this folder (or the folder given as its first argument).
- 2026-12-16: Developer: resume 008 now. Hodor 008 resumed from T017 with its pending decisions accepted, told to merge the orchestrator first and report to the colony.
- 2026-12-16: Developer decision: floors from Hodor progress reports are tentative; merged tasks.md is definitive. Added 003 T055 and 004 T043 and a tasks_done line to the report rule in docs/Agent_Project.md. Hodors 003 then 004 to build.
- 2026-12-16: Hodor 003 T055 (tasks_tentative_done) merged; check ok, 1449 tests. Hodor 004 resumed for T043 (tentative floors).
- 2026-12-16: Hodor 004 T043 (tentative floors) merged to main; check ok, 1458 tests. Owed: approval of Golden/candidates/tentative.png. Decisions taken: bracket shows the reported done count; dashed floor lines kept.
- 2026-12-16: Developer approved tentative.png; promoted to Golden/, test runs (Game 66 pass).
- 2026-12-16: Developer: continue on 010. Hodor 010 resumed from T009.
- 2026-12-16: Hodor 008 T001-T030, T032-T036 merged to main; check ok. Owed: approval of farm.png (T016), T031 desk button needs a mockup, 3 plan deviations accepted, T037 waits for 009.
- 2026-12-16: Hodor 010 stopped at the developer's request, T001-T024 built; merged to main; check ok, 8 projects, 1618 tests. Owed: T025-T043. Decisions pending: smallest test-first edit to 003's TrashRules at T033 (already authorized by me as the plan said); 006 beacon shape for Carol's extra fields (small 006 change or the Carol section writes its own beacon); fix contracts/trash-colony-json.md example. Hodor 010 resumable (a0cdd4baac03e5870).
- 2026-12-16: Developer: resume 010. Resumed from T025; accepted: edit 003 TrashRules at T033; small 006 change for the beacon's extra fields.
- 2026-12-16: Hodor 010 T025-T033, T039-T043 merged to main; check ok, 8 projects, 1636 tests (38 of 44 ticked). Blocked: T034 needs a detail mockup (trash pile over the cap of 12, remove/keep/ask list, Carol's-list beacon in 4 states, 48-hour confirmation); T035-T038 and T044 wait for it. Needs the developer's approval of the mockup.
- 2026-12-16: Developer: work on 012. Re-scoped 012 against 004 (extension of MarsTown.Scene; 36 tasks; MarsTown.Visuals dropped). Scope-checked and set Planned. Decisions taken on the recommendations: existing goldens stay untouched, new renders are candidates approved individually; stakes while Planned or In progress and not finished; keep 004's dashed outline as the cutaway until a mockup exists (T018-T021 wait); task tags T1/T2 only. 004 needs a History line about the blueprint flat change.
- 2026-12-16: Developer layout decision: town grows downward and left; farm grows upward and left and stands upward and left of the buildings; alien combat downward and right. Recorded in docs/style-guide/map.md. Hodor 008 resumed to move the farm (Layout.FarmTile) and make a new farm candidate; the developer's 'looks good' was for the old position. Open: building columns currently run down-right with rows down-left; asked the developer.
- 2026-12-16: Developer: buildings keep their down-left growth (no change). Move Watney's data core into the house row, first spot; houses shift by one. Changes the position of the data core and every house, so most approved goldens change: new renders go to candidates for individual approval. Hodor 004 resumed for it; Hodor 008 told the data core leaves (0,0).
- 2026-12-16: Hodor 008 farm moved to (-6,-2) up and left; not-measured overlap fixed; merged to main; check ok, 1639 tests. Regenerated the style-guide HTML mirror (my docs commit had left map.html stale). Owed: approval of the new farm.png (two labels still touch until the data core moves).
- 2026-12-16: Hodor 004 data core moved to (0,-6), houses shift by one; merged to main; check ok, 1630 tests. Nine images redrawn as Golden/candidates/*.moved.png (three-specs, tentative, progress, cutaway, empty, stale, ticker, sample-sheet, presence); old images and tests kept, tests skipped by name until approval. Farm.png needs a re-render by Hodor 008 after the move.
- 2026-12-16: Developer approved the nine redrawn images after seeing the contact sheet ('Looks good'). Promoted to Golden/, tests unskipped; Game tests 71 pass. Farm.png still to be re-rendered by Hodor 008.
- 2026-12-16: Hodor 008 re-rendered farm.png on the final layout; labels checked by a new test; merged to main; check ok, 1640 tests. Owed: approval of farm.png.
- 2026-12-16: Developer approved farm.png; promoted to Golden/, test runs (Game 73 pass).
- 2026-12-16: Hodor 012 reported (31 of 36 tasks; check ok, 1731 tests); merged to main. Waiting on the developer: a mockup for the real cutaway (T018-T021, or drop them) and approval of 12 golden candidates (T033). Nothing pushed.
- 2026-12-16: 009 re-scoped against 003-006, 008, 010, 012 and set Planned (scope check done, standing permission). 40 tasks. Drawing tasks T027-T033 wait for a detail mockup of the alien site. Decisions taken on agent recommendation: lost rule per spec wording (close at first Start new day); adapters in MarsTown.Farm per 008 T037; edit built 008 to record every red test (T018-T019). Floyd's instructions (agent file) are not edited by Picard; T036 adds a note to docs/Agent_Project.md. Nothing pushed.
- 2026-12-16: Hodor 009 reported (29 tasks: data side, MarsTown.Aliens; check ok, 9 projects, 1840 tests); merged. Drawing T027-T033 wait for the alien-site mockup (being made, not yet approved). Open: 008 spec Status still lists the farm approval as owed (README says approved); adapters reach NewDay only when 008 T031 desk button is built. Nothing pushed.
- 2026-12-16: Developer approved the alien-site mockup (aliens.png, panel 8 included): tile (15,0), pitch 5, cap 6 sites, retire rule, path order. Hodor 009 resumed on T041-T058 and golden candidates. Nothing pushed.
- 2026-12-16: Hodor 009 report 2 (56 of 58 tasks; per-site data rework and drawing; check ok, 1887 tests); merged. 7 golden candidates (alien-*) await the developer's individual approval; T039 and T058 wait for the game-window walk after approval. Nothing pushed.
- 2026-12-16: Developer approved alien-one-site.png; promoted to Golden/, test runs. 6 alien candidates remain.
- 2026-12-16: Developer approved alien-3-open.png; promoted. 5 alien candidates remain.
- 2026-12-16: Developer approved the five remaining alien candidates (12-of-20, five-states, floyd-at-site, two-sites, three-sites); promoted, all 7 alien goldens run (Game tests 82). Hodor 009 resumed for T039 and T058 (game-window walk). Nothing pushed.
- 2026-12-16: Hodor 009 final report: all 58 tasks, walked in the game window with two Floyds; check ok, 1894 tests; Built, awaiting developer acceptance. Merged to main at the developer's request. Nothing pushed.
- 2026-12-16: Developer accepted 009; Status Done. Nothing pushed.
- 2026-12-16: Developer approved one added line in .claude/agents/floyd.md (Report to the colony: started, progress, done, bug_found and test_result). Edited with that approval. Nothing pushed.
- 2026-12-16: Goal set: a Floyd finds a total of 20 bugs. Developer amended Floyd's stop rule to 3 to 5 bugs per report (floyd.md edited at the developer's request). Floyd round 1 running. Nothing pushed.
- 2026-12-16: Floyd round 1 reported 3 bugs (F1 SpecStatusEditor expands $ in status text; F2 aliens split by path case; F3 same-named worktrees share one path in TrashDeriver). Merged; check ok, 1897 tests. Total 3 of 20 (goal). Left alone as spec-ambiguous: PresenceCalculator stale Picard rows, AlienProjector Floyd home on done with open aliens, SpecReader.Names number-only match, Ticker declined FromWatney, PlaceTypes vs WorkplaceLine Normalize hyphens. Nothing pushed.
- 2026-12-16: Floyd round 2 reported 3 bugs (F4 Tooltip opened left though it fit; F5 bracket text before a link swallowed in MarkdownConverter; F6 hash line in a code fence became the page title). Merged; check ok, 1900 tests. Total 6 of 20. Quota values for this row are approximate (not read). Not counted: JsonFields throw (unreachable), NewDay partial state on snapshot failure (spec silent). Nothing pushed.
