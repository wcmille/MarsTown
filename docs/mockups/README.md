# Mockups
 numbers: each board uses the tile numbers of its date; new work uses Watney coordinates (his data core is tile (0, 0), [style-guide/map.md](../style-guide/map.md)), as the 014 workplaces board already does.

Approved by the developer on 2026-12-16 ("Mockups look good. Keep rolling."): the four boards in `2026-12-16/` (`Main.dc.html` whole colony, `Stages.dc.html` building stages and height, `Agents.dc.html` agent states, `Desk.dc.html` colony center desk). Published as a private artifact (slug `673f657b-2c6e-4fde-9dde-768cda8f1fea`).

Approval covers the concept and layout, not golden images; each golden image still needs the developer's approval.

Decisions recorded with the approval:
- Building height: 4 px per task, capped at 30 floors; the label shows the true count; the solid part is 30 x done/total once a building has more than 30 tasks (otherwise one floor per done task).
- A Draft spec that already has a plan is drawn as a hologram without stakes (spec 012 as written).

Detail board for the alien attack site (spec 009, T027): `2026-12-16/Aliens.dc.html`, image `2026-12-16/aliens.png`. Approved by the developer on 2026-12-16 ("Approve the mockup"), including the site tile (15, 0) with a 5-tile step ((15, 6) in Watney coordinates); the guesses on the board (cap of 6 sites with a "+N more sites" chip, retire rule, order by worktree path) stand as drawn. This covers the concept and layout, not golden images. Amended 2026-12-16 for several Floyds: panel 8 shows three sites, one per Floyd, down and left of the first, and panel 1 shows the extra tiles.

Detail board for the remaining workplaces (spec 014, T021): `2026-12-16/Workplaces.dc.html`, image `2026-12-16/workplaces.png`. Approved by the developer 2026-12-16 ("Mockup is good"), then AMENDED 2026-12-16 and APPROVED again by the developer 2026-12-16 ("Yes to workplaces") for the new office tiles only (everything else on the board stays as approved). Tiles are in Watney coordinates (his data core is (0, 0)): audit office (0, 2), review office (4, 2), each 2 by 2 (before: (8, -4) and (12, -4) in the old origin); panel 1b, the 1a captions, the legend and the guesses are updated. The tiles (4, 2) to (5, 3), kept free for the research facility (011), now lie under the review office. The code uses Watney coordinates, with the offices at (8, 2) and (12, 2) until T055 moves them. Amended 2026-12-16: Scrooge stands at a feature building as the main case and at the audit office as the fallback (panels 1b, 2a, 2c, 3); Wrights stand on any farm tile on the plots, with no apron squares, cap or chip (panel 5). It also asks D1, D2, D3, D12, D13, D15 and D16, and its amber G marks are guesses.
