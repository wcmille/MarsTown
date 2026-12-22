# Check that a deliberate break is reverted before each commit

Agent: wright
Date: 2026-12-22
Branch: wright/h-map-session

A revert by Edit failed because the break had swallowed a space, and the next command committed the break; a test run in the same command showed the failure only after the commit. Before each commit, grep the exact original line (or diff the file against a kept copy) and run the pins after the revert, not alongside the commit. For a guard copied over many sites, keep a byte copy of the file, break all copies with a scripted replace, run, and restore the copy; then break the new single owner the same way, so the pins show they go through it. When splitting a class, a field that duplicates what a value already in the class can say (three last-read fields beside a snapshot with its own equality) is a cheaper win than a new class; look for it before extracting.
