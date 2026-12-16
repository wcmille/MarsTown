# Quickstart: Remaining Workplaces

Prerequisites: features 2 to 6 and 8 built; repo restored from the local cache.

1. Fast tests for this feature: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Colony.Tests` (and `-Only MarsTown.Store.Tests` for the new kinds).
2. Scenarios: `tests/MarsTown.Colony.Tests/Scenarios/Workplaces/` hold fixture, event script and expected colony JSON for spec scenarios US1.1-1.5, US2.1-2.4 and US3.1-3.2.
3. Golden image: run feature 4's golden check on `Golden/workplaces-at-work.png`; the developer approves the first image.
4. Manual: open the project in the game; report as Scrooge with `marstown report` (kind `started`, `place_type` `audit-office`) and see Scrooge at the AUDIT OFFICE; report a `finding` with `needs_decision` true and see the labeled beacon at the colony center desk.
