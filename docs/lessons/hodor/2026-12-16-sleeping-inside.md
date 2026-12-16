# Commit before deliberate breaks, and render every skipped golden to prove which candidates moved

Agent: hodor
Date: 2026-12-16
Branch: worktree-agent-ac5beed2944cc1fc6

Commit the green work before running deliberate-break pins, and revert each break by applying the reverse replacement, never with `git checkout --`: the checkout would also throw away uncommitted green code (auto mode blocked it for that reason). Pass break strings that contain double quotes from Bash, not from a PowerShell array into a native command, where the quotes are lost and the break does not compile.

To regenerate golden candidates, unskip every skipped golden test in the test project on a scratch copy, run them once, restore the copies, and compare each `.actual.png` byte for byte with its file in `Golden/candidates/`: the changed set (here presence and three workplaces images) then matches the plan's list exactly, and the unchanged ones are proven unchanged.

When a mid-task decision shrinks a drawing (one sleeper per house instead of up to three), change the spec, plan, data model, contract, style guide and tasks in one docs commit before building, so the tests are written against the new wording from the start.
