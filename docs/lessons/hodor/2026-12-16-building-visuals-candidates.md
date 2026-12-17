# Golden candidates across several drawing amendments

- When several amendments change the same golden images, build them all first and render each candidate once at the end; skip the failing golden tests by name with a script that reads the test log (test name on the `Failed` line, image name on the next message line).
- Candidates of other features whose tests are skipped can go stale silently: un-skip them for one run, compare each render with its candidate file, re-render the ones that changed and say so in the report.
- In Windows PowerShell 5.1, `Set-Content -Encoding utf8` writes a BOM, which ends up in a commit subject; write commit message files with the Write tool instead.
- Check a geometric claim on screen before testing it: in isometric projection the floor and the back walls cover exactly the silhouette the front walls and roof covered, so "the air where the front walls stood is not hit" has no screen point to test.
