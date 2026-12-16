# Quickstart: Remaining Workplaces

Prerequisites: features 2 to 6 and 8 built (they are); repo restored from the local cache.

1. Fast tests for this feature: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/check.ps1 -Only MarsTown.Workplaces.Tests`, and `-Only MarsTown.Colony.Tests`, `-Only MarsTown.Store.Tests`, `-Only MarsTown.Scene.Tests` and `-Only MarsTown.Game.Tests` for the other tasks.
2. Scenarios: `tests/MarsTown.Colony.Tests/Scenarios/workplaces-*.scenario.json` hold fixture, event script and expected colony JSON for spec scenarios US1.1-1.5 and US3.1-3.2; `tests/MarsTown.Workplaces.Tests/Scenarios/` hold US2.1-2.4; `tests/MarsTown.Store.Tests/Scenarios/Presence/` hold expiry and several Wrights.
3. Golden images: the candidates are in `tests/MarsTown.Game.Tests/Golden/candidates/workplaces-*.png`; the developer approves each one individually.
4. Manual: open the project in the game. Report as Scrooge with `dotnet run --project src/MarsTown.Cli -- report` (kind `started`, `place_type` `audit-office`, `template_version` 2) and see Scrooge at the AUDIT OFFICE (no feature named: the fallback); report again with `--feature 004-map-ui-shell` (a feature that has a building) and see him at that building; report a `finding` (any `needs_decision`, any feature) and see the triangle beacon with the count over the audit office (the findings tag on a building is gone, A1); report a `suggestion` and see the pentagon beacon over the review office; click either to open the list (spec 006 amendment).
5. Several Wrights: report as Wright, `place_type` `farm`, from two worktrees; each stands on his own farm tile, on the plots, in the order of the worktree paths.
