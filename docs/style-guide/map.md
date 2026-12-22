# Map

How the colony map looks: the ground, the layout of places and the view. To be filled in by later features.


## Approved mockups (2026-12-16)

Concept mockups the developer approved on 2026-12-16. They show sample data, not real golden images; golden images are added here once approved.

### Whole colony

![The whole colony: buildings, houses, the farm, the alien site, the trash area and the colony center](../mockups/2026-12-16/colony.png)

Buildings stand on the isometric ground. Houses stand in a row, the farm and the alien site have their own ground, and the colony center sits in the middle with a floating beacon for decisions waiting. The ticker line at the bottom is Watney's.

### Growth directions (developer decision, 2026-12-16)

On the screen, the town grows downward and left, the farm grows upward and left and stands upward and left of the buildings, and alien combat is downward and right. The farm and the alien site never overlap the buildings' rows as they grow. Each further Floyd's alien site goes down and left of the first, at tile (15, 8 + 5k) ([aliens.md](aliens.md)).

The farm's depth along ty follows the buildings (developer request and decision 2026-12-16, spec 008 US5): its width stays 4 tiles (tx -6 to -3), its top tile stays (-6, 4), and its near (largest-ty) edge is at the ty where the last row of buildings ends. With R rows of buildings (N to a row, see [Turning the town](#turning-the-town-and-growing-lines-developer-decisions-2026-12-18)) it is max(4, 3 x R + 3) tiles deep (the first row starts at ty 8, so the last row ends at ty 3 x R + 7, minus the farm's top ty 4): 4 with no building, 6 for one row, 9 for two rows, 12 for three, 15 for four (before the 2026-12-16 move of the first row from ty 6 to ty 8 it was 3 x R + 1: 4, 7, 10, 13). It is never smaller than 4 by 4, has no cap, and never overlaps the buildings (tx 3 and up, ty 8 and down), the offices at (4, 2) and (8, 2), the colony center (0, 2), the house row (ty 0) or the alien sites. The treemap plots are laid out in the 4 by depth area; Wright's figures use the same fixed tile order, starting at the same tile (spec 014), so they do not move when the farm grows. This is built, as spec 008 tasks T038 to T047 (`Layout.FarmDepth`, `FarmPoint`, the farm object's footprint, the farm golden candidates, each needing the developer's approval); the mockup was waived by the developer. Wright stands on any farm tile, on the plots ([agents.md](agents.md) once approved, spec 014). Since 2026-12-21 (spec 008 FR-022, FR-023, tasks T049 and T050) the farm also widens toward -tx with the building lines: with N buildings in a line it is 4 + 3 x (N - 4) tiles wide (4, 7, 13 for N = 4, 5, 7), its near edge stays at tx -2 and its top tile is (-2 - width, 4); the treemap is laid out in the width by depth area, and the Wrights use the 4 near columns first, in the order below, then the added columns, wrapping after width x depth tiles. Nothing stands at negative tx from ty 4 on, so the wider farm overlaps nothing.

Buildings keep their current layout. Watney's data core stands in the row of agent houses, in the first spot; the houses follow it.

### Watney coordinates (developer decision, 2026-12-16)
 are numbered from Watney's data core: it is tile (0, 0). Positive tx is down and right on the screen, positive ty is down and left. The house row is ty 0 (houses at (2, 0), (4, 0) and on), the buildings start at (3, 8) (since 2026-12-16, see below; it was (3, 6)), the farm's top tile is (-6, 4), alien site k is at (15, 8 + 5k), the colony center is at (0, 2), and the offices are at (4, 2) and (8, 2). When the coordinates were introduced only the numbers changed from the earlier ones (ty was 6 less); nothing moved on the screen. Mockup boards dated before a decision use the numbers of their day: `hover.png` (colony center (-2, 0)), `workplaces.png` (offices (0, 2) and (4, 2)), `aliens.png` and the other boards keep their old tiles until a new board is drawn; the tiles in this guide and in `Layout` rule.

### Colony center and the beacon panel (spec 006 Phase 12, built)

