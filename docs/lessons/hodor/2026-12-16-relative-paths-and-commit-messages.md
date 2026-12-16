# Check a "one more ../" path rule against a same-folder case, and commit with -F

Agent: hodor
Date: 2026-12-16
Branch: hodor/001-images

A rule like "the mirror is one level deeper, so add one `../`" only holds for paths that climb out of the tree; a same-folder image needs the tree name too (`pic.png` becomes `../../wiki/pic.png`). Resolve to a docs-relative path, then prefix one `../` per mirror folder, and test a same-folder case. Separately, a PowerShell here-string passed to `git commit -m` broke on embedded quotes and turned words into pathspecs, so the next commit swallowed the staged code; write the message to a scratch file and use `git commit -F`. When checking paths in PowerShell, `[IO.Path]::GetFullPath` resolves against the process directory, not `Set-Location`: pass absolute paths.
