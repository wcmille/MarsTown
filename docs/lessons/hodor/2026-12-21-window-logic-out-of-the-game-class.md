# Move window input routing out of the Game class to test it

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-a757d254676d58377

Logic inside the MonoGame `MapWindow` cannot be reached by a test, so a requirement about how input reaches it (a fast click opens the menu) had no test even though it already worked. Move the routing into a plain class the window already holds (here `ProjectMenu.Click`), start it as an empty stub so the test fails on an assertion, then fill it and leave the window a one-line call. When two assertions in one test guard two breaks, break one thing per run: the first failed assertion hides the second.
