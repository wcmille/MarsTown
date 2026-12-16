# Contract: `marstown-game`

- `marstown-game <folder>`: open the window on a project folder. A folder without `specs/` shows a plain message ("This is not a project folder MarsTown can show: no specs directory found.") and changes nothing. Exit code 0 on normal close.
- `marstown-game --render <colony.json> [--events <events.json>] <out.png>`: render one scene (1280 x 720) headless and exit. Used by golden tests.
- `marstown-game --render-sheet <out.png>`: render the sample sheet (FR-012).
- Errors (missing file, bad JSON, no graphics device): a one-line message on standard error, exit code 2. Output is deterministic.
