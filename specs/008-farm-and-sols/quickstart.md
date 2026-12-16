# Quickstart: validating Farm and Sols

Prerequisites: Windows, .NET 10 SDK, git on the PATH. Run from the repository root.

1. Fast tests: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Farm.Tests`. All scenario tests (US1 to US4) pass; none runs CodeMetrics or `dotnet test` for real.
2. Farm from a fixed report: the US1 scenario builds a fake `dev_tools` folder (see [data-model.md](data-model.md)) and checks plot sizes, states and the draw list.
3. Start new day with fakes: the US2 scenarios script a commander, a fake runner and a fake test runner; expect `sol-0004.json` after sol 3 and the counter reading 4.
4. Failure: the US3 scenarios make the runner fail; expect no new file, the counter unchanged and a stale farm.
5. Slow tests (owed, run by hand): `dotnet test --filter "Category=Slow"` runs the real CodeMetrics and the real fast tests once against a tiny fixture project.
6. Check by eye: the snapshot appears under `snapshots\` uncommitted (`git status`); the game has made no commit.

Contracts: [ports](contracts/ports.md), [snapshot](contracts/snapshot-v1.md). Entities: [data-model.md](data-model.md).
