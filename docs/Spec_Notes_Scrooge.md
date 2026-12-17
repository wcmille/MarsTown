# Scrooge notes

Last run: 2026-12-16, audited at commit c37415f

1. Task-count checks: count only lines starting `- [ ]` or `- [x]`; ids with suffixes (T036a) look like numbering gaps, ignore them.
2. Spec `History` lines go stale after renumbering or growth (task totals, task ids); grep them against tasks.md on every audit.
3. README "Depends on" is a short form of each spec's Dependencies section; compare the feature numbers, treat "(soft)" as part of the entry.
4. The two dead links reported by `node tools/check-md-links.mjs specs` in 001 are example text, not defects.
5. Hodor branches carry unmerged ticks; judge status only against the worktree being audited.
6. Tasks that say "Waits for <other spec> T0nn" go stale when that task is ticked; on every audit check each waiting task against the task it waits for.
7. To report to the colony, pipe a template v2 JSON report to `src/MarsTown.Cli/bin/Debug/net10.0/marstown.exe report` (`started`, `finding` with `detail.id` and `detail.title`, `done`).
8. Exact duplicate ids that are not suffixed (002 T036 appears once as a task and in a phase title; check with `^- \[` anchors) need checking against task lines only.
