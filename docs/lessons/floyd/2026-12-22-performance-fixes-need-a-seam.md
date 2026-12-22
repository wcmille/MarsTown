# A performance fix needs a counting seam and a reference pin

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-ae28c81741742dde1

Prove a speed fix by counting calls through a public seam, never by timing: an input that counts its own reads (a counting `IReadOnlyList` passed as the warnings), a delegate that counts its calls (move the algorithm into a small public helper that takes the predicate), or a build counter on the class that caches. Compare a cost at two sizes (2 and 20 features) so the test does not depend on unrelated reads. Before changing an algorithm, keep a copy of the old one in the test and compare both on a few hundred seeded random inputs, cycles included; the scene pins alone missed a changed cycle fallback. Check `ReadOnlyTests` before adding file access to Scene or Game: `File.Open...` is forbidden there.
