# Implementation Plan: Building Visuals

**Branch**: not applicable (spec directory `specs/012-building-visuals`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/012-building-visuals/spec.md`

## Summary

A building is drawn by a pure function: colony data for one feature (and whether an agent is inside) goes in; a `BuildingView` (stage, floors, stakes, flag, roof state, label) comes out; a painter turns the view into a display list of simple primitives (polygons, lines, text) or, where a sprite exists, sprite references. The display list is engine-neutral, so nearly every acceptance scenario is tested by counting and comparing primitives, with no pixels. A thin layer of golden-image tests (SC-006) renders the display list through the image renderer that feature 004 provides. Nothing here derives the stage, the progress or the status: those come from the colony model (003) and are only drawn (FR-005, FR-007). Built Red-Green throughout.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`, as `Directory.Build.props`).

**Primary Dependencies**: none beyond the framework (`System.Text.Json` to read colony JSON). No MonoGame reference in the new library: MonoGame 3.8.6.1 stays in feature 004's UI project, which consumes the display list. See research R1.

**Storage**: N/A. Golden PNG files are test assets in the repository.

**Testing**: xUnit (cached packages as in `tests/MarsTown.Store.Tests`). Display-list tests are fast. Golden-image tests are tagged `Category=Golden` and run in the fast suite only if rendering is headless (research R2).

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: library plus its test project, consumed by feature 004's scene.

**Performance Goals**: none beyond a draw per frame at the cap of 30 floors: at most about 200 primitives per building. No timing test.

**Constraints**: shapes drawn by code, no asset files in the MVP (spec assumption); stage never told by color alone (FR-001, 004 FR-016); the visuals read the model and never write it (FR-005, FR-007, SC-007); American spelling.

**Scale/Scope**: about 14 buildings on the map, up to 30 floors each.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows each feature's stage, size and progress as the game's main picture | Pass |
| II. Windows desktop app in C# | C#/.NET 10 library; no other target | Pass |
| III. Red-Green TDD (non-negotiable) | Every task list entry puts the failing test, a run-and-see-red step, then the code (see "Red-Green order") | Pass |
| IV. Markdown is definitive | The look follows `docs/style-guide/` once it exists and wins over the mockup (spec assumption); a task includes a check of the style guide before the first golden is stored | Pass |

Post-design re-check: pass. One new source project and one test project; Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Every code task is preceded by its test task and a "run, see red for the right reason" step ("the type does not exist" is not a reason: a stub that compiles and returns a wrong value is added first so the test fails on an assertion).

1. **Setup**: projects, empty `BuildingView`, `DisplayList` and painter stubs.
2. **US2 height rules** (the numbers other stories draw on): floors, solid and wire counts, placeholder, cap, label with true count, floor lines.
3. **US1 stages and flag**: blueprint, hologram, annotated hologram, solid, roof flag, distinguishable without color.
4. **US3 stakes**: Planned and Draft, until the last task is done.
5. **US4 roof cutaway**.
6. **US5 sprite pipeline** and the shape fallback, colony unchanged.
7. **Colony JSON reader** (the adapter) and the redraw and deletion rules (FR-012).
8. **Golden images** through 004's renderer, then the integration into 004's scene.

## Project Structure

### Documentation (this feature)

```text
specs/012-building-visuals/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── visuals-api.md
└── tasks.md             # from /speckit-tasks
```

### Source Code (repository root)

```text
src/
└── MarsTown.Visuals/              # new: pure drawing logic, no UI engine
    ├── BuildingInput.cs           # what the colony supplies for one feature
    ├── BuildingView.cs            # derived picture facts (stage, floors, flags)
    ├── BuildingViewFactory.cs     # BuildingInput -> BuildingView (height rules)
    ├── DisplayList.cs             # primitives: Polygon, Line, Text, SpriteOp
    ├── BuildingPainter.cs         # BuildingView (+ sprites) -> DisplayList
    ├── Sprites/                   # SpriteKey, ISpriteSet, FolderSpriteSet
    └── ColonyJsonReader.cs        # colony JSON -> BuildingInput list
tests/
└── MarsTown.Visuals.Tests/
    ├── Views/                     # height, stage, stakes, flag, cutaway rules
    ├── Painting/                  # display-list assertions, no-color-only checks
    ├── Sprites/                   # sprite and fallback tests
    └── Golden/                    # approved PNGs and the golden test
```

**Structure Decision**: separate the rules (BuildingView) from the drawing (DisplayList) from the engine (feature 004's renderer). This keeps the tests fast and engine-free, and lets the sprite pipeline change the drawing without touching the model (SC-007).

## Assumptions (decided in planning; open items are proposals in research.md)

- **A1**: Feature 003's colony JSON gives, per feature: number, name, status (Draft or Planned), stage, tasks done, tasks total (or remaining), a placeholder flag and a progress fraction; and per agent its current place. The property names are now fixed by [003 colony-json.md](../003-colony-model/contracts/colony-json.md): `features[]` with `id`, `number` (int), `name`, `status`, `stage` (`blueprint`, `hologram`, `annotated-hologram`, `solid`, hyphenated), `tasks_done`, `tasks_remaining` (total = done + remaining), `placeholder_height` (the placeholder flag), `progress` (0 to 1); and `agents[].place`, a place id string where `construction-site:<feature id>` means the agent is inside that feature's building. Only `ColonyJsonReader.cs` depends on them.
- **A2**: Feature 004 supplies the scene builder and the image renderer; 012 plugs its painter into it. If 004 names differ from `contracts/visuals-api.md`, only the integration task changes.
- **A3**: The model's stage already means: spec only = blueprint, plan = hologram, tasks = annotated hologram, at least one task done = solid. The visuals map stage to drawing and do not re-derive it.
- **A4**: Underway is not drawn (spec QUESTION; recommendation accepted in the plan as a proposal, research P5).
- **A6**: The developer approved the mockups in `docs/mockups/2026-12-16/`; the mockup gate is cleared for those scenes. Golden images still need his approval.
- **A5**: Heights in floors; pixel size per floor is a constant in the painter, set by the style guide later.

## Complexity Tracking

Empty.
