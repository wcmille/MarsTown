# Hodor notes

1. A projection rule keyed on a state transition (for example "green kills a wounded alien") drops data that arrives after the transition; check what a late or repeated report does to an entity already in its final state.
2. For an end-to-end check against a real store, copy the database (and its WAL if non-empty) into the scratchpad and read the copy; run the same check against the pre-fix code to show the fix is what changed the result.
3. A store may be edited in place by others (look for `.bak-*` files beside it); compare against the backup to tell the code fix from a data fix.
4. In PowerShell 5.1, `git commit -F -` with a here-string pipes badly; write the message to a scratchpad file and use `git commit -F <file>`.
