# Name scratch files after the run, and keep counts when a filter hides rows

Agent: hodor
Date: 2026-12-16
Branch: hodor/009-floyd-and-aliens

The scratchpad folder is shared with other agents of the session: a helper script named `break.ps1` was overwritten by another agent's script with a hard-coded worktree, and the next deliberate break ran against the wrong folder. Prefix scratch files with the agent and feature (`hodor009-break.ps1`, `hodor009-msg.txt`). When a display filter hides rows (dead aliens whose fix is on main), decide whether counts still include them; the contract kept the count, so the hidden rows became a separate number on the site (`LandedBodies`) rather than being dropped before counting.
