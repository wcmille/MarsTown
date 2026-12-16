# MarsTown specs

Only the developer moves a spec from Draft to Planned. Build order is in [roadmap.md](roadmap.md). The shared description is [docs/MarsTown_Vision.md](../docs/MarsTown_Vision.md).

| # | Spec | Status | Depends on |
|---|---|---|---|
| 001 | [Documentation trees](001-documentation-trees/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16 | none |
| 002 | [Colony store](002-colony-store/spec.md) | Done (2026-12-16), templates v1 and v2; accepted by the developer 2026-12-16 | none |
| 003 | [Colony model](003-colony-model/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16 | 002 |
| 004 | [Map, UI shell and Watney's data core](004-map-ui-shell/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16; T043 tentative floors built and approved 2026-12-16; data core moved into the house row 2026-12-16, owed: approval of 9 redrawn images (Golden/candidates/*.moved.png); amended 2026-12-16 (US7 middle-mouse pan, US8 zoom about the mouse, US9 labels only on hover, US10 colony center on the map, US11 resize and full screen), new tasks owed (T044 to T080), the hover board awaits approval | 002, 003 |
| 005 | [Agent presence](005-agent-presence/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16; amended 2026-12-16 (US7: agents sleep inside their houses, the roof cut away, one figure per house), US7 built 2026-12-16 and awaiting the developer's acceptance; owed: T046 promote the US7 candidates, T048 walk in the game window | 002, 003, 004 |
| 006 | [Colony center desk](006-colony-center-desk/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16; amended 2026-12-16 (beacons move onto the map, the desk screen goes away), new tasks owed (T031 to T050) | 002 to 005 |
| 007 | [Watney acts](007-watney-acts/spec.md) | Draft | 002 to 006, 008 |
| 008 | [Farm and sols](008-farm-and-sols/spec.md) | In progress (2026-12-16); built T001-T030, T032-T037 (T037 adapters by 009); farm.png approved 2026-12-16; owed: T031 desk Start new day button and run indicator (needs a mockup); amended 2026-12-16 (US5, the farm is as deep as the buildings, mockup waived): new tasks T038-T047 owed | 002, 003, 004, 006 (005 soft) |
| 009 | [Floyd and aliens](009-floyd-and-aliens/spec.md) | Done (2026-12-16): built; accepted by the developer 2026-12-16; all 58 tasks ticked, 7 alien golden images approved; amended 2026-12-16 (US6, a dead body leaves when its fix is on main): built T059-T070, awaiting developer acceptance | 002 to 006, 008 (010, 012 patterns) |
| 010 | [Carol and trash](010-carol-and-trash/spec.md) | In progress (2026-12-16); built T001-T033, T039-T043; owed: T034 (detail mockup of the pile and beacon states), then T035-T038 (drawing, golden candidates) and T044 (wire into the game) | 002 to 006 |
| 011 | [Research facility, houses and Belle](011-research-facility-and-belle/spec.md) | Draft | 002 to 006 (010 soft) |
| 012 | [Building visuals](012-building-visuals/spec.md) | In progress (2026-12-16); built T001-T017, T022-T032; owed: T018-T021 real cutaway (needs a mockup), T033 the developer's approval of each candidate in tests/MarsTown.Game.Tests/Golden/candidates/ (stages, height, sprites, and the changed three-specs, tentative, progress, cutaway, stale, ticker, sample-sheet, presence, farm) | 003 to 006 (008 soft) |
| 013 | [Time-lapse](013-time-lapse/spec.md) | Draft | 003, 004, 008, 012 |
| 014 | [Remaining workplaces](014-remaining-workplaces/spec.md) | In progress (2026-12-16); built T001-T040, T045-T054 (data side; offices, Scrooge at a building, findings tags, Wrights on farm tiles, desk beacons drawn); amended 2026-12-16 (findings and suggestions are beacons over the offices), new tasks owed (T057 to T066); owed: T043 the developer's approval of 9 candidates in tests/MarsTown.Game.Tests/Golden/candidates/ (workplaces-*, wrights-*, desk-*-beacon), T041 manual run, T042 (D10, D11), T044 style guide after T043; open decisions D9-D11, D15, D16, D18 in research.md | 002 to 006, 008 |
| 015 | [Sound effects](015-sound-effects/spec.md) | Draft | 003, 004, 008 (009, 010 soft) |
