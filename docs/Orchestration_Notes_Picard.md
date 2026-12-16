# Picard notes

1. Agents do not ask the developer questions. When many agents run (for example several `/speckit-specify`), tell each to leave its questions in the spec as `[NEEDS CLARIFICATION]` or in its report. Collect them in `docs/Orchestration_Question_Queue_Picard.md` with a recommendation for each, and send the developer one batch of five at a time. Do not send the next batch until they answer.

2. Agents started with worktree isolation branch from `main`, not from the orchestrator branch. While the specs exist only on the orchestrator branch, run planning agents in the orchestrator worktree, one folder each, and tell them not to use git write commands; Picard commits.

3. Standing rules from the developer (2026-12-16): accept agents' recommendations without asking unless the choice is a technology choice, a download or another tough decision. I may mark a spec Planned on my own if I have checked it for scope creep; record each as a commander decision. Build in the order in `specs/roadmap.md`, one Hodor per spec, until there is an MVP (specs 001 to 006).

4. Before Hodor builds new UI, the developer must approve a mockup (Hodor's rule). The colony scene mockup (artifact `673f657b-2c6e-4fde-9dde-768cda8f1fea`) is approved only "as a start" and its building heights do not yet equal task counts. Detail mockups still to make: building stages, agents asleep and at work, the colony desk. Spec 004 also needs the developer's approval to download MonoGame (not in the local NuGet cache; name exact packages, source and size first).

5. When a Hodor needs a spec checked for scope creep, use three or four read-only reviewers by folder, then apply the removals with one editing agent per folder group. Moved-to-plan items go in each spec's `checklists/requirements.md` Notes.

6. Quota log (developer, 2026-12-16): at each Hodor report, read the plan limits with `get_usage` and append a row with `powershell -NoProfile -ExecutionPolicy Bypass -File tools/log-quota.ps1 -FiveHourPercent N -WeeklyPercent N -ContextTokens N -Comment "<what was measured>"`. The log is `dev_tools/quota.csv` in the main checkout (git-ignored). `get_usage` is a deferred tool: load its schema with ToolSearch first. `pwsh` is not installed; use Windows PowerShell.
7. Standing permissions (developer, 2026-12-16): Picard may commit and merge into `main` at will for this conversation; Picard never pushes. Picard may mark any spec Planned once it is otherwise ready to start (scope checked, decision recorded).
8. Status of the build (2026-12-16): spec 001 built and merged. Hodors for 002, 003 (T001-T018) and 004 (until the first task that needs 003) are running. Mockups approved and saved in `docs/mockups/2026-12-16/`. One store template v2 contract in `specs/002-colony-store/contracts/template-v2.md` (002 tasks T037-T057). Next: merge each Hodor's report after re-running `tools/check.ps1`, then Hodors for 008 and 010 when 002 passes T036, then 005, 006, 009.
