# Quickstart: Agent Presence

Prerequisites: .NET 10 SDK, solution restored from the local cache.

1. Run the presence scenarios: `powershell -NoProfile -File tools/check.ps1 -Only Store` (or `dotnet test tests/MarsTown.Store.Tests --filter "FullyQualifiedName~Presence"`).
2. Expiry by hand: in a scenario, report as Hodor on feature 004, set the test clock to T+29m59s (working), T+30m (walking), T+30m10s (sleeping). See [data-model.md](data-model.md).
3. "Is anyone on this?": report Hodor on 004, ask for 004 (on it) and 005 (nobody), then advance past expiry (nobody).
4. Animation table: run the animation test; adding a state without an entry fails naming it.
5. Golden images (after mockup approval): render the placeholder sheet for the four states with 004's PNG test command and compare with the golden files.

Contracts: [presence-library.md](contracts/presence-library.md), [workplace-line.md](contracts/workplace-line.md).

## Amendment 2026-12-16: sleeping inside the house (US7)

6. Sleeper rows: report as Hodor from two worktrees, send `done` from the first, set the clock to the walk's end and to 60 minutes after it; the first worktree has a sleeping row beside the second's working row, then none (T036).
7. Scene: `dotnet test tests/MarsTown.Scene.Tests --filter "FullyQualifiedName~Sleeping"` (T039, T041, T043).
8. Look at it: render a colony with a sleeping Hodor, `marstown-game --render tests/MarsTown.Scene.Tests/Fixtures/presence.json out.png`: the house has its roof cut away with the figure lying inside; compare with `docs/mockups/2026-12-16/sleeping.png` (T048).
9. Candidates (after approval of the board): the new and regenerated images are in `tests/MarsTown.Game.Tests/Golden/candidates/` (`sleeping-*`, `presence`, `workplaces-idle`, `workplaces-fallback`, `workplaces-findings`); none in `Golden/` changes.
