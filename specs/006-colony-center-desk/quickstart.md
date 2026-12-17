# Quickstart: Colony Center Desk

Prerequisites: .NET 10 SDK, restored from the local cache (`powershell -NoProfile -File tools/check.ps1`), features 002 and 003 built.

1. Run the desk scenarios: `powershell -NoProfile -File tools/check.ps1 -Only Desk`. Each scenario (`tests/MarsTown.Desk.Tests/Scenarios/`) builds a fixture repo with the real store (`Harness/DeskFixture.cs`), plays reports and desk actions in C#, and checks the desk JSON, the spec files, the stored events and git.
2. US1: fixture with two Draft specs, one open question, one pending merge request: expect beacons 2, 1, 1.
3. US2 and US3: Mark Planned by the commander changes the `Status` line and the count; by an agent or Watney it is refused and the repo is unchanged.
4. US5: approve a merge and compare branch tips before and after: unchanged.
5. Store additions: `powershell -NoProfile -File tools/check.ps1 -Only Store`.
6. Beacons and the list panel: `powershell -NoProfile -File tools/check.ps1 -Only Scene` (`Scenarios/BeaconLayerTests.cs`, `BeaconHitTests.cs`, `BeaconHoverTests.cs`) and `-Only Game` (`tests/MarsTown.Game.Tests/Desk/`). The candidate images are in `tests/MarsTown.Game.Tests/Golden/candidates/` (`beacons-*.png`, `panel-*.png`); once the developer approves one, move it up into `Golden/` and remove the `Skip` of its test in `Desk/BeaconGoldenTests.cs`.

7. From the command line (T029): `marstown act --json '{"action":"approve-merge","actor":"commander","request_id":12,"confirmed":true}'`; agents ask with `{"action":"ask-question","actor":"agent","agent":"Hodor","text":"..."}`. Without `confirmed` the answer is `needs_confirmation` with the question; a refused or rejected action exits 1.
8. In the game window (T043): the beacons float over the review office, the audit office and Watney's data core (a row to the right of the core); hover one for its name and detail; click one (or press B, Shift+B, then Enter) to open the list over the dimmed map, click a kind in the strip to switch, click an item and use its buttons, Confirm or Cancel; Escape, the close mark or a click outside closes the panel; a click on the colony center opens the first kind that has items. There is no desk screen and no D key.

Contracts: [desk-actions](contracts/desk-actions.md), [store additions](contracts/store-additions-v2.md); model: [data-model.md](data-model.md).
