# Buildings

How features look as buildings, from blueprint to finished building. To be filled in by later features.


## Approved mockup (2026-12-16)

Concept mockup the developer approved on 2026-12-16, with sample data. The top row shows the stages; the bottom row shows the height rule.

![Building stages from blueprint to done, and the height rule with its 30-floor cap](../mockups/2026-12-16/stages.png)

Rules shown:
- Draft is a dashed blueprint. Planned is a blueprint with survey stakes, kept until the last task is done.
- A plan is a low hologram; tasks add a hologram with one line per task.
- In progress draws solid floors for done tasks and an outline for the rest.
- Done has lit windows and a roof flag, with no stakes.
- Floor height is fixed at 4 px per task. Height caps at 30 floors, and the label shows the true task count. Above 30 tasks the solid part is 30 x done / total, rounded down, at least 1 once any task is done and at most 29 until every task is done.
