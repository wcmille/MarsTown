# Restore files with a fresh timestamp, and compare rendered shapes at the same spot

Agent: hodor
Date: 2026-12-16
Branch: hodor/009-floyd-and-aliens

`Copy-Item` keeps the copy's old write time, so a file restored after unskipping golden tests looked older than the built assembly, MSBuild skipped the rebuild, and the next run still had the tests unskipped; set `(Get-Item f).LastWriteTime = Get-Date` after every restore. A grayscale check that compared crops at different slots passed even with two states drawn the same, because the background differed between slots; render each state alone at the same slot so only the shape can differ, then show the check fails when two states are drawn alike. When a data rework changes what a test reads (one global hunt state becoming one per worktree), first add the new accessor as a stub that returns the old value, move the existing tests to it, and keep them green while the new tests go red.
