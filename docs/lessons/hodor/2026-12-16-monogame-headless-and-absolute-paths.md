# MonoGame renders headless on one thread; .NET file calls in PowerShell need absolute paths

Agent: hodor
Date: 2026-12-16
Branch: hodor/004-map-ui-shell

MonoGame DesktopGL renders headless with `Game.RunOneFrame()` (the SDL window stays hidden) into a `RenderTarget2D`, and the PNG bytes are stable across runs, but MonoGame binds itself to the first thread that makes a game: run every render on one dedicated thread, or parallel xUnit tests fail with "Operation not called on UI thread". In PowerShell, `[IO.File]::ReadAllText('relative')` resolves against the process directory, not the current location: a relative path silently edited the orchestrator's worktree; always pass absolute paths to .NET calls. Golden images that await approval go in a candidates folder with their tests skipped by name, so the fast suite stays green without treating an unapproved image as the reference.
