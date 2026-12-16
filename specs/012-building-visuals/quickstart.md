# Quickstart: Building Visuals

Prerequisites: the .NET 10 SDK and the local NuGet cache only (no downloads).

1. Run the fast tests: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Visuals.Tests`. Expect all green.
2. Height rules (US2, SC-002, SC-003): the `Views` tests cover 0, 5 of 10, 10 of 10, 30 and 40 tasks; completing one task changes exactly one floor.
3. Stages, flag, stakes, cutaway (US1, US3, US4): the `Painting` tests assert primitives per stage and that stages differ by fill and line style, not only color.
4. Sprites (US5, SC-007): the `Sprites` tests draw with shapes and with a sprite set and compare the colony JSON read before and after (identical).
5. Golden images (SC-006): run `dotnet test --filter "Category=Golden"` after feature 004's renderer exists; compare each image with the approved mockup. Approving a new golden image is the developer's step.
6. To see it: open a folder in the game (feature 004) and check each building against the sample scene.
