# Research: Alien triage (018)

Facts from the code on main `49050a0`, and the decisions they lead to.

## R1. Where a bug is validated

`src/MarsTown.Store/Schema/DetailRules.cs` `BugFound()` (line 197): `count` is a whole number, `bugs` an array of objects of exactly `count`, each with `id` (text, 64), `description` (text, 500), `test` (text, 256, optional); `id` is unique within the report. The rules are SQL generated once and used both by the insert trigger in `schema.sql` and by `ReportValidator`. `Whole(key, required, min)` checks an integer with a minimum only; there is no maximum helper, so the 1 to 3 range is a small new rule (`Rule` with the range).
**Decision:** add `priority` as an optional element rule, integer 1 to 3, version 2 only.

## R2. No template version, no schema bump

`ReportTemplate.Versions = [1, 2]`; `started`/`progress` have no detail rules and unknown keys are accepted; `bug_found` v2 rules do not forbid extra keys. `PRAGMA user_version` is 2 and a bump triggers `ColonyDatabase.Migrate` (rebuilds the events table), which is far heavier than this change deserves and would lock out older tools. The trigger SQL is pinned by `TriggerSqlTests.RecordedSha256`.
**Decision:** extend v2 in place, keep `user_version`, re-record the pin with the reason written. Old stores keep the old trigger; the validator catches every tool write.
**Alternative rejected:** template version 3 (a new version for one optional key) and a schema bump.

## R3. How an alien reaches the screen

`AlienProjector.BugFound` (line 112) makes one `Builder` per bug (id `<event id>-<index>`) or updates an alien that is already fighting for the bug's test; `Alien` (record in `Alien.cs`) has `Id, Worktree, Source, BugId, Description, Test, State, Previous, Stale, History, FixCommit`. `AlienColony.ToJson` writes the aliens; `AlienSiteLayout` makes `AlienShape(AlienId, State, Posture, Stale, Source, Worktree, Slot)` (at most 12, order state then newest); `ColonyReader.ReadAlienShape` (Scene) reads `id, state, posture, slot, stale, source, worktree, branch` into `AlienShapeView`.
**Decision:** carry `Priority` through `Alien`, `AlienShape` and `AlienShapeView`, with a default of unknown at every step so that old JSON and old test constructions still work.

## R4. How an alien is drawn

`AlienDrawing.cs`: constants `BodyHalfWidth = 9`, `BodyHeight = 18`, slot grid `SlotStepX = 36`, `SlotStepY = 24`, `SlotBackY = 26`, four columns; colors `AlienOpen 5ee06a`, `AlienWounded b6d84a`, `AlienDead 6e8f6a`, `AlienClosed e8eef6`, `AlienHit e84a4a`, crater `1c1010`. `Body()` draws by posture (upright, tilted, flat, outline). Floyd's lines go to `feet.Y - BodyHeight/2`.
**Decision:** scale about the feet with one factor per alien, in one class (`AlienLook`), so the grid and Floyd's spot stay as they are.

## R5. Size against the grid

Column step 36 against a high body width of 25.2: no horizontal overlap. Row step 24 against a high body height of 25.2: 1.2 px of contact with the body behind (more for antennae and the cross, which are marks).
**Decision:** keep the grid; test body contact at 2 px or less; put the choice to the developer (see plan, Risks).

## R6. Tests that must keep their meaning

- `AlienNotByColorAloneTests` (the four states differ in shape, not color) stays and gains the priority axis: size differs without color.
- `SceneOutputPinTests` and `Pins/scene-pins.txt` pin a hash of each object kind's draw list, `aliens/alien` among them: it fails when the drawing changes and is recorded again.
- `AlienGoldenTests` compare seven approved images; they change with the dark green (see plan, Candidates).
- `FolderAlienTests` (Game) run a whole folder through the store, the projector and the scene: the end-to-end test of the priority belongs there.
- Floyd's agent-name fix (2026-12-22) is a precondition for hook-reported hunts, not for this feature's logic.

## R7. The hover text

`AlienDrawing.Tooltip(view, objectId)` returns "worktree · branch" for `alien:<id>`; the shape view will carry the priority so the same method can append it.
