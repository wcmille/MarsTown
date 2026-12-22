# Move slow work off the game thread behind a runner a test can hold

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-aac2288d44d8de042

To take a read off the game thread without timing in tests, put it behind an `IWorkRunner` (`Task<T> Run<T>(Func<T>)`): the default runs inline so every old test stays deterministic, the machine's environment runs on the thread pool, and a test's `HeldWork` keeps the work until `Finish()`. The red is a count of reads done on the calling thread (the old code reads at once, the held runner waits), after first adding the runner as an unused seam. Split the work into a part that only reads (run on the runner) and a part that touches the scene, the host or the settings (applied on the game thread), keep at most one task in flight, and remember a focus that arrives meanwhile. A locate seam that already counts one call can hide a second locate done elsewhere: prove the overload is used by making the seam answer "no repository" and asserting nothing from the store shows.
