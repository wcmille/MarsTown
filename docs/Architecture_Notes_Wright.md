# Wright notes

1. `tools/complexity.py --over 0 <folder>` lists every method with its file; count methods per class from it, and add up the files of a partial class by hand, since per-file counts hide a partial class's real size.
2. Most file-level import cycles inside one assembly hang on a single shared constant or helper (an exit code, a time formatter); check the edge in the code before calling a cycle a design problem.
3. A static class or a primary-constructor class whose methods all use the one captured parameter shows LCOM4 above 1 falsely; read it before ranking it.
4. Before refactoring drawing code whose exact output only skipped golden images pin, add a test hashing the serialized draw list per sample scene and per object kind; it fails on any one-pixel break and names the kind that changed.
5. Keep a local, uncommitted dump of the full output (text and helper results) and compare it after each step; it is cheaper than re-reasoning that each move is identical.
6. Split a partial class leaf-first (layers others call before the layers that call them), so every commit builds and each extracted class depends only on ones already out.
7. When copies of a helper merge into one new class, a missing class is not a valid red: stub the new class with one old copy's body, record which pins fail, then write the rule. Pin it at every boundary its formula implies.
8. `tools/complexity.py` scores a switch expression as 1, so moving kind switches into a table or into each type barely moves the figure; report the count of kind-branch sites removed instead.
9. Before moving a switch into polymorphism, list its arms and find the test that pins each; the default arm is the one most often unpinned. Break it on purpose to see the pin fail.
10. When one rule is copied into many callers, write a pin per caller, break every copy at once in a different way, and run all pins together. A guard repeated on a delegating overload is only observable on the inner one.
11. Moving code between assemblies breaks source-scanning constraint tests (`NoNetworkTests`); grep `tests/` for the scanned text before planning and update them in the same commit.
12. Do a defect found during a refactor as its own `fix:` commit before the move, so the refactor commit stays behavior-preserving.
13. When a file outside the brief calls the changed method by name, keep that signature and let it delegate; list copies left in other assemblies for a later round instead of widening the brief.
14. A reference guard must check the project file, the built assembly and the source: the compiler drops unused references from the assembly, so an assembly-only check passes while the csproj still has the edge.
15. Read the `ProjectReference` lines of both the source and the test project before planning a move between assemblies; report any new reference as a decision made.
16. Moved code often reaches internal members of its old assembly: give the old assembly a small public factory rather than widening the member.
17. When the sites merged into one table answer different questions (drawing, hover, timing), hash each facet apart per kind, and build the pin's view so each site has a case only it decides; rerun every break after changing the view.
18. To inject a port into a static reader, add an overload that takes the port plus a factory that adapts it, and keep the old signatures as one-line defaults.
19. Make deliberate breaks with the Edit tool: PowerShell 5.1 `Set-Content -Encoding utf8` adds a byte order mark.
