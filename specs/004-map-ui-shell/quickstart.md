# Quickstart: validating the map

Prerequisites: .NET 10 SDK, packages restored from the local NuGet cache (MonoGame DesktopGL 3.8.6.1 included).

1. Fast scene tests (no graphics): `pwsh tools/check.ps1 -Only MarsTown.Scene.Tests`.
2. Golden tests: `pwsh tools/check.ps1 -Only MarsTown.Game.Tests`. On a mismatch, look at `*.actual.png` and `*.diff.png` in the test output folder.
3. Render the sample sheet: `dotnet run --project src/MarsTown.Game -- --render-sheet sheet.png`; open it and compare with the approved mockup. Approving it means copying it to `tests/MarsTown.Game.Tests/Golden/sample-sheet.png`.
4. Render a colony: `dotnet run --project src/MarsTown.Game -- --render tests/MarsTown.Scene.Tests/Fixtures/three-specs.json out.png` (spec US1 sc.1).
5. Open a folder: `dotnet run --project src/MarsTown.Game -- <folder>`; a folder without `specs/` shows the plain message.

Expected: tests green, images match goldens, two renders of the same JSON are byte-identical (SC-001).
