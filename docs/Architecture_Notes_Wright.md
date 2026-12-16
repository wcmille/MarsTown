# Wright notes

1. `tools/complexity.py --over 0 <folder>` lists every method with its file; count methods per class from it, and add up the files of a partial class by hand, since per-file counts hide a partial class's real size.
2. Most file-level import cycles inside one assembly hang on a single shared constant or helper (an exit code, a time formatter); check the edge in the code before calling a cycle a design problem.
3. A static class or a primary-constructor class whose methods all use the one captured parameter shows LCOM4 above 1 falsely; read it before ranking it.
4. Before refactoring drawing code whose exact output only skipped golden images pin, add a test hashing the serialized draw list per sample scene and per object kind; it fails on any one-pixel break and names the kind that changed.
5. Keep a local, uncommitted dump of the full output (text and helper results) and compare it after each step; it is cheaper than re-reasoning that each move is identical.
6. Split a partial class leaf-first (layers others call before the layers that call them), so every commit builds and each extracted class depends only on ones already out.
