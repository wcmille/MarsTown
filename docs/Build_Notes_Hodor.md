# Hodor notes

1. A projection rule keyed on a state transition (for example "green kills a wounded alien") drops data that arrives after the transition; check what a late or repeated report does to an entity already in its final state.
2. For an end-to-end check against a real store, copy the database (and its WAL if non-empty) into the scratchpad and read the copy; run the same check against the pre-fix code to show the fix is what changed the result.
3. A store may be edited in place by others (look for `.bak-*` files beside it); compare against the backup to tell the code fix from a data fix.
4. In PowerShell 5.1, `git commit -F -` with a here-string pipes badly; write the message to a scratchpad file and use `git commit -F <file>`.
5. When a UI moves from one controller to another, pin the old behavior through a small driver interface (open, select, press, confirm, texts, buttons) and run the same abstract pin class against both controllers; the new one is done when the pins pass through it.
6. Before choosing a screen position from a spec ("60 px over the roof"), render the scene once: a place at the top of the map has no room above it, and a hover label can sit where the spec puts the shape.
7. A headless PNG keeps the alpha the blend leaves, so a translucent full-screen layer (a dimmed map) looks lighter in an image viewer than in the window; say so when handing such a candidate over.
8. In Windows PowerShell 5.1, `Set-Content -Encoding utf8` writes a byte-order mark; write commit messages with `[IO.File]::WriteAllText(path, text, (New-Object Text.UTF8Encoding $false))` or the subject starts with an invisible BOM.
9. An in-memory file system fake that logs every operation (read, write, move, mkdir, delete) and can fail or interleave any one of them makes "never opens an existing file for writing", rollback at each step and atomic replace directly testable.
10. A test that passes on a do-nothing stub is a characterization: break the real code on purpose once (for example make it read a file it must not), see the test fail, revert, and say so in the commit's Red: line.
11. JSON output escapes an apostrophe as `'`; assert on the words around a quoted name, not on the quoted name.
12. Pointing LOCALAPPDATA at a scratch folder before `dotnet run` also moves NuGet's HTTP cache there; run the built dll (`dotnet <dll>`) for a dry run that must touch nothing else.
13. A Python rewrite that reads with the default newline and writes with newline='' turns CRLF into LF; with core.autocrlf true git stores LF anyway, so the "LF will be replaced" warnings are harmless; check `git show --stat` for whole-file churn.
14. In the PowerShell tool, `String.Replace` of a multi-line here-string silently misses CRLF files (and the tool can drop blank lines from literals); use the Edit tool for multi-line edits and check `git diff --stat` after any scripted edit.
15. A command line that must run under both Git Bash and PowerShell (for example a Claude Code hook) can be `powershell -NoProfile -NonInteractive -OutputFormat Text -EncodedCommand <base64>`: base64 has no character either shell expands; test it through `bash -c` and `powershell -Command`.
16. Inside a class with a property named `Scene`, a namespace path `Scene.Menu.X` binds to the property; add a `using` for the namespace instead.
17. Before giving an existing method an optional parameter, grep for it used as a method group: `Select(Layout.FarmDepth)` silently binds the new parameter to the element index.
18. A long multi-file edit does not fit in one Bash heredoc on Windows; write the script to the scratchpad with the Write tool and run it.
19. When generating pictures for approval, look at them: a fixture can name an occupant with an id the scene does not resolve and still pass every render test.
20. When a shared layout depends on who is present, check the lone-item rule while an item is leaving or arriving, not only when all are at rest; a built golden with a walker is a good probe.
21. Anything drawn smaller than a few pixels per feature (text on a roof, a stencil gap) can pass every geometry test and be unreadable; crop the render, scale it up and look before re-taking pins and candidates.
