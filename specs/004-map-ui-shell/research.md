# Research: Map, UI Shell and Watney's Data Core

Each item: decision, rationale, alternatives. Items marked PROPOSAL need the developer; the recommendation is what the tasks assume.

## R1. Headless golden-PNG rendering with MonoGame DesktopGL (verified first, T001)

**Decision**: Create a `Game` subclass with a hidden SDL window (`Window.IsBorderless`, `IsMouseVisible=false`; SDL hint to start hidden, or position off-screen if hidden windows cannot make a GL context), draw into a `RenderTarget2D` of fixed size, read it with `GetData`, write PNG with `Texture2D.SaveAsPng` or a small own writer. Run one frame via `Game.RunOneFrame()` or construct `GraphicsDevice` directly with `GraphicsAdapter`. T001 is a spike test that renders a known triangle twice and compares bytes.

**Rationale**: The spec says MonoGame can render without a window; it needs verifying on this machine before any other UI work.

**Result (T003, 2026-12-16)**: works. A `Game` subclass run with `RunOneFrame()` (never `Run()`) creates its SDL window hidden and keeps it hidden; the test reads `SDL_GetWindowFlags` and fails if the window was shown (checked by showing it on purpose). Drawing goes to a `RenderTarget2D` and `GetData` returns rows top first. One game per process at a time, so `OffscreenRenderer` serializes calls with a lock and disposes the game after each render. No software path or own rasterizer is needed; proposal P1 is not adopted. A 256 x 128 render takes about 0.5 s including game start.

**Alternatives / fallback (PROPOSAL P1)**: If DesktopGL cannot give a context without a visible window (for example on a machine with no GPU or in a service session), use the SDL software renderer path via the `SDL_VIDEODRIVER=dummy` and `LIBGL_ALWAYS_SOFTWARE`; if that also fails, render the primitive list with a small own software rasterizer in `MarsTown.Scene` for golden tests and keep MonoGame for the window only. Recommendation: try hidden window first; adopt the own rasterizer only if T001 fails; this needs no new package.

## R2. Test seam: a primitive list

**Decision**: `SceneBuilder` returns an ordered list of primitives (polygon with fill and outline style, line with dash style, text with position and size), each tagged with the map object kind and an id. Most acceptance scenarios assert on this list (floors, bar fill, stale mark present). Golden PNGs assert on the final pixels for a few scenes (SC-001).

**Rationale**: Fast, exact, no graphics device; meets FR-014 (same JSON, same list) cheaply.

**Alternatives**: Golden-only tests (slow, brittle, hard to say why one failed).

## R3. Text without assets (PROPOSAL P2)

**Decision**: A built-in 5x7 pixel font, glyph table in code, drawn as filled rectangles; scaled by an integer. Covers A-Z, a-z, 0-9 and the punctuation the templates use. Recommendation: accept.

**Rationale**: FR-013 forbids asset files; MonoGame SpriteFont needs the content pipeline (an `.spritefont` file and the MGCB tool, which is also an asset and a download). The final look from the style guide may later replace it (feature 001, 012).

**Alternatives**: Windows system fonts through System.Drawing (not portable across test machines, breaks identical PNGs); SpriteFont (asset files).

## R4. Colony input is a JSON contract

**Decision**: The scene reads the colony JSON text; see `contracts/colony-input.md`. Fields not listed are ignored; missing fields mean "not present" (FR-008). The contract is written from the 003 spec, because 003 is not yet planned. The game process links the 003 model library in a later task (T-end) and passes its JSON string to the scene.

**Rationale**: Keeps FR-001 (derived only from the model) testable now and keeps the scene free of 003 internals.

**Reconciled (2026-12-16)**: 003 is now planned and published its colony JSON as `specs/003-colony-model/contracts/colony-json.md`; `contracts/colony-input.md` was rewritten to match it (P3 is settled). Fixtures and tests that used the first-draft names (`kinds`, `no_tasks`, `readable`, `stale`, `stale_sections`, string `number`, `feature_construction_site`) must follow the new contract (task T039).

## R5. Ticker

**Decision**: Input is the 002 event list (`marstown query --history` rows: `agent`, `kind`, `feature`, `recorded_at`, `place_type`, `actor`, and `message` and `detail`; the narration text is `message`) plus 003's refusal events (`decision` rows with `detail.refused`). One template per kind, American spelling, for example `started`: "{who} started work on feature {feature}". A `narration` event from Watney replaces the template line for the event it references (FR-010); a narration with no referenced event is shown as its own line. Source is `commander`, `Watney` or the agent name (FR-011); a refusal event is shown as "Watney declined: {action}, asked by {who}".

**Rationale**: Straight from the DECIDED assumptions; no Claude session needed.

**Settled (2026-12-16)**: a narration points at the event it replaces with `detail.replaces_event_id` (an integer naming an earlier event), defined in the consolidated v2, [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md) 4.9; it is not a top-level field. Until 002's template v2 block is built, a narration is its own line, so this feature does not block.

