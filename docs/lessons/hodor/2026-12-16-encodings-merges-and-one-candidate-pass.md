# Keep UTF-8 intact in scripted edits, and render candidates once, last

Agent: hodor
Date: 2026-12-16
Branch: worktree-agent-a9af2347a821c61e2

Windows PowerShell 5.1 `Get-Content` reads UTF-8 as ANSI and `"·"` becomes mojibake when the lines are written back: read and write with `[IO.File]::ReadAllText(path, UTF8)` and `UTF8Encoding($false)`, or use the Edit tool; a here-string replace also fails silently on CRLF files, so check the diff after every scripted edit. When layout constants and drawings change in several steps, render the golden candidates in one pass at the end (unskip, run, collect `*.actual.png`, restore the skips) so each image is approved once. A per-kind hash pin file (`scene-pins.txt`) shows exactly which kinds a change touched: compare old and new keys before refreshing it.
