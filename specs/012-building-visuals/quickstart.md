# Quickstart: Building Visuals

Prerequisites: the .NET 10 SDK and the local NuGet cache only (no downloads). Features 003, 004 and 005 are built.

1. Run the scene tests: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Scene.Tests`. Expect all green.
2. Height rule (US2, SC-002, SC-003): `Us2ProgressTests` (004) and `Us2FloorRuleTests` (012) cover 0, 5 of 10, 10 of 10, exactly 30, 1 of 40 and 39 of 40.
3. Stages, finished look, stakes, cutaway rule (US1, US3, US4): `Us1StagesTests`, `Us1FinishedTests`, `Us1TagsTests` (after T054: that no task tag is drawn), `Us3StakesTests` and `Us4CutawayRuleTests` assert primitives by part name and that the stages differ without colors; after Phase 11 (T064 to T066) `Us4RealCutawayTests`, `Us4OtherRoofsTests` and `Us4CutawayAroundTests` assert that an occupied roofed body draws back walls and a floor and no front wall or roof part.
4. Sprites (US5, SC-007): `Sprites/` tests draw with shapes and with a sprite set and compare the scene and the colony view; `SpriteRenderTests` in `MarsTown.Game.Tests` draws a generated PNG.
5. Golden images (SC-006, SC-008): run `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Game.Tests`. Candidate images in `tests/MarsTown.Game.Tests/Golden/candidates/` are skipped until the developer approves each one; compare them with `docs/mockups/2026-12-16/stages.png` and `agents.png`. No approved image in `Golden/` is edited.
6. To see it: render the stages fixture, `marstown-game --render tests/MarsTown.Scene.Tests/Fixtures/stages.json out.png`, or open a folder in the game (feature 004) and check each building against `stages.png`. For sprites add `--sprites <folder>` with `<key>.png` files.
