# Contract: scenario harness script

A scenario is a test case with three parts: a starting fixture, an ordered list of steps, and the expected output of the last `check` step.

- **Fixture**: a dictionary of relative path to text, written into a fresh temp folder.
- **Steps**: `add <path> <text>`, `edit <path> <text>`, `remove <path>`, `touch-all-files-to <time>` (to prove file times do not matter), `generate`, `check`. Each step returns exit code and output.
- **Expected**: exit code and the exact `check` output lines.

Example (US2 scenario 1): fixture `wiki/index.md`; steps `generate`, `add wiki/new-page.md`, `check`; expected exit 1 and `FAIL wiki/new-page.md: no HTML page (run: docs-mirror generate)`.

Every acceptance scenario of the spec maps to one scenario test; the scenario name quotes the spec story and number. The harness calls the library, not a child process, except one test that runs the real console project to prove exit codes.
