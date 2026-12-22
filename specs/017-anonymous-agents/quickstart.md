# Quickstart: Anonymous agents (017)

Prerequisites: Floyd's 2026-12-22 fixes are on the base; `dotnet` and Windows PowerShell 5.1.

1. Rules, no window: `powershell -NoProfile -File tools/check.ps1 -Only Store` runs the presence scenarios (new files `Anonymous*Tests.cs` in `tests/MarsTown.Store.Tests/Scenarios/Presence/`). Expect `check: ok`.
2. Colony JSON: `tools/check.ps1 -Only Colony` runs the contributor test that shows `anonymous_presence`.
3. Scene: `tools/check.ps1 -Only Scene` runs reader, spot, color, hover and not-by-color tests.
4. Hook: `tools/check.ps1 -Only Projects` runs `HookScriptTests` (a start for an agent with no definition now reports).
5. By hand, in a scratch repository: provision it (`marstown project provision <folder>`), then pipe
   `{"template_version":2,"actor":"agent","agent":"helper","kind":"started","feature":"004-map-ui-shell"}` to `marstown report`, open the game on the folder with `MarsTown.Game <folder>`: a red figure appears at the colony center and walks to the building of feature 004. Report `done` with the same name: it walks back to the center and disappears after about 10 seconds. A report with `"detail":{"file":"src/A.cs"}` sends it to that plot (or the farm when the file has no plot).
6. Images: render with `MarsTown.Game --render <colony.json> <out.png>` for the five candidates; look at `Golden/candidates/anonymous-*`.
7. Whole run: `tools/check.ps1`, `tools/tdd_check.ps1`, then the slow tests of each changed project.
