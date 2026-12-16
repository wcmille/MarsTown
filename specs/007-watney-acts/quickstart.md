# Quickstart: Watney Acts

Developer starts Claude Code in the repository and tells it to play MarsTown as Watney. The game never starts Claude.

1. Read: `marstown query --on-feature 003-colony-model`, then `marstown query colony`.
2. Report red first: `marstown act report --json '{"template_version":1,"actor":"watney","agent":"Watney","kind":"progress","feature":"003-colony-model","detail":{"red":{"test":"T","behavior":"B","reason":"expected 2 but was 3"}}}'`.
3. Change code: `marstown act code-change --json '{"actor":"watney","agent":"Watney","path":"src/MarsTown.Colony/X.cs","content":"...","test":"T","behavior":"B"}'`. The file is written and left uncommitted; Picard commits.
4. Speak: an `act report` with kind `narration`; the ticker shows it in place of the template line.
5. Try `marstown act mark-planned --json '{"actor":"watney","target":"003-colony-model"}'`: refused, the spec stays Draft.

Tests: `pwsh tools/check.ps1 -Only MarsTown.Colony.Tests` (scenarios in `tests/MarsTown.Colony.Tests/Scenarios/Watney/`).
