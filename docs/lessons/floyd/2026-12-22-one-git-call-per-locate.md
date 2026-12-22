# Check the edge states before folding two git calls into one

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-ac023d8166d23525b

`git rev-parse --symbolic-full-name HEAD` fails with exit 128 in a repository with no commit yet, after printing the
other answers, where `git symbolic-ref` still names the branch. Before merging git calls, try the combined command on an
unborn branch, a detached worktree and a folder outside any repository, and pin each with a test. A seam that counts
calls (a fake locator, the shim git, a fake shim logging `$PID`) proves a performance fix without timing.