The desk screen (the room with the desk and its wall screens) and the D key are retired. Waiting items are beacons on the map ([beacons.md](beacons.md)): a diamond for Draft specs, a circle for a question and a hexagon for a merge decision float over Watney's data core in a row to its right; Scrooge's triangle floats over the audit office at (4, 2) and Xavier's pentagon over the review office at (8, 2). Clicking a beacon, or pressing B (next) or Shift+B (previous) to focus one and Enter to open it, opens the beacon panel: an overlay of at most 760 by 560 px, centered in the window over the dimmed map, with the list of that kind. Escape closes it. The panel is sized from the window; there is no fixed 1280 by 720 layout any more. While it is open the map ignores drags, the wheel and hover. The [desk mockup](../mockups/2026-12-16/desk.png) stays only as the record of the approved list and confirmation look.

### Offices and the Wrights at the farm (spec 014, approved 2026-12-16)

Board: [workplaces.png](../mockups/2026-12-16/workplaces.png) (its tiles are older than the built ones; the tiles here rule).

- The audit office (Scrooge) is a box at tile (4, 2) and the review office (Xavier) a hexagonal prism at (8, 2), each 2 by 2 tiles and 36 px high, in the agent's color, with windows and a label (AUDIT OFFICE, REVIEW OFFICE; shown on hover only). An office is drawn only when a known agent lists its type. With an agent working inside, the roof is cut away (dashed amber) and the windows are lit; empty, the roof is closed and the windows are dark.
- The hover text of an office names its agent ("Audit office · Scrooge, when no feature building"). A building's hover text adds " · Scrooge auditing" while he works there. No findings tag is drawn on a building or an office: the open findings are beacons ([beacons.md](beacons.md)).
- Scrooge stands at the building of the feature he audits, like Hodor. The audit office is only his fallback, when his report names no feature or the feature has no building. Xavier stands in the middle of the review office.
- The Wrights stand on farm tiles, one tile per figure, in a fixed order that does not change when the farm grows: from the near corner (tx -3, ty 4), ty ascending, then tx descending, wrapping after the last tile ([agents.md](agents.md)).
- Shapes are never the only cue: each office has its text label, and the scene is checked in grayscale.

## Labels appear on hover only (developer decision, 2026-12-16)

Rule for every map object, today's and every future one: **a name label (the white text on a dark box) is drawn only while the mouse is over that object.** At rest the map shows no label boxes at all. This covers buildings, houses, Watney's data core, the farm (its white title), the offices, agent figures and anything a later feature adds. The hover mockup is [hover.png](../mockups/2026-12-16/hover.png) (approved by the developer 2026-12-16, with its decisions D1 to D6 as recommended; the placement below follows it).

