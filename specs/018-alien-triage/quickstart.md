# Quickstart: Alien triage (018)

Prerequisites: the 018 tasks built; Floyd's case-insensitive agent fix on main.

1. **Report with priorities.** In a scratch repository with MarsTown set up:
   `{"template_version":2,"actor":"agent","agent":"Floyd","kind":"bug_found","detail":{"count":3,"bugs":[{"id":"A","description":"a","priority":1},{"id":"B","description":"b","priority":3},{"id":"C","description":"c"}]}}`
   piped to `marstown report`. Expected: exit 0.
2. **A bad priority.** The same with `"priority":4`. Expected: exit 1, the reason names `priority`; nothing stored.
3. **The picture.** Open MarsTown on the folder (or `MarsTown.Game --render`). Expected: Floyd's site shows three aliens: the first bigger than normal, the second smaller, the third normal size and dark green; hover shows "High (1)", "Low (3)", "Unknown".
4. **Grayscale.** Render the scene in grayscale (the test strip): the three sizes still differ and the four states still differ by shape.
5. **Twelve big.** Report 12 bugs of priority 1: all 12 shapes inside the site, bodies touching by at most 2 px.
6. **Old data.** Open a folder whose reports have no priority: every alien is dark green and normal size; the count label and order are as before.
7. **Tests.** `tools/check.ps1 -Only Store`, `-Only Aliens`, `-Only Scene`; the candidates in `tests/MarsTown.Game.Tests/Golden/candidates/` are for the developer's look.
