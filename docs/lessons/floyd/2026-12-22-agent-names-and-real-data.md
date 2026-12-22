# Check how real data spells names and what rule a derived fact is keyed on

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-a2453347dba626fc6

Two bugs came from the real Starcross store, not from fixtures: the hook lowercases agent names (`floyd`), and a rule keyed on a workplace list (colony-center only) matched agents that were never meant to be special. Fixtures use the capitalized names, so every exact compare passed. When a reader filters or compares by agent name, grep the whole of src/ for exact compares and for SQL `agent =` joins, and test with the lowercase spelling. A rule for one named agent (Picard) should key on the name, not on a data shape others can share. A read-only probe over the real store (a scratch console project) is the check that the fix reaches the screen; remember that live rows expire, so an expected "working" may have become "sleeping" by the time you look.
