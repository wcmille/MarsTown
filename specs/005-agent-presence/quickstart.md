# Quickstart: Agent Presence

Prerequisites: .NET 10 SDK, solution restored from the local cache.

1. Run the presence scenarios: `powershell -NoProfile -File tools/check.ps1 -Only Store` (or `dotnet test tests/MarsTown.Store.Tests --filter "FullyQualifiedName~Presence"`).
2. Expiry by hand: in a scenario, report as Hodor on feature 004, set the test clock to T+29m59s (working), T+30m (walking), T+30m10s (sleeping). See [data-model.md](data-model.md).
3. "Is anyone on this?": report Hodor on 004, ask for 004 (on it) and 005 (nobody), then advance past expiry (nobody).
4. Animation table: run the animation test; adding a state without an entry fails naming it.
5. Golden images (after mockup approval): render the placeholder sheet for the four states with 004's PNG test command and compare with the golden files.

Contracts: [presence-library.md](contracts/presence-library.md), [workplace-line.md](contracts/workplace-line.md).

## Amendment 2026-12-16: sleeping inside the house (US7)

6. Sleeper rows (amended 2026-12-16): report as Hodor from two worktrees, send `done` from the first, set the clock to the walk's end: the first worktree has NO row while the second works (SUPERSEDED: a sleeping row for 60 minutes); send `done` from the second and set the clock to its walk's end: Hodor has the one unlabelled sleeping row (T055, T056).
7. Scene: `dotnet test tests/MarsTown.Scene.Tests --filter "FullyQualifiedName~Sleeping"` (T039, T041, T043).
8. Look at it: render a colony with a sleeping Hodor, `marstown-game --render tests/MarsTown.Scene.Tests/Fixtures/presence.json out.png`: the house has its roof cut away with the figure lying inside; compare with `docs/mockups/2026-12-16/sleeping.png` (T048).
9. Candidates (after approval of the board): the new and regenerated images are in `tests/MarsTown.Game.Tests/Golden/candidates/` (`sleeping-*`, `presence`, `workplaces-idle`, `workplaces-fallback`, `workplaces-findings`); none in `Golden/` changes.
