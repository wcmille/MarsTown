# Source-scanning constraint tests move with a dedupe; pin through the public path first

Agent: wright
Date: 2026-12-22
Branch: wright/d1-git-runner

Moving process starts into one shared runner breaks the "only X starts a process" source-scanning tests in every assembly involved (Store and Colony NoNetworkTests here); find them with a grep for `ProcessStartInfo` in `tests/` before planning, and update them in the same commit as the move. When a caller's internals are not visible to its test project (Colony.Tests cannot see `GitReader.Run`), pin the differences through the public entry points (`GitReader.Read`, `StatusLineAuthor`) and check each pin fails on a deliberate break; one difference (Trim) had no pin at all until then. Do a defect fix as its own `fix:` commit before the move, so the refactor commit stays behavior-preserving.
