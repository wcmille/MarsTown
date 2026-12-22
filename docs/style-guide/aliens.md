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

## Triage

Floyd gives each bug a priority in his report (spec 018): high (1), medium (2) or low (3). A bug he has not triaged is unknown. The size tells the priority; the shape and posture still tell the state. Board: [2026-12-22/triage.png](../mockups/2026-12-22/triage.png) (awaiting the developer's approval).

| Priority | Size | Body color |
|---|---|---|
| High (1) | 1.4 times the normal size | the color of its state, as above |
| Medium (2) | the normal size | the color of its state |
| Low (3) | 0.7 times the normal size | the color of its state |
| Unknown | the normal size | dark green `#2A7F3A`, in every filled state (open, wounded, dead) |

- Dark green always means not triaged. It is set in one place in the code (`AlienLook`) and here; nothing else on the map uses it. The antennae of an open unknown alien are dark green too.
- Every part of an alien grows or shrinks about its feet: the body, eyes, antennae, the wound disc and cross, the flat body, the xx eyes and tick, and the stale hatch. The feet stay on the slot, so the grid and Floyd's spot do not move; his red hit lines end at the middle of the body at its size.
- The closed outline stays a dashed outline at every size, and the red disc, white cross, tick and hatch keep their colors.
- Twelve high aliens stand on the site ground at all 8 views. A big alien in front touches the feet of the one behind it by 1 px; its antennae and wound cross may reach into the row behind, as marks. Twelve high dead bodies side by side touch by 2.7 px, over the 2 px bound of the plan: the developer decides.
- Priority never changes the order of the shapes, the count label or which sites are drawn.

## Floyd

- Floyd stands in front of his aliens at his own site, found by his worktree. While he is at the site, red lines show his hits on each open and wounded alien.
- With nothing open or wounded he rests at the site, then walks home on the line from the site to the shared Floyd house.
- Hovering an alien shows its worktree, branch and priority in words, such as "C:/repo · main · High (1)", "Medium (2)", "Low (3)" or "Unknown". No priority text is drawn otherwise.
