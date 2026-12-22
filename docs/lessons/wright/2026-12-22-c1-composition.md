# Pin a shared composition with a parity test through both callers

Agent: wright
Date: 2026-12-22
Branch: wright/c1-composition

When two entry points build the same object graph, write first a test that runs one input through both real paths (here `FolderSource.Colony()` and `marstown query colony --root`) and compares the JSON with `JsonNode.DeepEquals`; it is the red for the behavior change and stays as the guard against the copies drifting again. Then move the graph into one library leaf-first: the library with its own tests, then each caller in its own `refactor:` commit with the old constructors delegating, and the behavior change last as `fix:`, so the refactor commits keep output identical.

Before removing an assembly reference, grep the caller for why it is there beyond types: Game references Cli only to get `marstown.dll` copied beside the game (`ProjectMenu.cs` reads it from `AppContext.BaseDirectory`), so no composition change removes that edge.

The Edit tool drops a trailing space at the end of `new_string`; keep the next token inside the replaced text, or `dotnet format` fails on whitespace. On Windows PowerShell 5.1, pass a commit message as `git commit -F <file>`; a here-string after `-F -` is read as a pathspec.

When the brief's worktree script only merges into the current folder and the session is pinned to the orchestrator's worktree, switch that worktree to your branch and switch it back at the end, rather than writing into a second worktree.
