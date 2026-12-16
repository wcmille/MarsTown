# Quickstart: Colony Model

Prerequisites: .NET 10 SDK, `git` on the path, features 002's report path and views built.

1. Build and run the fast tests: `pwsh tools/check.ps1 -Only MarsTown.Colony.Tests`. Slow timing test: `dotnet test tests/MarsTown.Colony.Tests --filter "Category=Slow"`.
2. See the colony of this repository: `dotnet run --project src/MarsTown.Cli -- query colony --pretty`. Expect a feature per `specs/` folder and a house per `.claude/agents` file (SC-005).
3. See a refusal: `dotnet run --project src/MarsTown.Cli -- act --json '{"action":"mark-planned","actor":"agent","feature":"003-colony-model"}'`. Expect exit 1, `"status":"refused"`, `"by":"Watney"`, and the spec file unchanged.
4. See the tool definitions: `dotnet run --project src/MarsTown.Cli -- tools`.
5. Run the status sync: `dotnet run --project src/MarsTown.Cli -- sync-status`.
6. Run any scenario by name through `ScenarioRunner` (see tests); a wrong expected value prints the JSON path and both values.

Expected: no file under `specs/` changes except through `act` as the commander (left uncommitted), and nothing is committed, merged or pushed.
