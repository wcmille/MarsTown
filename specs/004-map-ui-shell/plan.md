# Implementation Plan: Map, UI Shell and Watney's Data Core

**Branch**: not applicable (spec directory `specs/004-map-ui-shell`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/004-map-ui-shell/spec.md`

## Summary

A pure function turns the colony JSON (feature 003) into a scene: a flat, ordered list of draw primitives (polygons, lines, text) for an isometric map, plus ticker lines built from templates. A small MonoGame (DesktopGL) shell draws the primitives to a window or, in tests, to an off-screen render target saved as PNG. All graphics are shapes and a built-in bitmap font drawn by code, so no asset files are used (FR-013). Tests compare the primitive list (fast, exact) and golden PNGs (the real pixels). The map keeps no state of its own: every refresh reads the colony JSON again (FR-001). Everything is built Red-Green.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (net10.0), as feature 002.

**Primary Dependencies**: `MonoGame.Framework.DesktopGL` 3.8.6.1 (with `MonoGame.Library.SDL` and `MonoGame.Library.OpenAL`; approved by the developer, in the local NuGet cache) in the game project only; `System.Text.Json` (framework). The scene library has no MonoGame dependency.

**Storage**: None. Input is colony JSON (003) and event JSON (002 `query --history`); golden PNGs are test data files.

**Testing**: xUnit. Scene tests (primitives, ticker, sample sheet completeness) are plain unit and scenario tests. Golden-PNG tests render through MonoGame on a hidden window; task T001 proves this works before any other UI work (see research R1).

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: Desktop app (MonoGame DesktopGL) plus headless scene library.

**Performance Goals**: A scene for 14 features and 10 agents is built and drawn well inside one frame at 60 fps; no timing test is written (SC-003 is "promptly").

**Constraints**: Read-only map (FR-015), except 003's status sync once at launch (`Program.Launch`, T087, T088; render commands and the refresh never write). Same colony JSON gives the same primitives and the same PNG (FR-014). State never by color alone (FR-016). No asset files (FR-013). No network, no Claude session.

**Scale/Scope**: Up to about 30 features, 10 houses, a ticker of the last 50 lines. Fixed golden canvas 1280 x 720.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | This is the first view of the game | Pass |
| II. Windows desktop app in C# | C#/.NET 10, MonoGame DesktopGL, Windows only | Pass |
| III. Red-Green TDD | Phases below start with failing tests, seen red before code; see Red-Green order | Pass |
| IV. Markdown is definitive | The look is the approved mockup and later the style guide (001); this plan adds no Markdown trees | Pass |

Post-design re-check: pass. Four projects, each justified under Project Structure. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

The ten steps below are the order; tasks.md groups them by user story. Every code task is preceded by a test task and a "run, see red for the right reason" step. UI tasks that build new drawings wait for an approved mockup (Hodor's rule, Picard note 4); the approved colony scene mockup is "a start" and its building heights do not yet equal task counts, so the tasks marked [MOCKUP] in tasks.md are blocked until the developer approves a mockup that matches FR-003.

1. **Headless render proof (first task)**: prove a golden PNG can be rendered with MonoGame DesktopGL on a hidden window or a software path, byte-identical across two runs. Nothing else UI starts until this passes (R1).
2. **Scene input and layout**: colony JSON reader, deterministic layout, labels (US1).
3. **Progress and height**: floors, outline, bar, true count label (US2).
4. **Agent at a building, cutaway placeholder, houses** (US1 houses, US3).
5. **Missing and stale data, not-a-project folder** (US4).
6. **Ticker** (US5).
7. **Sample sheet and completeness test** (US6).
8. **Renderer and golden images**: the MonoGame renderer, golden PNG scenes, repeat-render identity, the render command (SC-001, FR-014).
9. **Shell**: window, 60 fps loop, refresh from the model, label hover and camera (moved-to-plan items).
10. **End to end with the real model** once 003 is built.

## Project Structure

### Documentation (this feature)

```text
specs/004-map-ui-shell/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── colony-input.md      # colony and event JSON the scene reads
│   └── game-command.md      # window and render command
└── tasks.md                 # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── MarsTown.Scene/              # headless: no MonoGame
│   ├── ColonyReader.cs          # colony JSON -> view data (tolerant of missing parts)
│   ├── Layout.cs                # isometric projection, grid placement
│   ├── SceneBuilder.cs          # colony -> Scene (list of Primitive)
│   ├── Primitives.cs            # Polygon, Line, Text records
│   ├── BitmapFont.cs            # 5x7 glyph table drawn as rectangles
│   ├── Ticker.cs                # templates and event -> TickerLine
│   ├── SampleSheet.cs           # one scene with every map-object kind
│   └── FolderCheck.cs           # specs/ present?
└── MarsTown.Game/               # MonoGame DesktopGL app, assembly marstown-game
    ├── Program.cs               # window, or --render <colony.json> <out.png>
    ├── PrimitiveRenderer.cs     # draws a Scene to a RenderTarget2D or the screen
    └── PngWriter.cs             # render target -> PNG
tests/
├── MarsTown.Scene.Tests/        # fast: scene, ticker, sheet, folder check
│   ├── Fixtures/                # colony and event JSON files
│   └── Scenarios/
└── MarsTown.Game.Tests/         # golden PNG tests
    ├── Golden/                  # approved PNGs (test data, not game assets)
    └── GoldenTests.cs
```

**Structure Decision**: The scene library is separate from MonoGame so most tests are fast and need no graphics device (FR-001 and FR-014 become tests on primitives); the game project holds only drawing and the window; two test projects keep graphics tests apart. The solution `MarsTown.sln` (owned by 002) gets the four projects added. Fixture repos for end-to-end tests reuse the 002 harness (`tests/MarsTown.Store.Tests/Harness`) once 003 exists; until then fixtures are colony JSON files.

## Design decisions (details in research.md)

- **D1** Primitive list as the test seam (R2). **D2** Built-in 5x7 bitmap font, since a MonoGame SpriteFont needs the content pipeline and asset files (R3). **D3** Fixed iso geometry constants (data-model.md). **D4** Colony input is a JSON contract, not a project reference to 003 (R4); reconcile when 003 is planned. **D5** Ticker lines come from the 002 event history; templates per kind (R5). **D6** Golden compare is exact on the same machine, with a documented per-pixel tolerance proposal (R6). **D7** Moved-to-plan items: hover shows the full name; arrow keys scroll and the wheel zooms (R7).

## Complexity Tracking

(empty)

## Amendment 2026-12-16: pan, zoom about the mouse, hover-only labels, the colony center on the map

Developer requests (spec US7 to US10, FR-017 to FR-024). 004 stays Done; new tasks T044 to T080 (tasks.md Phase 12). Written in Watney coordinates (data core (0, 0)); the code may still use the old origin until the conversion task, which changes only the tile numbers.

**Design**
- **Camera** (`MarsTown.Scene/Camera.cs`): add `Drag(start, current)` (grab: the point under the mouse at the press stays under it), `ZoomAt(steps, mouse, board)` (keeps the world point under the mouse, else the map-area center) and `Limit(boardBounds, mapArea)` (keeps at least 96 px of the board's bounding box in the map area on each axis; applied after every pan, drag, key and zoom). `Scene` gets `BoardBounds` (the bounding box of the `ground` primitives; the map area is the window above the ticker strip). `MapSession` gets `BeginDrag`, `DragTo`, `EndDrag`; `MapWindow` reads `Mouse.MiddleButton`, ends a drag when the button is up or the window loses focus, ignores camera input while the desk is open, and passes the mouse position with the wheel.
- **Hover labels**: every label is built through one path, `Shapes.Label`, which now writes into `Scene.Labels` (object id to its label primitives) instead of `Scene.Primitives`. `Scene.WithHover(objectId)` returns the scene with that object's label primitives appended last (above everything). `Hover` gets `ObjectAt(scene, view, point)` returning the object id (topmost body under the point; label parts are never hit-tested); `At` keeps returning the tooltip text. `Tooltip` is unchanged except it is skipped when its text equals the label (D1). Not labels, so unchanged: progress bar and percent, STALE, alien count and "more", state tags, bubbles, banner, ticker.
- **Sample sheet**: two bands, at rest (no labels) and hovered (`WithHover` per kind); captions stay (G4).
- **Colony center**: `Layout.ColonyCenterTile = (0, 2)` (was (-2, 0) until 2026-12-16), size 2; drawn by one `ColonyCenterDrawing` used by `SceneBuilder` and `SampleSheet` (kind `colony-center`, paved square, back walls, desk), always drawn (003 lists it from the start), Picard's figure inside through the presence drawing with the roof cut away. Beacons, the desk screen and where waiting items show are undecided (developer is answering Picard) and are not built here.
- **`--render`** gets `--hover <object-id>`; the golden tests use it.

**Decisions for the developer** (board: docs/mockups/2026-12-16/Hover.dc.html)
- **D1** label and tooltip: proposed, the label (name, above the object, hover only) and a separate tooltip chip only for extra detail, never a duplicate; alternative, one chip with the label as its first line.
- **D2** what is a label: name boxes only; state text (percent, STALE, alien count, state tags, ticker, banner) stays visible. Alien count: hide too?
- **D3** no label while dragging, over the ticker, outside the window or with the desk open.
- **D4** the pan limit: 96 px of the board's bounding box (a guess); "board" means the ground polygon's bounding box, not each object.
- **D5** the colony center at (0, 2) (developer decision 2026-12-16; (-2, 0) before), 2 by 2, instead of the large central pad of colony.png (why: free, adjacent to Watney, clear of the farm, offices, house row; the concept image is not the layout).
- **D6** the pending golden candidates (layout moved, 012, 014) and the Watney coordinates conversion: re-render those without labels and with the center in one pass, so each image is approved once (proposed), or leave them and add a second set.
- G1 to G10 are on the board.

**Images that change** (new candidates only; approved files in `tests/MarsTown.Game.Tests/Golden/` are never edited; their tests are skipped by name as the `.moved` ones are, with a new candidate named `<name>.hover.png` in `Golden/candidates/`). Every image built through `SceneBuilder` contains the data core's label, so all change; the first run of T056 lists the failing tests, and that list is the truth. Expected approved images: `three-specs`, `progress`, `cutaway`, `empty`, `stale`, `tentative`, `ticker`, `sample-sheet`, `farm`, `presence`, `alien-3-open`, `alien-12-of-20`, `alien-five-states`, `alien-floyd-at-site`, `alien-one-site`, `alien-two-sites`, `alien-three-sites` (the alien count boxes stay). The desk images (`desk-beacons`, `desk-confirmation`, `desk-empty`, `desk-open-list`, `desk-selected`) are drawn by the desk panel, not by `SceneBuilder`: expected unchanged (confirm in the red run). Existing candidates in `Golden/candidates/` (`cutaway`, `farm`, `height`, `presence`, `progress`, `sample-sheet`, `sprites`, `stages`, `stale`, `tentative`, `three-specs`, `ticker`, `workplaces-at-work`, `workplaces-fallback`, `workplaces-findings`, `workplaces-idle`, `wrights-one`, `wrights-three`, `wrights-five`, `desk-xavier-beacon`, `desk-scrooge-beacon`) were rendered with labels and stay as they are until the developer approves, discards or re-renders them (D6). New hover images (no old image to replace): `hover-building`, `hover-house`, `hover-agent`, `hover-data-core`, `hover-farm`, `hover-colony-center`, `hover-overlap`. Scene pins: `Pins/scene-pins.txt` changes on purpose (labels leave the primitive list, the center joins it).

**Built tests that change** (listed by Grep; the red run names the exact ones): Scene.Tests files that read a `label` or `label_box` primitive without a hover: `Us1ColonyTests`, `Us2ProgressTests`, `Us3CutawayTests`, `Us4MissingStaleTests`, `Us1TentativeFloorsTests`, `NotByColorAloneTests`, `WorkplaceNotByColorTests`, `PrimitivesTests`, `LayoutTests`, `AlienFloydTests`, `AlienSiteReaderTests`, `FarmLayerTests`, `PresenceSceneTests`, `WorkplaceSceneTests`, `WorkplaceFindingsTests`, `Us6SampleSheetTests`, `CameraHoverTests`, `TooltipTests`, `SceneOutputPinTests`; Game.Tests: `ColonyContractTests`, `WorkplaceGoldenTests`, `MapSessionTests` (hover returns a scene). Each changes to read the label from `scene.WithHover(id)` and to assert it is absent at rest.

**Assumes the desk or the colony center** (for Picard's report): D3 (no label while the desk is open) and the desk goldens; the colony center story (US10) is independent of beacons and the desk screen; the sample sheet's existing plaza at (0, 8) old / the same kind moves to the shared drawing.

**Resize and full screen (US11, FR-025 to FR-027)**: the scene's width and height become parameters of the build (`SceneBuilder.Build(view, ticker, size)`; the constants stay as the default 1280 by 720, so every existing call and golden image is unchanged). Today `SceneBuilder.Width` and `Height` are used by `MapWindow` (back buffer), `Camera` (the center), `Tooltip` (right edge) and `DeskPanel`; those take the size from the scene or the window. The ground and the data core stay in world coordinates; the background, the ticker strip (anchored to the bottom, full width), the banner (centered) and the tooltip (kept inside) are screen-anchored. The map area is the window above the ticker strip; `Camera.Limit` and `ZoomAt` take it as a parameter. On a resize the camera offset is adjusted so the world point at the center of the old map area is at the center of the new one. `MapWindow` sets `Window.AllowUserResizing`, handles `ClientSizeChanged` (minimum 640 by 480), F11 (`ToggleFullScreen` / borderless, remembers the windowed size). `--render --size WxH` is the test seam.

Decisions for the developer (recommendation first): **D7** a bigger window shows more map at the same scale and keeps the center (recommended) rather than scaling the map to fit, which would stretch or letterbox; **D8** minimum size 640 by 480; **D9** F11 for full screen, remembering the windowed size; **D10** start maximized or at 1280 by 720 (recommended: 1280 by 720, remembering nothing between runs); **D11** the desk screen stays at its own size and centered in a bigger window until the desk's future is decided. **Mockup: none needed.** The strip and banner already exist as approved; they only follow the window edges. A panel would be needed only if the developer wants a different strip for narrow or portrait windows (for example wrapped text).

Images that change: none (default size). New candidates: `size-800x600`, `size-1920x1080`, `size-3440x1440`, `size-1080x1920` (the three-specs fixture; only candidates, never edits; the developer approves them like any golden).

**Full bars on hover (FR-028, 2026-12-16)**: the developer added that a 100 percent (green) progress bar shows only on hover. `BuildingDrawing.ProgressBar` writes a full bar and its percent into the object's hover parts (`Scene.Labels`, the same path as the label), so `WithHover` adds them and the at-rest list has none; a bar below 100 percent is unchanged. A test pins 99 percent at rest. The images with a full bar join the `.hover.png` candidates (T086). Built tests that change: those reading a done building's bar at rest (named by the red run).

## Amendment 2026-12-18: buildings per line, 8 views, rotate buttons, press handling (US12 to US14, FR-029 to FR-034)

Build order: this spec first, then 005, then 012 (all three change `src/MarsTown.Scene`). 005's agent spots and 012's roof number are written in ground coordinates on top of this amendment's projection.

**Buildings per line**: `Layout.BuildingsPerRow` (const 4) becomes a function of the number of drawn houses H, `max(4, smallest N with 3N + 2 > 2H + 1)`. `BuildingTile`, `AlienSiteTile` (tx 3N + 3, was the constant `AlienSiteFirstX` 15) and `FarmDepth` (rows = ceil(buildings / N), so 008 FR-018 still ends the farm at the last line) take N from the view. 005, 012 and 014 read buildings through `BuildingTile` and need no rule of their own. The farm's width does not change here (008, later).

**Views**: a view number 0 to 7, default 0, is a parameter of the scene build (beside the size; the scene stays a pure function, FR-014). Before `Layout.Project`, ground points are turned by view x 45 degrees about a pivot, the ground point at the center of the map area (guess, open); turning from tx toward ty is clockwise on screen. View 0 MUST take today's integer path, byte for byte; other views round to whole pixels. Heights stay vertical. All spots are computed from ground points (`MapPlaces.HouseSpot` and `HouseInside` today offset from a tile's top corner, which is not the top after a turn). A wall is a front wall when its outward normal points down the screen; a wall seen edge on has no width. Draw order uses the turned ground coordinates and must hold for large footprints (farm, alien sites) at every view. Hit testing reads the drawn polygons, so it follows; `BoardBounds`, `Camera.Limit` and `ZoomAt` use the turned scene.

**Buttons**: two screen-anchored squares in the menu button's style (same 68 px size, hover state, tooltip "Rotate left" and "Rotate right"), side by side at the right end above the ticker strip, drawn only when `SceneOptions` asks (as the menu button), so `--render` images are unchanged. `--render` gets `--rotate <0-7>` as the test seam. The view is not remembered between launches (guess, open).

**Press handling (FR-033, FR-034)**: `MapWindow` reads `Mouse.GetState` once per update, so a press and release between two reads is invisible; that is a known cause for a lost fast click. The cause of the drag that needs a pause is NOT established by reading the code (`BeginDrag` then `DragTo` looks correct): T091 reproduces and diagnoses it first. Likely remedy for both: collect button presses, releases and their positions from input events and feed `MapSession` and the clicks from that queue (adjust after T091). 016's fast click on the menu button (016 FR-034) uses the same path.

**T091 (2026-12-18), from the code; not reproduced in the window**: the window polled `Mouse.GetState` once per update, so (1) a press and release between two polls was never seen, and (2) a drag began at the pointer's position at the next poll, not at the press, so the movement in between did not pan. MonoGame also fills the button state only while the window has mouse focus. Whether (2) is all of the developer's "needs a pause" is unproven. Built: `SdlPointerEvents` (an SDL event watch) feeds `InputQueue`, and `PointerInput` plays the drag and the left clicks from the events' own positions; this also covers 016 FR-034 for the menu button. The wheel and the keys are still polled.

**Sample sheet, goldens**: view 0 images are unchanged except where a fixture has more than 6 houses. New candidates only.

**Open**: (1) sprites (012 US5) are drawn for one view; suggested: shapes at views 1 to 7. (2) pivot: suggested as above. (3) remember the view per project: suggested no.

**Constitution check**: pass (Red-Green, headless scene library, no new package or asset).

## Amendment 2026-12-18: progress bars on hover only (FR-028)

`BuildingDrawing.ProgressBar` writes the bar and percent into the object's hover parts (`Scene.Labels`) at every progress value; today only a full bar goes there. Nothing else moves: `WithHover` already adds those parts, and floors, outline and STALE are unchanged. Red first: scene tests for no bar at rest at 0, 50, 99 and 100 percent, and bar plus percent under hover. Scene pins change; approved goldens with a bar at rest are re-rendered as candidates for the developer, never overwritten unseen. The sample sheet shows the bar on its hovered building.
