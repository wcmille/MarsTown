# Research: Building Visuals

Items marked PROPOSAL need the developer; each has a recommendation. Everything else is decided here.

## R1 No MonoGame in the new library (decided)
- **Decision**: `MarsTown.Visuals` produces an engine-neutral display list; feature 004's UI project draws it with MonoGame (3.8.6.1, approved and cached).
- **Rationale**: Rules and drawing become testable without a window or GPU (constitution III, fast suite); the sprite pipeline is a swap inside the painter.
- **Alternatives**: Draw straight with `SpriteBatch` (tests need a GL context, slow and not deterministic).

## R2 PROPOSAL P1: how golden images are rendered
- **Question**: Spec 004 says MonoGame can render a frame to PNG without a window. A DesktopGL game needs a GL context, even hidden, so headless rendering may not be as simple as that.
- **Recommendation**: Use whatever image renderer feature 004 builds for its own golden tests (`DisplayList` -> PNG bytes), and compare PNG bytes exactly. If 004 renders through a hidden window, tag the golden tests `Category=Slow`. If 004 has no headless path, add a small deterministic CPU rasterizer for display lists (polygons, lines, a bitmap font, PNG written with the framework's `ZLibStream`; no package). This is a technology choice, so the developer decides when 004 is planned.
- **Alternatives**: Magick.NET (cached) to render and compare (heavy native dependency for simple polygons).
- **Effect on this plan**: structural display-list tests carry nearly all the acceptance scenarios; golden tests are one test per SC-006 item and move with the choice.

## R3 Display list primitives (decided)
- **Decision**: `Polygon(points, fill, outline)`, `Line(a, b, style)`, `Text(position, text)` and `SpriteOp(key, bounds)`. Fill kinds: none, solid, hatch, dots. Line styles: solid, dashed, dotted, faint.
- **Rationale**: Stage differs by fill and line pattern, not only color (FR-001). Tests assert counts and styles.

## R4 Stage drawings (decided)
- Blueprint: flat footprint on the ground, hatched, dashed outline, no height.
- Hologram: wireframe box at the placeholder height, dotted edges, no fill.
- Annotated hologram: wireframe box at task height, dashed edges, one faint line and one tick mark per floor.
- Solid: solid-filled floors (brick pattern) for done tasks, dashed wireframe floors above for the remaining ones, faint lines per floor.
- Colors are an extra layer taken from the style guide, never the only difference.

## R5 Height rules (decided)
- floors = min(total tasks, 30). solid = done when total <= 30 (one floor per done task); when total > 30 the solid part is 30 x done / total (the developer's rule with the approved mockups, 4 px per floor), taken as whole floors rounded down, at least 1 when done > 0 and at most 29 until done = total. wire = floors - solid. So 40 tasks and 12 done gives 9 solid and 21 wire; 40 tasks and 35 done gives 26 solid and 4 wire; 40 of 40 gives 30 solid and 0 wire; progress bar is the model's number (30% and 87.5%), never solid/floors.
- No tasks (or a tasks file with zero tasks): placeholder height of 1 floor for hologram, flat for blueprint, no floor lines.
- Label is `NNN name`, plus the true task count when the feature has tasks, for example `012 Building visuals - 40 tasks`. Shortening a long label is feature 004's edge case and is not repeated here.
- Floor lines: one per drawn floor, so 30 at most.

## R6 Roof flag and stakes (decided)
- Spec tension P6: FR-003 says a building has a low placeholder height before tasks exist, while US1 sc.1 says a spec-only feature is a flat blueprint overlay. Plan: the placeholder height applies from the hologram stage; the blueprint is flat. Recommendation: keep; the spec may say so in a later edit.
- Flag iff tasks total > 0 and done = total. Stakes iff status is Planned and not (tasks total > 0 and done = total). A Planned spec with no plan has stakes and the blueprint.
- Status is read as given; there is no validation (FR-007).

## R7 Cutaway (decided, with spec tension P4)
- `RoofState` is `Cutaway` iff an agent is inside the building and the building has a roof, meaning stage annotated hologram or solid. The agent is drawn inside in every stage.
- For blueprint and hologram there is no roof to cut (US4 sc.4); the agent is drawn without a cutaway.

## R8 PROPOSAL P4: spec wording conflict
- Spec SC-005 says a cutaway appears if and only if an agent is inside, but US4 scenario 4 says no cutaway at blueprint or hologram stages, and the edge case says an agent at progress 0 gives a cutaway over a wireframe (an annotated hologram). Recommendation: keep R7 and change SC-005 to "a cutaway appears on a building with a roof if and only if an agent is inside". Minor wording edit applied in the analyze remediation; the developer may revert it.

## R9 Sprite pipeline (decided; granularity moved to plan)
- **Decision**: a sprite replaces the shape of one part at one stage. Keys: `Blueprint`, `Hologram`, `AnnotatedHologram`, `SolidFloor`, `WireFloor`, `Roof`, `Cutaway`, `Flag`, `Stakes`. `ISpriteSet.TryGet(key)` returns a sprite reference or nothing; the painter emits a `SpriteOp` for the part if found, else the shapes. Floors repeat the floor sprite once per floor.
- **Rationale**: per part and per stage is the smallest unit that lets art replace one thing at a time, and the shape fallback is per part so a partial set works. Per building would force all-or-nothing sets.
- **Loading**: `FolderSpriteSet` maps `<key>.png` in a folder to a reference by file existence only. Decoding and drawing pixels belongs to the renderer (004), so the library stays free of an image package.
- **Alternatives**: One sprite sheet with atlas data (needs an atlas format: later).

## R10 Redraw and deletion (decided)
- The scene is a pure function of the colony, built each time the model updates (004 FR-001). Redraw on change is therefore: a new `BuildingInput` gives a new display list; tests check different inputs give different lists and a removed feature leaves no ops. `BuildingView` is a record, so equality shows change.

## R11 PROPOSAL P5: underway (spec QUESTION)
- Recommendation (as in the spec): draw only done and not done; solid when at least one task is done. Plan follows it; no underway state is built. Add one only if 003 adds a marker.

## R13 Mockup gate (decided by the developer)
- The developer approved the mockups in `docs/mockups/2026-12-16/`, so the mockup gate for the approved scenes is cleared. Golden images still need the developer's approval (R12).

## R12 PROPOSAL P2: first golden images
- The first golden images are stored only after the developer approves them against the approved mockup and, once it exists, the style guide (constitution IV, Picard note 4). Tasks stop at an approval step. Until then the golden tests are marked as waiting, not skipped silently.
