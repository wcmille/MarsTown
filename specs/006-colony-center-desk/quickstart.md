# Quickstart: Colony Center Desk

Prerequisites: .NET 10 SDK, restored from the local cache (`pwsh tools/check.ps1`), features 002 and 003 built.

1. Run the desk scenarios: `pwsh tools/check.ps1 -Only MarsTown.Desk.Tests`. Each scenario builds a fixture repo, plays an event script (reports, commander and agent actions, file edits) and compares the desk JSON with the expected JSON.
2. US1: fixture with two Draft specs, one open question, one pending merge request: expect beacons 2, 1, 1.
3. US2 and US3: Mark Planned by the commander changes the `Status` line and the count; by an agent or Watney it is refused and the repo is unchanged.
4. US5: approve a merge and compare branch tips before and after: unchanged.
5. Store additions: `pwsh tools/check.ps1 -Only MarsTown.Store.Tests`.
6. Panel (after mockup approval): golden-image tests in the app test project; the developer approves the first images.

Contracts: [desk-actions](contracts/desk-actions.md), [store additions](contracts/store-additions-v2.md); model: [data-model.md](data-model.md).
