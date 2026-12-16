# Map

How the colony map looks: the ground, the layout of places and the view. To be filled in by later features.


## Approved mockups (2026-12-16)

Concept mockups the developer approved on 2026-12-16. They show sample data, not real golden images; golden images are added here once approved.

### Whole colony

![The whole colony: buildings, houses, the farm, the alien site, the trash area and the colony center](../mockups/2026-12-16/colony.png)

Buildings stand on the isometric ground. Houses stand in a row, the farm and the alien site have their own ground, and the colony center sits in the middle with a floating beacon for decisions waiting. The ticker line at the bottom is Watney's.

### Growth directions (developer decision, 2026-12-16)

On the screen, the town grows downward and left, the farm grows upward and left and stands upward and left of the buildings, and alien combat is downward and right. The farm and the alien site never overlap the buildings' rows as they grow. Each further Floyd's alien site goes down and left of the first, at tile (15, 6 + 5k) ([aliens.md](aliens.md)).

The farm may grow both up and left (toward smaller tx) and down and left (toward larger ty), developer decision 2026-12-16. It is always fine to make the farm square as far down and left as the buildings go, that is, up to the same ty extent as the building column; its near edge stays at tx -2, so it still never overlaps the buildings (tx 3 and up), the house row (ty 0) or the alien sites. Enlarging it is a change to feature 8 (`Layout.FarmTile`, `Layout.FarmSize`, `FarmPoint`, the farm object's footprint and depth, and the farm golden image, which then needs the developer's approval); nothing is enlarged yet. Wright stands on any farm tile, on the plots ([agents.md](agents.md) once approved, spec 014).

Buildings keep their current layout. Watney's data core stands in the row of agent houses, in the first spot; the houses follow it.

### Watney coordinates (developer decision, 2026-12-16)
 are numbered from Watney's data core: it is tile (0, 0). Positive tx is down and right on the screen, positive ty is down and left. The house row is ty 0 (houses at (2, 0), (4, 0) and on), the buildings start at (3, 6), the farm's top tile is (-6, 4), alien site k is at (15, 6 + 5k), and the offices are at (8, 2) and (12, 2). Only the numbers changed from the earlier ones (ty was 6 less); nothing moved on the screen. Mockup boards dated before this decision use the old numbers.

### Colony center desk

![The colony center cut away, with Picard at the desk, three wall screens and three beacons](../mockups/2026-12-16/desk.png)

The roof is cut away so Picard shows at the desk. Each kind of decision has its own beacon shape: a diamond for Draft specs, a circle for a question and a hexagon for a merge decision.
