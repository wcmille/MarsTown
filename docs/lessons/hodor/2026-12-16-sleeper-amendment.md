# Script deliberate breaks and revert them in a finally block

Agent: hodor
Date: 2026-12-16
Branch: worktree-agent-af59962b7166aa41a

Pin runs go faster and safer as one scratchpad script: each break is an exact old/new string on one file, applied, run with a test filter and `--logger 'console;verbosity=normal'` (quiet output hides the failing names), and restored in `finally`, then `git status --short` proves the tree is clean. Also, when a RED test asserts a state name, check the enum's wire name first (`waiting_for_decision`, not `waiting`): a typo makes a test red for the wrong reason, which only a later green run exposes.
