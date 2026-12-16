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
