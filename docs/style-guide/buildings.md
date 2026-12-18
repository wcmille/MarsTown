# Buildings

How features look as buildings, from blueprint to finished building. To be filled in by later features.


## Approved mockup (2026-12-16)

Concept mockup the developer approved on 2026-12-16, with sample data. The top row shows the stages; the bottom row shows the height rule.

![Building stages from blueprint to done, and the height rule with its 30-floor cap](../mockups/2026-12-16/stages.png)

Rules shown:
- Draft is a dashed blueprint. Planned is a blueprint with survey stakes, kept until the last task is done.
- A plan is a low hologram: one outline floor, no lines. Tasks add a taller hologram: one outline floor per task, 4 px each, with a faint line at each boundary between floors and the task count in the label. There are no task tags: the mockup board shows tags T1 and T2 on the wall, and the developer removed them (2026-12-16, "Make an amendment to remove that micro-feature"). With a single task the body is the same as a plan's, and only the label's count differs.
- In progress draws solid floors for done tasks and an outline for the rest.
- Done has lit windows and a roof flag, with no stakes.
- Floor height is fixed at 4 px per task. Height caps at 30 floors, and the label shows the true task count. Above 30 tasks the solid part is 30 x done / total, rounded down, at least 1 once any task is done and at most 29 until every task is done.

## Lot and inset (developer decision 2026-12-16, spec 012 US6; images awaiting a candidate)

A feature's building does not go to the edge of its 2 by 2 tile area. Each feature has a **lot**, the whole 2 by 2 area drawn as a flat patch of slightly darker ground with a thin plain edge, and the building stands on it with a margin of bare ground all round.

- The margin is 1/4 tile on every side (default, one constant, easy to change): the building's foot is 1.5 by 1.5 tiles, 16 px in from the left and right corners of the lot and 8 px in from the top and bottom corners. Two buildings side by side or in two rows therefore have 1.5 tiles of ground between them.
- Everything of the building stands on that inset foot: floors, floor lines, roof, the open roof when an agent is inside, the flat blueprint, the hologram, windows, the roof flag. The height rule is unchanged (4 px per floor, 30-floor cap, placeholder heights).
- Survey stakes stand at the corners of the lot, not of the walls; the blueprint grid covers the inset blueprint.
- An agent inside stands in the middle of the lot as before. The label, progress bar and marks above the building stay where they were.
- Hover and click: the whole lot counts as the building, margin included, as well as its walls.
- Only feature buildings are inset. The houses, the colony center, the offices, Watney's data core, the farm and the alien sites are drawn as before.

## Feature number on the roof (developer decision 2026-12-18, spec 012 US7, FR-024 and FR-025; images awaiting a candidate)

Every feature building with built floors carries on its gray roof (never on a hologram outline above it) its spec's feature number, stenciled: a dark number (#171920) on a light painted panel (#E8E4D8, edge #6B6658), told apart by light and dark, not color. It shows at rest, without hover.

- Panel and number lie in the roof plane and turn with it at all 8 views, so at some views the number reads sideways or upside down.
- The panel stands the same 1/16 tile in from both roof edges it sits by (highest tx, highest ty).
- The panel and number fill only the roof quadrant with the highest tx and ty; the rest of the roof is plain. Each stroke of a digit is one rectangle with its sides along the roof's axes (a digit is 3 by 5 units of 1/16 tile, strokes 1 thick, digits 1 apart), with no stencil gaps at this size.
- No panel while the roof is cut away, with no built floor (blueprint, hologram), on a feature with no number, or on a roof drawn by a sprite.
- On a finished building the flag stands in the middle of the roof; in a view where the number is behind it, it stands in front of the number. With the roof open (an agent inside) it stands on the back top corner.

## Cutaway (developer decision 2026-12-16, spec 012 US4, FR-021 and FR-022; images awaiting candidates)

The developer: "I think there is a bug where the cutaway cuts away the back walls, not the front walls." He is right: the first cutaway only took off the roof and kept the two front walls (the faces nearest the viewer), which hid the agent, and never drew the back walls. The cutaway of a building that has a roof (annotated hologram or solid, finished or not) with an agent inside is now drawn as an isometric cutaway.

- The two FRONT walls (the left-front and right-front faces, on the +tx and +ty side) are not drawn. The two BACK walls (the far faces) are drawn from the ground to the building's height as seen from inside, in their own interior colors (updated 2026-12-16, the developer: "Interior walls should look different than exterior walls."; the first version said a 70 percent shade of the outer wall colors, which is replaced): a pale warm panel, #D8C4A0 on the left-back face and #C4B08C on the right-back face, with a dark brown baseboard (#5A4632, 4 px) along the floor and a cream trim line (#F3EAD6, 2 px) along the top, whatever the building's stage color; the outside keeps its stage colors. Solid floors are filled, tentative floors dashed and outline floors outline-only (cream edge), with the same floor kinds (solid filled, tentative dashed, outline outline-only), the same 4 px per floor and the faint floor lines on them.
- The floor inside is drawn as flat ground, and the dashed amber open-roof line stays as the cut edge, on top of the back walls. There is no roof.
- A finished building keeps its lit windows, now on the back walls, and its flag, now on the back top corner. The survey stakes (on the lot corners) are unchanged.
- The agent stands at the middle of the lot, on the floor, in front of the back walls, with nothing in front of it. It is still drawn after the building, so no wall covers it.
- The lot, the label, the progress bar, the stale mark and the tags are unchanged (the building's height is unchanged). Hover and click name the building over the lot, the floor and the back walls; the empty air where the front walls stood is not the building.
- Blueprint and hologram have no cutaway: an agent in one is drawn as before.
- The same rule holds for a house with a sleeper (the floor at ground level, no door because it was on a front wall), an occupied office (two back walls for the box, the three far faces for the hexagon) and the colony center, which already drew its plaza floor, two back walls and the dashed line; with someone inside its back walls take the same interior colors, baseboard and trim, and the rest does not change (with nobody inside it is drawn as before, roofed, so no interior color shows).
- Spec 004 FR-007 and FR-024 and spec 005 FR-003 and FR-018 call the cutaway a "placeholder" and describe an open roof line only; they are read as amended by this rule (spec 012 FR-021 and FR-022 is the definitive text).

Board: [Cutaway](../mockups/2026-12-16/cutaway.png) (concept, sample data, awaiting developer approval). The earlier boards `agents.png`, `sleeping.png` and `workplaces.png` still show the old open-roof look; they are history.
