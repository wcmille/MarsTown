# Agents

How the named agents look, where they stand and how they move. To be filled in by later features.


## Approved mockup (2026-12-16)

Concept mockup the developer approved on 2026-12-16, with sample data.

![Agents asleep, walking home, working and waiting for a decision, with two timelines and the animation table](../mockups/2026-12-16/agents.png)

States shown: asleep (closed house; superseded 2026-12-16 by the section below), walking (10 seconds home), working (cutaway at the place of work) and waiting for a decision (a question bubble and a beacon at the desk). A report expires after 30 minutes, then the agent walks home and sleeps. Picard is always at the colony center.

## Sleeping inside the house (amendment, approved 2026-12-16)

Developer decisions of 2026-12-16: agents sleep inside their houses instead of on the ground in front of them, and the roof is cut away if someone is in it, as for every other building. Detail board with sample data, approved by the developer 2026-12-16 ("These look like we discussed. I approve."); its panel 2, several agents in one house, is superseded by "There's only ever one agent in a sleeping.":

![One sleeper with the roof cut away, an empty house, several agents in one house, walking home and arriving, Picard, hover text, unreadable and stale houses, grayscale check](../mockups/2026-12-16/sleeping.png)

- An agent with no live report lies on the floor inside its house. The house loses its four roof triangles and shows the open roof line of a building cutaway (dashed amber) over a dark floor (the house color at 38 percent). A house with nobody inside keeps its roof. Nothing lies in front of a house.
- The tag `zZZ` (white text, a state tag like `>>` and `?`) sits above the opening. A house shows one sleeper, never several: when several worktrees of one agent are asleep, the figure is the first in worktree-path order.
- A walking figure is always outside, on the way to the tile in front of the door. The cutaway appears in the refresh where the walk ends and the roof returns in the refresh where the agent reports again and walks out. There is no door animation.
- Only the sleeping state is inside. An agent awake at its house (its place is not on the map yet) stands in front with the roof on. Picard is never inside: his house stays closed.
- Names show only on hover: a house with a sleeper reads `Hodor · asleep`, the sleeper reads `Hodor · fix-parser · C:/work/a`, an empty house reads `Hodor` (the hover-only rule of the map style guide). The `zZZ` tag always shows.
- An unreadable house keeps its dashed look and never opens; a stale colony's hatch and STALE tag lie over the open roof, the sleeper over them.

The guesses on the board (G1 to G9, except G4 and G5 for several sleepers) are approved; D2 yes, SUPERSEDED 2026-12-16 ("if at least one Hodor is awake, no Hodors should be sleeping.": while a sibling works no worktree has a sleeping row; all home gives the one sleeper), D3 leave (agents with no presence rows stay as drawn today); spec 005 US7 carries them.

## Scrooge, Xavier and the Wrights at work (spec 014, approved 2026-12-16)

Board: [workplaces.png](../mockups/2026-12-16/workplaces.png). The same states as the other agents (working, walking home, asleep in the house).

- Scrooge works at the building of the feature his report names and stands at that building's spot, like Hodor; several Scrooge rows (one per worktree) each stand at their own feature, labeled by branch. When no feature is named, or it has no building, he stands in the audit office at (4, 2). Two agents at one place both draw.
- Xavier stands in the middle of the review office at (8, 2).
- The Wrights stand on farm tiles, one per figure, in the fixed order of [map.md](map.md) (from the near corner, tx -3, ty 4), wrapping after the last tile. Hover reads "Wright · branch · worktree".
- A place with an agent inside has its roof cut away; the roof returns when the agent walks home. No findings tag is drawn: what waits on the developer is a beacon on the map ([beacons.md](beacons.md)).

## Walking and spots (amendment 2026-12-18; not yet accepted by the developer)

- A walking figure moves with the clock at every draw and steps through a cycle of 4 frames, 8 a second: the plain figure, a step on the left foot with the body raised 1 pixel, both feet down, a step on the right foot. The footprints and the `>>` tag stay.
- Outside the houses no two agents at a place, or in front of one house, stand on the same point. They form a grid around the place's middle, ordered by worktree path (a row with no path first), then agent name; a lone agent stands in the middle as before. The spots are on the ground, so they turn with the view.
- A walk starts and ends on the agent's spot. A walking agent does not move the agents standing at either end.

## Anonymous agents (spec 017; mockup not yet approved by the developer)

Board: [Anonymous.html](../mockups/2026-12-22/Anonymous.html) ([picture](../mockups/2026-12-22/anonymous.png)). An anonymous agent is a helper with no definition file, such as a general-purpose or search subagent, reported by the hook or under no usable name.

- The body is the one bright red `#FF2A2A` (`Palette.Anonymous`), used by nothing else on the map. The helmet and visor are the usual ones. A white chevron (two short strokes, part `anonymous_mark`) sits on the chest in place of the initial letter.
- It has no house and never sleeps. It appears at the colony center when its run starts, walks to the building of the feature it names (inside, with the cutaway, like Hodor), or to the plot of the file it names at the farm, and walks back to the colony center and vanishes when it is done or its report expires. A file with no plot puts it on the farm's own spot.
- It walks, works and waits with the same tags, walk cycle and spots as a named agent; at a place it stands after the named agents. Several helpers stand on a grid around the place's middle.
- Its hover text is `Anonymous · name · branch at place`, the place being its kind (`colony center`, `building` or `farm`), with no name when it has none and no place while it walks, cut with `...` at 480 pixels. Nothing is written at rest.
- The text log says `Helper explore arrived at construction-site:017-anonymous-agents`; more than three arrivals in one refresh fold into one line, `5 helpers arrived`.
