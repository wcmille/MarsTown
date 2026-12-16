# Quickstart: Carol and Trash

Validation guide. Prerequisites: .NET 10 SDK, `git` on PATH, packages from the local cache only.

1. Run the fast scenario tests for this feature: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Carol.Tests`.
2. Walk the main flow in the fixture repo (scenario `Us2SweepFlowTests`): build a repo with `main`, two merged branches and one stale worktree; the section shows `count` 3 and no list. The `CarolDouble` writes a list; the section shows the beacon with `remove_count` 3 and `approvable` true. `Approve` as `commander` records one event. The double starts and finishes the sweep; the next section has `count` 0 and no beacon.
3. Refusals: `Approve` as `agent` and as `watney` returns `refused`, writes no event, and the beacon is unchanged.
4. Waiting: report Hodor as `started` on a feature, approve, and check `waiting_for` is `["Hodor"]`; report `done` and check the beacon is `approved_ready`.
5. Golden images (after the developer approves the mockup): the four trash scenes in feature 4's golden-image check.
6. Safety check: the cross-cutting test runs the flow with a git shim that fails any write subcommand; it must pass.

Contracts: [carol-events.md](contracts/carol-events.md), [trash-colony-json.md](contracts/trash-colony-json.md). Data: [data-model.md](data-model.md).
