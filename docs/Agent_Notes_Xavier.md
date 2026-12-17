# Xavier notes

Last run: 2026-12-16, at commit c37415f (8 suggestions reported to the colony)

1. Size the files an agent must read at start (`wc -c`); the largest file read every session (Picard's open items, 53 KB) usually saves more than any rule edit.
2. Check each definition against the "Report to the colony" section of `docs/Agent_Project.md`: only Floyd's definition names it, so an agent that does not read that file will not report.
3. Compare dated or conversation-scoped permissions in notes with `docs/Characters.md`; they drift apart and agents read only one.
4. Report each suggestion to the colony with `kind` `suggestion`, a unique `detail.id` and `detail.title`; the report takes about 1.6 s per call through `dotnet run`.
