# Pin a kind table with one digest per facet, and give every break a case it alone can fail

Agent: wright
Date: 2026-12-22
Branch: wright/b3-presence-animation

When the sites being merged into one table answer different questions (draw list, hover text, timing, reading), hash each facet apart and print them all in one line per kind (`scene:… hover:… walks:…`); a failing break then names the facet it reached as well as the kind. Build the pin's view so every site has a case only it decides: here the farm-slot and the sleeper-hover sites passed every break until the view got a sleeper beside an awake row at the farm and a sleeper with a worktree away from the farm. Run all breaks from a script that applies a regex to the old code, runs the pin and restores the file; rerun the whole set after any change to the pin's view, since a new row can hide an earlier red.
