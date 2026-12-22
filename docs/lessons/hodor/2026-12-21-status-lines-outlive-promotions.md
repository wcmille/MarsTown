# A status line that names candidates can outlive their promotion

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-a76ca6a980109b832

When a feature's open tasks are all image approvals, check that `Golden/candidates/` still holds the named images and that the golden tests are still skipped before reporting them as owed. Picard promotes under the optimistic image policy without ticking the STOP tasks, so the status cell can keep saying "candidates waiting" after the images are golden. `git log --diff-filter=D -- <candidates folder>` shows the promotion commit to cite as evidence.
