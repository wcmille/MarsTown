# Spec review (2026-12-16)

Read-only review of specs 001 to 014 by a fresh agent, after the 24 decisions were written in. Item numbers are the reviewer's. Nothing here is fixed yet unless marked.

## A. Contradictions

1. 012 US3 sc.4 and FR-007 say a Planned status from a non-developer is not shown; 003 says the file is final authority and the colony shows it, flagged. Fix 012.
2. 013 FR-008 and US3 sc.2 route replay refusals through the permission table as "Watney declining", but the commander is allowed. Make replay read-only with its own message.
3. 005 still lists old agent states ("moving", "present") beside the DECIDED states; "waiting for a decision" has no scenario or trigger.
4. 006 US5 sc.4 (defer records nothing) conflicts with FR-004 and FR-008 (all three are decisions). Record defer as a non-actionable decision.
5. 006 assumption derives "awaiting merge decision" from the model; DECIDED says Picard creates the row. Rewrite 006 and 003 references.
6. 012 FR-002, SC-002, 004, 003 still say scaling is open or height equals task count without the 30-floor cap. Add the cap, a 40-task scenario.
7. 010 US1 sc.2, FR-002, SC-001 say N trash objects; DECIDED is one pile with a cap and a count label.
8. 012 FR-006 vs DECIDED Q21: stakes end when the last task is done; add a scenario.
9. 012 has no FR, scenario or image for the roof flag (Q22).
10. 005 US5 sc.2 rejects a report for an agent with no definition file; 003 lists it as unknown; 002 does not read agent files. Recommend: the store accepts it and the model shows the agent as unknown with no house.
11. 014 Wright has two places (farm and architecture place) but 005 and 003 allow one workplace type per agent. Recommend: the report names the place type; the `Workplace:` line may list several.
12. 010 FR-010 "no other agent is working" vs Picard always at the center. Picard and sleeping agents do not count as working.

## B. Decisions not carried through

13. The game's own test run at Start new day (Q2) is in 007 and 009 but not in 008. Add to 008; 007 and 009 depend on 008 or start with agent reports only.
14. 008 says snapshots are "shared by all worktrees" but Q1 made them committed files. State the fixed path, that Picard commits them, and which worktree's copy sets the sol counter.
15. Sol numbering: add a first-day scenario to 008 (first Start new day makes snapshot 1).
16. Q16 (48-hour names in the confirmation) and Q18 (facility developer-only; refusal while Belle's house stands; what makes the facility "built") have no requirement or scenario.
17. Q14 (12 alien shapes) is only an edge case; add FR and scenario.
18. Q9 (Planned back to Draft with confirmation): 006 US2 sc.4 still an assumption; add FR and scenario.
19. Q24 (Scrooge's findings): no FR or scenario for the beacon-only-when-a-decision-is-needed rule.
20. Q20 (Belle): 011 FR-014, US4 sc.2, SC-006 still mention a standing allowance.
21. 001: staleness still says "older" and modification times; FR-006 "or all pages" vs US3 sc.2.
22. 002: expiry "decided in planning" vs 30 minutes; boundary differs from 005.

## C. Dependencies

23. 006 US2 expects stakes, which belong to 012 (built later). Test status and beacon in 006; move the stakes check to 012.
24. 007 US3 sc.4 needs the sol counter (008) and demolish (011). Test refusal only.
25. 014 lists 012 as a dependency; probably not needed.
26. Soft dependencies (008 on 005, 012 on 008, 011 on 010) are missing from the README and roadmap.
27. Sync-tool ownership is spread over 002, 003, 006, 014; 014 FR-011 has no scenario and is out of order.
28. 009/008: failing tests show as aliens only up to the last Start new day; define how a Floyd-reported bug links to a test, and how an orphaned alien is closed.

## D. Untestable or incomplete

29. 008: "high" and "low" coverage have no thresholds.
30. 005: "walking home, then asleep" has no duration or end event.
31. 007 US5 sc.2: "rejected or recorded as Watney"; pick one.
32. 013 US4 sc.3 and FR-010: "unavailable or skipped as the setting says"; no setting exists; pick one.
33. 012: "underway" has no data source (tasks file has no in-progress marker).
34. 010 FR-002 (classification shown) vs FR-001 (nothing kept); say what shows before a list exists.
35. No scenarios for: 010 FR-012 to FR-014 and the 48-hour rule; 002 FR-013 and FR-020; 006 FR-011 and FR-012; 004 US6 sc.3; 007 FR-016 (refuse `docs/`, `specs/`).
36. 001: placeholder pages are in scenarios but not required by an FR.

## E. Leftover wording

37. All 14 checklists still show the NEEDS CLARIFICATION box unticked and stale counts.
38. Body text still says "undecided" or "see clarification" for UI technology (003, 004, 010, 012, 013, 014), scaling (003, 004, 012, 013), Carol (010), coverage (008), alien cap (009), 011 US2 sc.6.
39. 003 FR-014 has Scrooge doing the sync before his place exists (low priority).
40. FR order: 002 FR-020 before FR-019; 014 FR-011 between FR-007 and FR-008.

## F. Vision coverage

Nothing in the vision is uncovered, apart from the items above.

## Developer decisions on the open items (2026-12-16, accepted as recommended)

- Item 10: the store accepts a report from an agent with no definition file; the model shows that agent as unknown with no house.
- Item 11: a report names which place type it is for; an agent's `Workplace:` line may list several types (Wright: farm and architecture place).
- Item 13: spec 008 owns the game's own test run at Start new day; 007 and 009 depend on 008. Until 008 is built they work from agent reports only.
- Item 14: snapshot files go at a fixed path in the repo; Picard commits them, the game never does; the sol counter follows the main checkout's copy.
- Item 28: a Floyd report names the test; an alien with no matching test for a full sol is closed as "lost" by Start new day.

## Standing rule (developer, 2026-12-16)

Picard accepts agents' recommendations without asking, unless the choice is a technology choice, a download, or otherwise a tough decision. Accepted under this rule:

- Coverage thresholds: below 50 percent line coverage broken, 80 percent or more healthy, between them struggling (008).
- If the game's test run cannot be read, the day still advances and test results show as stale (008).
- Snapshot path: `data/snapshots/sol-NNNN.json` (008, 013).
- An alien with no matching test is "lost" at the next Start new day (009).
- Trash pile cap: 12 items (010).
- The research facility counts as built when the repo holds its `research/` folder; planning may confirm (011).
- Walking home takes 10 seconds, kept in the same settings place as the expiry (005).
- Buildings show done and not-done tasks only; solid means at least one task done; an "underway" state waits for a task marker (012).
