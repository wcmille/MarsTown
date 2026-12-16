# Farm depth (008 US5)

1. Write layout expectations from the layout constants plus one literal check at today's value, so a later move of a constant fails one named test instead of a dozen.
2. To render golden candidates, run the skipped tests with the Skip removed for one run (the comparison writes `<name>.actual.png` to the test bin), copy them to `Golden/candidates/` and restore the file; never edit an approved golden.
3. In PowerShell, pass a commit message to git through a file (`git commit -F <file>`); a here-string piped to `-F -` is read as a path.
4. A method group passed to `Select` becomes ambiguous when the method gains an overload with two `int` parameters; use a lambda.
5. Merging into the orchestrator's worktree can be blocked by the permission classifier; merge the orchestrator's branch into your own to list the conflicts, abort, and report the branch.
