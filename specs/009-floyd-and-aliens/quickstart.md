# Quickstart: validating Floyd and Aliens

Prerequisites: Windows, .NET 10 SDK, git on the PATH; features 2 to 6, 8, 10 and 12 built (they are). Commands run from the repository root.

1. Run the tests: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/check.ps1 -Only MarsTown.Aliens.Tests`, then `-Only MarsTown.Farm.Tests`, `-Only MarsTown.Scene.Tests` and `-Only MarsTown.Game.Tests`. All pass (each was written first and seen to fail).
2. Report a hunt in a fixture or real repo: `'{"template_version":2,"actor":"agent","agent":"Floyd","kind":"started","place_type":"alien-attack-site"}' | dotnet run --project src/MarsTown.Cli -- report`.
3. Report 2 bugs: send a template version 2 `bug_found` with `detail` of count 2 and two bugs ([contract](contracts/report-template-v2.md)). Expect `status: stored`; with count 2 and one bug entry, expect `status: rejected` naming `detail`.
4. Read the colony JSON with the game's source: the `aliens` key shows `floyd` `at_site`, `count` 2, `open_wounded` 2 and two shapes ([contract](contracts/aliens-colony-json.md)). Start the game on the repo: Floyd stands at the alien site and the label reads 2 (after the mockup is approved and the drawing built).
4b. Report from a second worktree (another path, same agent name Floyd): the `aliens` key then lists two `sites`, in worktree path order, each with its own `floyd`, counts and shapes; the game draws a second site down and left of the first, each Floyd at his own site, one shared Floyd house (after the drawing is built).
5. Send a `test_result` with one red entry for a bug's test: that alien is wounded. Send it green: dead. With none left, Floyd goes home.
5b. Kill two aliens with green results that carry `commit` (`git rev-parse HEAD` after committing each fix on the worktree's branch), then merge only the first fix into `main`: the game draws the second dead body and not the first; the count label is unchanged (US6).
6. Press Start new day (008): a failing test with no Floyd report becomes a wounded alien; an open alien with no test is closed as lost; an unreadable test run marks aliens stale without changing their state.
7. The alien golden candidates in `tests/MarsTown.Game.Tests/Golden/candidates/alien-*.png` are the images the developer approves one by one; after approval their tests run.

Contracts: [template v2 (002)](contracts/report-template-v2.md), [library](contracts/aliens-library.md), [colony JSON](contracts/aliens-colony-json.md). Entities: [data-model.md](data-model.md).
