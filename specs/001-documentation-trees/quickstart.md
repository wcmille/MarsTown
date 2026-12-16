# Quickstart: Documentation Trees

Validation guide. Contracts: [cli](contracts/cli.md), [mirror page format](contracts/mirror-page-format.md), [scenario script](contracts/scenario-script.md). Entities: [data-model.md](data-model.md).

## Prerequisites

- .NET SDK 10 on Windows; no network needed.
- Work from the repository root.

## Run the fast tests (Red-Green)

1. Before writing code for a step in the plan's Test-First Order, write its tests and run them: `pwsh tools/check.ps1 -Only MarsTown.Docs.Tests`. Expect the new tests to fail for the right reason.
2. Write the code, run again, expect green.

## End-to-end on the real docs

1. `dotnet run --project src/MarsTown.Docs.Cli -- generate`
   Expected: exit 0; lists pages written; `docs/html/wiki/` and `docs/html/style-guide/` contain one page per Markdown page.
2. `dotnet run --project src/MarsTown.Docs.Cli -- check`
   Expected: exit 0, no page names printed.
3. Edit one page in `docs/wiki/`, run `check`.
   Expected: exit 1; output names that page as stale and says to run `generate`.
4. Add `docs/wiki/new-page.md`, run `check`.
   Expected: exit 1, names `wiki/new-page.md` as missing.
5. Run `generate`, then `check`.
   Expected: exit 0.

## Fixture folder check

`dotnet run --project src/MarsTown.Docs.Cli -- check --docs <fixture folder>` works on any folder with tree subfolders; the scenario harness does the same in tests.

## Done when

- All scenario tests pass, the repository test on the real `docs/` passes, and the constitution test passes.
- `node tools/check-md-links.mjs specs` passes.
