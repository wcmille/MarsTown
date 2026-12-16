# Contract: MarsTown.Visuals public surface

An in-process library contract (no CLI or network).

```text
BuildingView  BuildingViewFactory.Create(BuildingInput input)
DisplayList   BuildingPainter.Paint(BuildingView view, ISpriteSet sprites, Point origin)
IReadOnlyList<BuildingInput> ColonyJsonReader.ReadBuildings(string colonyJson)   // reads 003's names: tasks_done + tasks_remaining = total, placeholder_height, hyphenated stage, AgentInside from agents[].place == "construction-site:<id>"; features[].id is the join key. Feature 004 draws the building placeholder; this feature's BuildingPainter plugs into MarsTown.Scene as the richer drawing
interface ISpriteSet { SpriteRef? TryGet(SpriteKey key); }
```

Guarantees:
- Pure and deterministic: same arguments, same result; no clock, no files read (except `FolderSpriteSet` checking file existence), no model writes.
- Never throws for a missing sprite: falls back to shapes.
- `DisplayList` primitives are the only thing a renderer needs; a renderer that cannot draw a `SpriteOp` may ask the painter for the shape version by passing the empty sprite set.

Expected from feature 004 (assumption A2): a function that draws a `DisplayList` to the screen and one that renders it to PNG bytes for golden tests; the scene calls `BuildingPainter` for each feature building. Expected from 003: the colony JSON fields named in `data-model.md` (`BuildingInput`).
