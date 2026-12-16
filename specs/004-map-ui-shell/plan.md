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

**Constraints**: Read-only map (FR-015). Same colony JSON gives the same primitives and the same PNG (FR-014). State never by color alone (FR-016). No asset files (FR-013). No network, no Claude session.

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