- One label at a time: the topmost object under the mouse (the one drawn last). The label is drawn above everything else. A label is never a hover target.
- The label stands above the object where it stood before, and shows the full name (never shortened on hover) with the facts it showed, such as the task count.
- A progress bar and its percent are shown on hover only, at every value (developer decision, 2026-12-18): they are drawn only while the mouse is over their object, like the label. At rest the solid and outline floors show progress. This holds for every object with a progress bar.
- Text that shows state, not a name, stays visible: STALE, the alien count, state tags, the ticker and the banner (they carry state, FR-016).
- The tooltip near the mouse stays only for detail beyond the name (an alien's worktree and branch, a Wright's worktree, an office's findings); it never repeats the label. An object with no name (an alien, a plot) shows only that tooltip.
- No label while the view is being panned, over the ticker, outside the window or while the beacon panel is open.
- An agent figure's label is its name and state ("Hodor · working"); a figure with several rows uses its row's label (G3).
- Every drawing of a new map-object kind MUST register its label as a hover label. The scene tests fail when a kind draws a label at rest, and the sample sheet shows each kind at rest and hovered ([sample sheet](../mockups/2026-12-16/hover.png), panel 10).

## Camera (developer decision, 2026-12-16)

- Press the middle mouse button and drag to pan; the map follows the mouse. The arrow keys still pan.
- You cannot pan so far that the board is no longer visible: at least 96 px of the bounding box of the board's drawn ground stays inside the map area on each axis (D4, approved 2026-12-16).
- The wheel zooms about the mouse: the point on the map under the mouse stays where it is. If the mouse is not over the board, the zoom is about the center of the map area. Zoom stays between 0.5 and 2.

## Window (developer decisions, 2026-12-16)

- The window can be resized and maximized at any size and aspect ratio down to 640 by 480; F11 toggles full screen and back to the windowed size. It opens at 1280 by 720.
- A bigger window shows more of the map at the same scale, never stretched or letterboxed; on a resize the point of the map at the center of the map area stays at the center. The ticker strip stays at the bottom across the whole width; a ticker line too long for the window ends in "..." and never wraps. The banner stays centered.
- The beacon panel is centered in the window, at most 760 by 560 px; the desk screen and its fixed 1280 by 720 layout are retired.

## Colony center on the map (developer, 2026-12-16)

The colony center is on the map from the start, next to Watney's data core: tile (0, 2), 2 by 2, in Watney coordinates (developer decision 2026-12-16, "Colony center should be at 0,2"; [hover.png](../mockups/2026-12-16/hover.png), panel 9, was drawn at (-2, 0) and shows the kind, not the tile), with Picard inside and the roof cut away. The large central pad of the concept image is not the layout. Beacons float on the map and the desk screen is retired (see above).

## First building row, colony center and offices moved (developer decisions, 2026-12-16)

- The feature buildings move +2 in ty ("to allow more whitespace between those buildings and the Office Buildings"): the first row is at ty 8, so four tiles of ground (ty 4 to 7) lie between the offices (ty 2 to 3) and the first row; before it was two. Tx and the pitch of 3 are unchanged: row k is at ty 8 + 3k, the columns at tx 3, 6, 9 and 12.
- The first alien site stays level with the first building row: (15, 8), then (15, 8 + 5k).
- The colony center (2 by 2) is at (0, 2), just below Watney's data core (tiles (0, 2) and (1, 3); the tile (0, 1) between them stays empty). The offices move in the tx direction: the audit office at (4, 2) and the review office at (8, 2), each 2 by 2, with a 2-tile gap (tx 2 and 3) between the colony center and the audit office and the same gap between the two offices. The house row (ty 0) is two tiles above them; the beacons float over the offices and the data core as before ([beacons.md](beacons.md)).
- Clear of: the farm (tx -6 to -3, from ty 4), the buildings (from tx 3, ty 8), the alien sites (tx 15 and up) and the data core (0, 0). Tracked as spec 004 tasks T081 and T082, the one change to the `Layout` constants; the images that change are listed there.

## Turning the town and growing lines (developer decisions, 2026-12-18)

- A line of feature buildings along tx holds N buildings, N = max(4, the smallest N with 3N + 2 > 2H + 1) for H agent houses: 4 up to 6 houses, then 5 for 7, 6 for 8, 7 for 10. Where this guide says four to a row, or columns at tx 3, 6, 9 and 12, read N and tx 3 + 3c. The first alien site stands at tx 3N + 3 (15 with N = 4), ty and pitch unchanged.
- There are 8 views, 45 degrees apart; the game starts in the first, today's. The town turns about the ground under the middle of the default map area. Walls toward the viewer are the ones cut away; nearer footprints are drawn over farther ones.
- Figures, text, labels, bars, tags and bubbles stay upright. The ticker, banner and buttons do not move.
- Views 1 to 7 draw the built-in shapes, never sprites.
- Two rotate buttons stand at the lower right of the map, 16 px from the right edge and 16 px above the ticker, never moved by pan, zoom or resize: 68 px squares in the menu button's style, each a curved arrow mirrored from the other. On hover: an inner accent border, a heavier arrow and the tooltip "Rotate left" or "Rotate right". One click is one step of 45 degrees; rotate right turns the town clockwise. They do nothing under a dialog or the beacon panel. Rendered pictures do not have them.
- The number on a roof ([buildings.md](buildings.md)) is an exception to the rule that labels show on hover only.