## R6. Golden image comparison (PROPOSAL P5)

**Decision**: Compare PNG pixels exactly on the same machine; store goldens under `tests/MarsTown.Game.Tests/Golden/`. On mismatch write `<name>.actual.png` and `<name>.diff.png` beside the test output and fail. Approving means the developer copies actual over golden. Recommendation: exact compare first; if T001 shows GPU or driver variance, switch to a per-pixel channel tolerance of at most 2 and a limit of 0.1 percent of pixels, and record it here.

**Rationale**: SC-001 needs identical images for repeated rendering; cross-machine variance is a risk that T001 measures.

**Result (T003, 2026-12-16)**: exact byte comparison is stable on this machine: two renders in one process give identical PNGs, and three separate test processes gave the same SHA-256 of the PNG. No tolerance is adopted. Cross-machine variance is not measured (one machine).

## R7. Moved-to-plan items (checklist notes)

**Decision**: (a) A label shortened with an ellipsis shows its full name when the mouse hovers over the building or house (a tooltip drawn by the same primitives). (b) With many features the map scrolls with the arrow keys and zooms with the mouse wheel (a camera offset and a scale applied to the layout; clamp scale to 0.5 to 2). Both are shell behavior, tested through a `Camera` and `Hover` unit in the scene library; not golden-tested. These are small, last-phase, mockup-gated tasks.

**Rationale**: The spec moved them to the plan; this is the least that settles them.

**Alternatives**: Not doing them (leaves the checklist items open); a minimap (scope creep).

## R8. Stale data marks and unreadable houses

**Decision**: A stale section gets a diagonal hatch overlay and the word "STALE" in text; an unreadable agent file gives a house drawn with a dashed outline and "?" with the label "unreadable". Neither uses color alone (FR-016). A duplicate label is suffixed " (2)", " (3)" in colony order.

## R9. Game process and the real model

**Decision**: `marstown-game <folder>` opens the window; the folder is checked first (`FolderCheck`): no `specs/` gives a plain message window and no change (FR-009). The model is asked again on a timer (every 2 seconds) and on window focus; the scene is rebuilt from scratch each time (no private state). Linking 003 is the last phase.

**Alternative**: file watching (more moving parts; not needed).

## R10. Test command for the sample sheet

**Decision (DECIDED in spec)**: `marstown-game --render-sheet <out.png>` renders the sample sheet; `--render <colony.json> <out.png>` renders any colony JSON. No menu item.

## Amendment 2026-12-16 (R11 to R15)

**R11. Labels through one path (FR-020, FR-022).** Decision: all labels go through `Shapes.Label`, which stores them in `Scene.Labels`; no drawing file adds a `label_box` to the body list. A test builds each sample colony and every kind without hover and fails on any primitive of part `label` or `label_box`; a source scan test fails when a drawing file calls `Polygon("label_box"` or `Text("label"` directly (as `ReadOnlyTests` scans for git). Alternative: a flag on each primitive and the renderer filtering (the draw list would still hold labels; a test on the list would need the flag). Chosen: labels absent from the list is simplest to pin.

**R12. Hover target.** Decision: topmost body under the mouse in painter's order; the label is never a target; no delay or fade (G6). Alternative: hover on the label too (flicker when the label covers a neighbor).

**R13. Pan and clamp.** Decision: grab pan (offset follows the mouse delta); the limit keeps 96 px of the board's bounding box inside the map area on each axis (D4). The bounding box is simple and exact in tests; a diamond-intersection test is stricter and was not chosen. Alternative: clamp to the object bounds (rejected: the developer said "the board").

**R14. Zoom about the mouse.** Decision: offset' = mouse - ((world - center) x scale' + center) with the world point under the mouse before the zoom; rounding gives at most 1 px of drift; at the scale limits nothing changes. Over the board means over any `ground` polygon or object body; else the map-area center (the window above the ticker strip).

**R15. Colony center tile.** Decision: (0, 2), 2 by 2 (D5, moved there by the developer 2026-12-16: "Colony center should be at 0,2 and the offices should move in the tx direction"; it was (-2, 0)). Checked free against: data core (0, 0) and the house row (2k, 0) above it (ty 0), audit office (4, 2) and review office (8, 2) (moved 4 tx), buildings from (3, 8), farm (-6, 4) size 4, alien sites at x 15. (2, 2) and (3, 2) stay free between the center and the audit office. Watch in the candidates: the center's raised walls (tx 0 to 1) stand just below the data core and its label; check them in the render. colony.png (a concept, "not approved" in its own banner, approved as concept and layout in the README) shows a large pad in the middle; that does not fit the built layout. A drawable position in colony.png does not exist; hence a panel on the Hover board.

**R16. Resize (US11).** Decision: more map at the same scale, center kept (D7); screen-anchored parts follow the edges; the default size stays as the test and golden size; `--size` is the headless seam. Alternatives: scale the whole scene to fit (stretches or letterboxes: rejected by the developer's words "fit any aspect ratio or size"); keep the corner fixed on resize (the map seems to slide).
