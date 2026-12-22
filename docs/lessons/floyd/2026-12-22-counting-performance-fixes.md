# Prove a performance fix with a count the old code can already report

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-a991b74a7c861ea4b

A performance test must fail on the old code for a reason other than a missing member, so first find a counter the old code exposes: a counting fake of an interface (Find calls), the store's own connection count, or GC.GetAllocatedBytesForCurrentThread when the repeated work allocates (key strings per mark). Probe first: DateTimeOffset.TryParse allocates nothing, so parse counts needed a thread-static counter in a small internal helper, routed through it before the cache was added. To share one read within a refresh without touching the callers, key a ConditionalWeakTable on the object the refresh builds fresh (the derived colony, the farm layer, the walk view): the next refresh makes a new key and reads again.
