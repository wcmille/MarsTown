# Quickstart: Carol and Trash

Validation guide. Prerequisites: .NET 10 SDK, `git` on PATH, packages from the local cache only.

1. Run the fast scenario tests for this feature: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Carol.Tests`.
2. Walk the main flow in the fixture repo (scenario `Us2SweepFlowTests`): build a repo with `main`, two merged branches and one stale worktree; the section shows `count` 3 and no list. The `CarolDouble` writes a list; the section shows the beacon with `remove_count` 3 and `approvable` true. `Approve` as `commander` records one event. The double starts and finishes the sweep; the next section has `count` 0 and no beacon. The double rechecks each item before removing it, as Carol does.
3. Refusals: `Approve` as `agent` and as `watney` returns `refused`, writes no event, and the beacon is unchanged.
4. Waiting: report Hodor as `started` on a feature, approve, and check `waiting_for` is `["Hodor"]`; report `done` and check the beacon is `approved_ready`.
5. Colony JSON: `ColonyIntegrationTests` opens the colony with `CarolContributor` and `CarolBeaconKind` registered in 006's `BeaconRegistry`; the trash items carry this feature's keys, `trash_pile` is top level and the `carol-list` beacon is in `desk.beacons`.
6. Golden images (after the developer approves a detail mockup of the pile and the beacon states, T034): the four trash scenes in feature 4's golden-image check.
7. Safety check: `NoGitWriteTests` runs the whole flow with a shim `git.exe` (`tests/MarsTown.Carol.GitShim`) first on PATH that refuses any write subcommand; the Carol double's own removals go to the real git. It must pass.

Contracts: [carol-events.md](contracts/carol-events.md), [trash-colony-json.md](contracts/trash-colony-json.md). Data: [data-model.md](data-model.md).
