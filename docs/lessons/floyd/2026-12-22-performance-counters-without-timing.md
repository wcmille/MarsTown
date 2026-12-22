# Prove a performance fix with a call counter or Assert.Same, and add the seam first as a stub

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-a2d6ef050b3e1be77

For performance bugs, the fast deterministic red is a counter on the costly call (an injected delegate that counts reads) or `Assert.Same` on a value that should be cached. tdd_check refuses "missing member" as a red reason, so add the new seam as a do-nothing stub first, see the count fail (for example 4 reads where 1 is expected), then implement. When a record caches a derived value in a private field, give it a copy constructor so `with` starts with an empty cache. When a cheap source (the map's last read) replaces a fresh read, mark the source's value seen at each fresh read, or an older value can overwrite newer data.
