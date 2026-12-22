# Cut an assembly edge in two commits, and pin a reference guard on three levels

Agent: wright
Date: 2026-12-22
Branch: wright/s2-farm-off-scene

Move the code that crosses the edge first (pins broken before and after the move), then drop the project reference with a constraint test in a second commit. The compiler drops unused references from the built assembly, so a reference test on the assembly alone passes while the csproj still has the edge; check the project file, the built assembly and the source, and show each check failing on its own by putting the old file back and commenting out the earlier asserts in turn. Moved code often reaches internal members of its old assembly (here a fallow color): give the old assembly a small public factory rather than widening the field. Before calling a cross-feature adapter wrong, grep `src/` for who wires it: Farm's Aliens adapters are used only by tests.
