# Picard question queue

Questions the agents and I could not settle, with my recommendation for each. They are sent to the developer one batch of five at a time. Source markers are the spec numbers where the `[NEEDS CLARIFICATION]` appears. When the developer answers, the answer is written into the specs and the item is marked DECIDED.

## Batch 1 (DECIDED: developer accepted all five; written into specs 002, 004, 007, 009, 012, 013)

1. **Database: local or exported (002, 008, 013).** Recommend: the database is local and git-ignored, and one clone's worktrees all share it. The per-sol snapshots are written as JSON files in the repo and committed, so time-lapse works in any clone. Decisions and aliens stay in the database.
2. **How the game learns a test went red or green (007, 009).** Recommend: both. An agent's explicit report is the quick signal. The game's own test run at Start new day is the check, and when the two disagree the game's run wins.
3. **Where Claude may change code through the game (007).** Recommend: `src/` and `tests/` plus project files only. Never `docs/`, `specs/`, `.claude/`, `.specify/` or the database.
4. **Height of very tall buildings (004, 012, 013).** One answer for all three specs. Recommend: a fixed floor height up to 30 tasks. Above that the height stops at 30 floors and the label shows the true count. The time-lapse uses the same function.
5. **UI technology (004).** Recommend: MonoGame, isometric 2D. It is C#, and it can render a frame to PNG without a window for the golden-image tests.

## Batch 2 (DECIDED: developer accepted all five; written into specs 001, 004, 005, 006)

6. **Generated HTML (001).** Committed or git-ignored; staleness by timestamp or content hash. Recommend: commit it, and stamp each page with a hash of its Markdown, since a fresh clone resets file times.
7. **Report expiry (005).** Recommend: 30 minutes, one setting for all agents.
8. **Two agents on one feature (005).** Recommend: show both, and do not refuse the second.
9. **Planned back to Draft (006).** Recommend: allowed from the desk, with a confirmation, recorded as a commander decision. It edits the status line and leaves it uncommitted, like Mark Planned.
10. **Sample sheet (004).** Recommend: a test command renders it to PNG for the first version; a menu item in the game can come later.

## Batch 3 (DECIDED: developer accepted all five; written into specs 008, 009, 010)

11. **Farm files with no coverage figure (008).** Only the 40 riskiest files carry coverage today. Recommend: show them as a gray fallow plot marked "not measured", never red. Asking CodeMetrics to report coverage for all files is a separate change in `..\CodeMetrics` and your call.
12. **Farm files deleted since the report (008).** Recommend: drop the plot and list the file in the snapshot.
13. **Alien returns after dying (009).** Recommend: a new alien linked to the dead one; the dead one stays in history.
14. **Cap on aliens drawn (009).** Recommend: a fixed 12 shapes plus an exact count label.
15. **Trash scale (010).** Recommend: one pile that grows to a cap, with an exact count label.

## Batch 4 (DECIDED: developer accepted all five; written into specs 010, 011)

16. **Carol's 48-hour rest and an approved sweep (010).** Recommend: your approval overrides it, and the confirmation names any item younger than 48 hours.
17. **Where Carol's list is stored (010).** Recommend: as an event in the colony store. The list is derived from the repo, so nothing is lost if it is rebuilt.
18. **Research facility cost (011).** Recommend: a developer action only, no other condition.
19. **Demolishing the facility after Belle exists (011).** Recommend: refused while Belle's house stands; demolish her house first.
20. **Belle's downloads (011).** Recommend: ask you for every download, as the project rule says. A standing allowance like Starcross can be added later.

## Batch 5 (DECIDED: developer accepted all four; written into specs 012, 013, 014)

21. **Stakes after construction ends (012).** Recommend: they disappear when the last task is done.
22. **Finished building versus solid one (012).** Recommend: a finished building shows a flag on the roof, so done is distinct from in progress.
23. **Snapshot retention (013).** Recommend: keep all; pruning would be a developer-only action in a later feature.
24. **Where Scrooge's findings show (014).** Recommend: at his place always, and as a beacon at the desk only when a finding needs your decision.

## Defaults (DECIDED: developer accepted; written into specs 002, 004, 005, 006 and 008)

- Agent states: sleeping, walking, working, waiting for a decision.
- Ticker lines are written by the game from templates; Watney's own lines are a report kind in 002.
- "Awaiting merge decision" is a decision row that Picard creates.
- A `Workplace:` line in the agent file says where the agent appears; format fixed in spec 005.
- Sol numbering starts at 1.
