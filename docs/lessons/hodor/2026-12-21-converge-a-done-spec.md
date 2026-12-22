# Converging a Done spec: check the status against the repo and pin untested guards

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-ab176262d4ecd24f9

On a spec that is already built, converge finds little code; the gaps are a status line that still owes images already promoted (check that `Golden/candidates/` and the named files exist, and find the promoting commit with `git log --diff-filter=A`), and guards in the code that no test pins (a `&& !MenuOpen` checked only for its sibling `DeskOpen`). For each such guard, write the test, drop the guard on purpose, see the test fail, then revert.
