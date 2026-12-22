# Aliens

How the aliens look: the bugs that Floyd hunts (feature 009). The detail board was approved by the developer on 2026-12-16.

![Alien attack site detail board: the site, three open aliens, twelve shapes with the label 20, the five states, Floyd at rest and going home, a grayscale strip, the label wording and several Floyds with one site each](../mockups/2026-12-16/aliens.png)

## The site

- Each Floyd has his own alien attack site. One Floyd is one worktree path; all Floyds share one house and the name Floyd, as several Hodors do.
- A site is a dark crater on a 4 by 4 tile ground with a dashed orange edge. The first site stands at tile (15, 8) in Watney coordinates ([map.md](map.md)), down and right of the buildings and level with their first row (ty 6 before 2026-12-16). Site k stands at tile (15, 8 + 5k), each next site down and left of the one before.
- Sites are ordered by worktree path, the order the agents' presence rows use.
- At most 6 sites are drawn. When there are more, the sixth shows a chip such as "+2 more sites (7 aliens)": the hidden sites and their open and wounded aliens.
- A site is drawn while it has an open or wounded alien or its Floyd is out. With no open or wounded alien and Floyd home it goes away at once (developer, 2026-12-22), and the later sites move up one place. Dead and closed aliens stay in the colony data but keep no site listed.
- With no site at all, nothing of the aliens is drawn.

## The shapes and the label

- A site shows at most 12 alien shapes, in four columns and three rows, left to right and back to front: open first, then wounded, dead and closed, the newest first inside each.
- The label above the site is the bare number of open and wounded aliens, exact even above the 12-shape cap. Dead and closed aliens are not counted. The label shows while any shape is drawn, so a site at rest reads 0.
- A dead alien's body leaves the site when its own fix commit is on main; the other aliens, open, wounded, stale, closed and dead ones whose fix is not on main, stay. A site left with nothing to show and its Floyd home goes away.

## The states

Shape and posture tell the state; color only helps. In a grayscale image the four states still differ.

| State | Drawing |
|---|---|
| Open | upright and filled, eyes and antennae |
| Wounded | tilted, with a red disc and a white cross |
| Dead | lying flat, xx eyes and a tick |
| Closed (lost) | a dashed outline only |
| Stale | hatched over the shape, while the game's test run cannot be read |

## Floyd

- Floyd stands in front of his aliens at his own site, found by his worktree. While he is at the site, red lines show his hits on each open and wounded alien.
- With nothing open or wounded he rests at the site, then walks home on the line from the site to the shared Floyd house.
- Hovering an alien shows its worktree and branch, such as "C:/repo · main".
