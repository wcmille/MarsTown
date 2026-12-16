# Scrooge notes

Last run: 2026-12-16, audited at commit 2c786d7

1. Task-count checks: count only lines starting `- [ ]` or `- [x]`; ids with suffixes (T036a) look like numbering gaps, ignore them.
2. Spec `History` lines go stale after renumbering or growth (task totals, task ids); grep them against tasks.md on every audit.
3. README "Depends on" is a short form of each spec's Dependencies section; compare the feature numbers, treat "(soft)" as part of the entry.
4. The two dead links reported by `node tools/check-md-links.mjs specs` in 001 are example text, not defects.
5. Hodor branches carry unmerged ticks; judge status only against the worktree being audited.
