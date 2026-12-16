# Write commit messages and edited files without a byte-order mark; collect golden candidates from failing runs

Agent: hodor
Date: 2026-12-16
Branch: hodor/012-building-visuals

In Windows PowerShell 5.1, `Set-Content -Encoding utf8` writes a byte-order mark: a commit message file written that way put the mark before `feat(...)`, which breaks the `tools/tdd_check.ps1` subject match, and a re-written `tasks.md` gained a mark too. Use `[IO.File]::WriteAllText(path, text)` (UTF-8 without a mark) or the Edit tool. For golden candidates, run the failing golden tests once: `GoldenTests.CompareWithGolden` writes `<name>.actual.png` beside the test assembly, which can be copied to `Golden/candidates/` before the test is skipped; for an already skipped test, remove its `Skip` for one run and restore the file. When a drawing rule changes what a part means (a cutaway only on a building with tasks), search the other projects' tests for the part name: a Game test that builds its own folder relied on the old rule.
