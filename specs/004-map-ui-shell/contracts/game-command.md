# Contract: `marstown-game`

- `marstown-game <folder>`: open the window on a project folder. A folder without `specs/` shows a plain message ("This is not a project folder MarsTown can show: no specs directory found.") and changes nothing. Before the first draw it runs 003's status sync once (`GameStatusSync.Run`, 003 FR-014): the only write, the status copies through the store port; with no git repository, no store, an unreadable store or a failed sync it writes nothing and shows no error. Exit code 0 on normal close.
- The render forms below never run the sync and write only their PNG.
- `marstown-game --render <colony.json> [--events <events.json>] <out.png>`: render one scene (1280 x 720) headless and exit. Used by golden tests.
- `marstown-game --render-sheet <out.png>`: render the sample sheet (FR-012).
- Errors (missing file, bad JSON, no graphics device): a one-line message on standard error, exit code 2. Output is deterministic.

## Amendment 2026-12-16

- `marstown-game --render <colony.json> [--events <events.json>] [--hover <object-id>] <out.png>`: with `--hover`, the scene is rendered as if the mouse were over that object, so its label is drawn (for example `building:004-map-ui-shell`, `house:hodor`, `data-core`, `colony-center`, `farm`). Without it, no label is drawn. An unknown object id gives the scene with no label and exit code 0 (as a hover over empty ground); a bad flag is exit code 2.
- `marstown-game --render-sheet <out.png>`: the sheet has an at-rest band and a hovered band.
- Window input: middle button drag pans; the wheel zooms about the mouse; arrow keys pan; all limited so the board stays visible; hovering shows the label.
- Amended 2026-12-18: two buttons at the lower right of the map turn the view 45 degrees per click. `--render` takes `--rotate <0-7>` (default 0, today's image; any other value is exit code 2); a rendered image never has the buttons.
- `--size WxH` (amended 2026-12-16, with `--render`): the image size in pixels, 320 to 8192 on each side; default 1280x720 (and then the output is byte-identical to before). The map is centered as the window shows it after a resize from 1280 by 720. A bad value, an unknown option or a repeated option is exit code 2 with one line on standard error. `--render-sheet` takes no `--size`: the sheet is 2560 by 720 (the at-rest band and the hovered band side by side). Window: resizable, minimum 640 by 480, F11 toggles full screen.
