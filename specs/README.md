# MarsTown specs

Only the developer moves a spec from Draft to Planned. Build order is in [roadmap.md](roadmap.md). The shared description is [docs/MarsTown_Vision.md](../docs/MarsTown_Vision.md).

| # | Spec | Status | Depends on |
|---|---|---|---|
| 001 | [Documentation trees](001-documentation-trees/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16 | none |
| 002 | [Colony store](002-colony-store/spec.md) | Done (2026-12-16), templates v1 and v2; accepted by the developer 2026-12-16 | none |
| 003 | [Colony model](003-colony-model/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16 | 002 |
| 004 | [Map, UI shell and Watney's data core](004-map-ui-shell/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16; T043 tentative floors built and approved 2026-12-16; data core moved into the house row 2026-12-16, owed: approval of 9 redrawn images (Golden/candidates/*.moved.png) | 002, 003 |
| 005 | [Agent presence](005-agent-presence/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16 | 002, 003, 004 |
| 006 | [Colony center desk](006-colony-center-desk/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16 | 002 to 005 |
| 007 | [Watney acts](007-watney-acts/spec.md) | Draft | 002 to 006, 008 |
| 008 | [Farm and sols](008-farm-and-sols/spec.md) | In progress (2026-12-16); built T001-T030, T032-T037 (T037 adapters by 009); farm.png approved 2026-12-16; owed: T031 desk Start new day button and run indicator (needs a mockup) | 002, 003, 004, 006 (005 soft) |
| 009 | [Floyd and aliens](009-floyd-and-aliens/spec.md) | In progress (2026-12-16); data side built: T001-T026, T034, T035, T037, T038 and the Agent_Project part of T036 (aliens in the colony JSON, closer, 008 adapters); amended for one attack site per Floyd (US5, T041-T058: data side then drawing, built tests named there change); owed: T027 the alien-site detail mockup (revised, panel 8) and tile from the developer, then T028-T033 and T050-T058 drawing and golden candidates, the style-guide part of T036, T039 in the game window, T040 | 002 to 006, 008 (010, 012 patterns) |
| 010 | [Carol and trash](010-carol-and-trash/spec.md) | In progress (2026-12-16); built T001-T033, T039-T043; owed: T034 (detail mockup of the pile and beacon states), then T035-T038 (drawing, golden candidates) and T044 (wire into the game) | 002 to 006 |
| 011 | [Research facility, houses and Belle](011-research-facility-and-belle/spec.md) | Draft | 002 to 006 (010 soft) |
| 012 | [Building visuals](012-building-visuals/spec.md) | In progress (2026-12-16); built T001-T017, T022-T032; owed: T018-T021 real cutaway (needs a mockup), T033 the developer's approval of each candidate in tests/MarsTown.Game.Tests/Golden/candidates/ (stages, height, sprites, and the changed three-specs, tentative, progress, cutaway, stale, ticker, sample-sheet, presence, farm) | 003 to 006 (008 soft) |
| 013 | [Time-lapse](013-time-lapse/spec.md) | Draft | 003, 004, 008, 012 |
| 014 | [Remaining workplaces](014-remaining-workplaces/spec.md) | Draft | 002 to 006, 008 |
