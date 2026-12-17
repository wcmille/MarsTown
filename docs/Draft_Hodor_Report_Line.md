# Draft: the reporting line for Hodor

Status: APPROVED by the developer 2026-12-16 ("Approve the wording") and applied to `.claude/agents/hodor.md`. Agent definition files change only when the developer approves the wording.

## Why

MarsTown shows an agent as working only when the agent reports. Hodor's definition has no line about it, so a Hodor whose brief leaves it out looks asleep while it builds (found 2026-12-16).

## Proposed wording

Add this under the `## Report` heading in `.claude/agents/hodor.md`, after the existing paragraph:

> Report to the colony so MarsTown shows you working: one report when you start, one at the end of each phase, and one when you finish. Pipe the report to `.marstown/tools/marstown.ps1 report` (the format is in `.marstown/docs/colony-report-template.md`). If the command fails, say so in your final report and keep working; it must never block you.

Three sentences, 78 words. It uses only paths that provisioning puts in every MarsTown-ready project, so it holds in other repositories too.

## Not decided

- The same line for Floyd, Wright, Carol, Scrooge and Xavier (they report today only when a brief says so).
- Whether an automatic hook (spec 016, D18) should replace the line; see [GitHub issue 1](https://github.com/wcmille/MarsTown/issues/1).

## Applied to the others (2026-12-16, developer: "Do the same for the other agents")

The same sentences were added under `## Report` in Wright, Carol, Scrooge and Xavier. Floyd already had its own colony-report paragraph (it names the report kinds for a bug hunt), so it was left as it is. Picard's definition was not changed.
