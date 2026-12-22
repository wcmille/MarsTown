# A task waiting on another spec may already be done by that spec

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-a6567a8f8a031489e

005 T054 waited for 004 T081; when unblocked, 004's own commits had already refreshed the test literals and promoted the `*.firstrow.png` renders. Before building a "waits for X" task, read `git log` of the files it names and grep the test project for `Skip =`; tick it with that evidence instead of re-rendering, and correct the spec's status line if its "owed images" are already in `Golden/`.
