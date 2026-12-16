# Quickstart: validating the Colony Store

Prerequisites: Windows, .NET 10 SDK, git on the PATH. Commands run from the repository root.

1. Run the tests: `dotnet test tests/MarsTown.Store.Tests`. All scenario tests (US1 to US7), and constraint tests pass. (Per the constitution each was written first and seen to fail.)
2. Build the command: `dotnet build src/MarsTown.Cli -c Release`; then use `marstown` from the output folder.
3. Report: `marstown report --json "{\"template_version\":1,\"actor\":\"agent\",\"agent\":\"Hodor\",\"kind\":\"started\",\"feature\":\"002-colony-store\",\"message\":\"building\"}"`. Expect JSON `status: stored` with an `event_id`. From Windows PowerShell 5.1, which strips the double quotes inside native arguments, pipe the report instead: `'{"template_version":1,"actor":"agent","agent":"Hodor","kind":"started","feature":"002-colony-store","message":"building"}' | marstown report`.
4. Reject: send the same report without `agent`. Expect exit code 1, `status: rejected`, a reason naming `agent`, and an unchanged event count.
5. Share: from a second worktree (`git worktree add ..\w2`), run `marstown query --on-feature 002-colony-store`. Expect Hodor with the first worktree and the last report time.
6. Finish: report `done` for the feature; the same query now says nobody is on it.
7. Outside a repository: run `marstown report` in an empty folder. Expect a clear message and no file created.

Contracts: [CLI](contracts/marstown-cli.md), [report schema](contracts/report-template-v1.schema.json), [SQL](contracts/sql-contract.md). Entities: [data-model.md](data-model.md).
