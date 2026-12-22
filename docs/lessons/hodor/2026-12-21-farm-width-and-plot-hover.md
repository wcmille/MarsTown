# A shade drawn over an object can hide the hover targets under it

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-af0b263d47b7fb198

Hover picks the topmost polygon of a target kind, so a full-footprint overlay of the same kind (the stale hatch) wins over every part beneath it; when splitting one object into several hover targets, test hovering each part in every state that adds an overlay. Also check status lines against the commit history before building: two "owed" tasks here (T016, T048) had already been settled by a promotion commit, and a caller computing layout with default parameters (the farm area at 4 buildings per line) disagreed with the scene, which only a test with more than six houses showed.
