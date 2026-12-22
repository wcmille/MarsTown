# Farm

How the farm looks: the greenhouses that show code quality. To be filled in by later features.

## Size

The farm is as wide along tx as the building lines need and as deep along ty as the rows of feature buildings, never less than 4 by 4 (spec 008 US5, FR-022; the rules and their numbers are in [map.md](map.md), Growth directions). With N buildings in a line it is 4 + 3 x (N - 4) tiles wide: 4, 7 and 13 for 4, 5 and 7 buildings in a line. Its near edge stays at tx -2, so it widens up and left on the screen. The plots are a treemap laid out in the whole width by depth area, so they stay about square on the ground; a larger farm has larger plots, not more of them. A stale farm is hatched over its whole footprint with STALE at its top corner; an empty farm is one gray fallow slab.

## Plots

Each plot's state shows by its shape as well as its color, so a grayscale image still tells them apart (FR-004, FR-025):

- Healthy: green, dense rows of upright stems with leaves.
- Struggling: olive, the same stems, sparser.
- Broken: red, low weed triangles and a zigzag crack, no stems.
- Not measured: gray, hatched with parallel diagonal lines (horizontal on the screen at the default view), no stems or weeds.

## Text

The farm draws no white text at rest (FR-024). Each plot is a hover target of its own: with the mouse on a plot, that plot's name (and "not measured" for a plot with no coverage figure, as "Name · not measured") shows above the plot's top corner as the standard hover label, white on a dark box, the same as every other label ([map.md](map.md), Labels on hover). Where no plot is under the mouse, as on an empty farm, the farm's title shows on hover: "Farm", "Farm · stale" or "Farm · no data". The STALE mark is a state mark, not a label, and stays at rest.
