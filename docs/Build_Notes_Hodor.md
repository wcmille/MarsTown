# Hodor notes

1. A projection rule keyed on a state transition (for example "green kills a wounded alien") drops data that arrives after the transition; check what a late or repeated report does to an entity already in its final state.
2. For an end-to-end check against a real store, copy the database (and its WAL if non-empty) into the scratchpad and read the copy; run the same check against the pre-fix code to show the fix is what changed the result.
3. A store may be edited in place by others (look for `.bak-*` files beside it); compare against the backup to tell the code fix from a data fix.
4. In PowerShell 5.1, `git commit -F -` with a here-string pipes badly; write the message to a scratchpad file and use `git commit -F <file>`.
5. When a UI moves from one controller to another, pin the old behavior through a small driver interface (open, select, press, confirm, texts, buttons) and run the same abstract pin class against both controllers; the new one is done when the pins pass through it.
6. Before choosing a screen position from a spec ("60 px over the roof"), render the scene once: a place at the top of the map has no room above it, and a hover label can sit where the spec puts the shape.
7. A headless PNG keeps the alpha the blend leaves, so a translucent full-screen layer (a dimmed map) looks lighter in an image viewer than in the window; say so when handing such a candidate over.
8. A Python rewrite that reads with the default newline and writes with newline='' turns CRLF into LF; with core.autocrlf true git stores LF anyway, so the "LF will be replaced" warnings are harmless; check `git show --stat` for whole-file churn.
