# Quickstart: validating the map

Prerequisites: .NET 10 SDK, packages restored from the local NuGet cache (MonoGame DesktopGL 3.8.6.1 included).

1. Fast scene tests (no graphics): `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Scene.Tests`.
2. Golden tests: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Game.Tests`. On a mismatch the test writes `<name>.actual.png` in the test output folder and names it in its message. New images wait in `Golden/candidates/` with their tests skipped by name until approved.
3. Render the sample sheet: `dotnet run --project src/MarsTown.Game -- --render-sheet sheet.png`; open it and compare with the approved mockup. Approving it means copying it to `tests/MarsTown.Game.Tests/Golden/sample-sheet.png`.
4. Render a colony: `dotnet run --project src/MarsTown.Game -- --render tests/MarsTown.Scene.Tests/Fixtures/three-specs.json out.png` (spec US1 sc.1).
5. Open a folder: `dotnet run --project src/MarsTown.Game -- <folder>`; arrow keys pan, the wheel zooms, hovering a building or house shows its full name; the map and ticker refresh every 2 seconds from the folder and its colony store, reading only. A folder without `specs/` shows the plain message.

Expected: tests green, images match goldens, two renders of the same JSON are byte-identical (SC-001).

Last run (T042, 2026-12-16): steps 1 and 2 green (Scene 134 tests in under 0.1 s, Game 31 tests in about 5 s, so no golden test is moved to the slow suite); steps 3 and 4 gave PNGs byte-identical to the approved `sample-sheet.png` and `three-specs.png`; a missing colony file gave one line on standard error and exit 2. Step 5 opens a window; its logic is covered by `MapSessionTests` and `EndToEndTests`. No slow tests are owed.

## Amendment 2026-12-16

6. Pan: hold the middle button on the map and drag; release. Try to drag the board off the window: it stops with part of it still visible. Zoom: put the mouse on a building and turn the wheel; the building stays under the mouse; put it on the dark space and zoom: the map zooms about the center.
7. Hover: with the mouse away no label shows; move onto a building, house, the data core, the colony center, the farm and a figure: each shows its label alone; move onto an alien: only the tooltip chip.
8. `dotnet run --project src/MarsTown.Game -- --render tests/MarsTown.Scene.Tests/Fixtures/three-specs.json out.png --hover data-core` shows the data core's label; without `--hover` no labels.
9. Resize: drag the window edge, maximize it, press F11 and again: the map fills the window at the same scale, the ticker stays at the bottom and fills the width; the pan limit and the wheel zoom still work; `--render ... --size 1920x1080 out.png` gives a 1920 by 1080 image.

Last run (amendment, 2026-12-16): step 1 green (Scene 503 tests); step 2 green (Game 121 passed, 45 skipped by name awaiting the candidates in `Golden/candidates/`); step 8: `--hover data-core` changes only the pixels of the label (`RenderOptionsTests`); step 9: `--size 800x600`, `1920x1080`, `1080x1920` give PNGs of those sizes and no `--size` is byte-identical to `--size 1280x720`. Steps 6, 7 and 9 in the window (middle drag, wheel at the mouse, hover, resize, F11) are covered by `MapSessionTests` and are the developer's walk; the agent did not drive the window.
