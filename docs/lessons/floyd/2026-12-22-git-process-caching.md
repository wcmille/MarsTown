# Prove a git-process cache with a counting runner and a fingerprint of plain files

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-aeac2dae84d87854f

To cut git processes per refresh, inject the runner (a `GitRun` delegate) and count calls; first add the seam with the old logic so the red is a wrong count, not a missing member. A git state cache can be keyed on write times and lengths of `.git` HEADs, configs, packed-refs, loose refs and worktree records, tested on a fake `.git` folder of plain files with no git at all. Structural tests such as `NoSideEffectsTests` match source text (verbs, the word git in comments), so check them before renaming calls or writing doc comments.
