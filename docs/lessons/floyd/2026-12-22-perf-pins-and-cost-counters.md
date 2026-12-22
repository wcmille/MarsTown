# Pin a fold with a seeded mix and its prefixes, then count its work

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-aa81afa095aee7f1f

A hash of the final colony from a seeded event mix missed a transient rule (Floyd sent home mid-run): pin the state after every few events of a shorter prefix too, and prove each pin fails on a deliberate break before rewriting. For a quadratic-to-linear fix, add a per-call cost counter (internal, seen by the tests only) to the old code first, so the Red is a count (3871500 visits for 2400 events) rather than a timing. Before "sharing" reads between callers, check what is written between them: reads separated by writes cannot be merged without changing the output.
