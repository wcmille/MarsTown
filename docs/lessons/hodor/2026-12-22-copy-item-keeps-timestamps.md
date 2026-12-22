# Restore a deliberately broken file by writing it, not by Copy-Item

Agent: hodor
Date: 2026-12-22
Branch: worktree-agent-a715cbd969253b9e0

To show that a test can fail, break the code on purpose and restore it. Restoring with `Copy-Item backup file` keeps the backup's old timestamp, so the incremental build thinks the file is unchanged and keeps the broken assembly: the next run fails for no reason. Restore with `[IO.File]::WriteAllText` of the saved text (it sets a new time), or touch the file before building. Also, measure a geometric bound (here pairwise body contact) for every state and every view before committing it: the plan measured the upright domes only, and the flat dead bodies were the ones over the bound.
