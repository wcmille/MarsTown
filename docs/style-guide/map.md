# Map

How the colony map looks: the ground, the layout of places and the view. To be filled in by later features.


## Approved mockups (2026-12-16)

Concept mockups the developer approved on 2026-12-16. They show sample data, not real golden images; golden images are added here once approved.

### Whole colony

![The whole colony: buildings, houses, the farm, the alien site, the trash area and the colony center](../mockups/2026-12-16/colony.png)

Buildings stand on the isometric ground. Houses stand in a row, the farm and the alien site have their own ground, and the colony center sits in the middle with a floating beacon for decisions waiting. The ticker line at the bottom is Watney's.

### Growth directions (developer decision, 2026-12-16)

On the screen, the town grows downward and left, the farm stands upward and left of the buildings and grows downward and left with their rows, and alien combat is downward and right. The farm and the alien site never overlap the buildings' rows as they grow. Each further Floyd's alien site goes down and left of the first, at tile (15, 6 + 5k) ([aliens.md](aliens.md)).

The farm's depth along ty follows the buildings (developer request and decision 2026-12-16, spec 008 US5): its width stays 4 tiles (tx -6 to -3), its top tile stays (-6, 4), and its near (largest-ty) edge is at the ty where the last row of buildings ends. With R rows of buildings (four to a row) it is max(4, 3 x R + 1) tiles deep: 4 for one row (the 4 by 4 farm), 7 for two rows, 10 for three, 13 for four. It is never smaller than 4 by 4, has no cap, and never overlaps the buildings (tx 3 and up), the offices at (0, 2) and (4, 2), the colony center (-2, 0), the house row (ty 0) or the alien sites. The treemap plots are laid out in the 4 by depth area; Wright's figures use the same fixed tile order, starting at the same tile (spec 014), so they do not move when the farm grows. This is built (spec 008 T038 to T047, `Layout.FarmDepth`, which derives the depth from the first building row's ty, the pitch and the building size); the mockup was waived by the developer and the golden candidates of the deeper farm await approval in `tests/MarsTown.Game.Tests/Golden/candidates/` (`farm-five-buildings`, `farm-nine-buildings`, `farm-deep-*`). A stale farm is hatched over its whole footprint with STALE at its top corner; an empty one is one gray fallow slab with "no data" at its top corner. Wright stands on any farm tile, on the plots ([agents.md](agents.md) once approved, spec 014).

Buildings keep their current layout. Watney's data core stands in the row of agent houses, in the first spot; the houses follow it.

### Watney coordinates (developer decision, 2026-12-16)
 are numbered from Watney's data core: it is tile (0, 0). Positive tx is down and right on the screen, positive ty is down and left. The house row is ty 0 (houses at (2, 0), (4, 0) and on), the buildings start at (3, 6), the farm's top tile is (-6, 4), alien site k is at (15, 6 + 5k), and the offices are at (8, 2) and (12, 2). Only the numbers changed from the earlier ones (ty was 6 less); nothing moved on the screen. Mockup boards dated before this decision use the old numbers.

### Colony center desk

![The colony center cut away, with Picard at the desk, three wall screens and three beacons](../mockups/2026-12-16/desk.png)

The roof is cut away so Picard shows at the desk. Each kind of decision has its own beacon shape: a diamond for Draft specs, a circle for a question and a hexagon for a merge decision.

## Labels appear on hover only (developer decision, 2026-12-16)

Rule for every map object, today's and every future one: **a name label (the white text on a dark box) is drawn only while the mouse is over that object.** At rest the map shows no label boxes at all. This covers buildings, houses, Watney's data core, the farm (its white title), the offices, agent figures and anything a later feature adds. The hover mockup is [hover.png](../mockups/2026-12-16/hover.png) (awaiting the developer's approval; the placement below follows it).

- One label at a time: the topmost object under the mouse (the one drawn last). The label is drawn above everything else. A label is never a hover target.
- The label stands above the object where it stood before, and shows the full name (never shortened on hover) with the facts it showed, such as the task count.
- Text that shows state, not a name, stays visible: progress bar and percent, STALE, the alien count, state tags, the ticker and the banner (they carry state, FR-016).
- The tooltip near the mouse stays only for detail beyond the name (an alien's worktree and branch, a Wright's worktree, an office's findings); it never repeats the label. An object with no name (an alien, a plot) shows only that tooltip.
- No label while the view is being panned, over the ticker, outside the window or while the colony center desk is open.
- Every drawing of a new map-object kind MUST register its label as a hover label. The scene tests fail when a kind draws a label at rest, and the sample sheet shows each kind at rest and hovered ([sample sheet](../mockups/2026-12-16/hover.png), panel 10).

## Camera (developer decision, 2026-12-16)

- Press the middle mouse button and drag to pan; the map follows the mouse. The arrow keys still pan.
- You cannot pan so far that the board is no longer visible: at least 96 px of the board's drawn ground stays inside the map area (guess, awaiting the developer).
- The wheel zooms about the mouse: the point on the map under the mouse stays where it is. If the mouse is not over the board, the zoom is about the center of the map area. Zoom stays between 0.5 and 2.

## Colony center on the map (developer, 2026-12-16; tile awaiting approval)

The colony center is on the map from the start, next to Watney's data core: proposed tile (-2, 0), 2 by 2, in Watney coordinates ([hover.png](../mockups/2026-12-16/hover.png), panel 9), with Picard inside and the roof cut away. The large central pad of the concept image is not the layout. Beacons on the map and the desk screen are undecided.
