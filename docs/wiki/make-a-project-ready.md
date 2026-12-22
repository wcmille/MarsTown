# Make a project ready for MarsTown

MarsTown can show any git repository that has a `specs/` folder. One command adds what MarsTown needs. It adds new files only: it never changes, appends to or replaces a file the project already has.

## The command

Run it from the MarsTown folder:

```text
dotnet run --project src/MarsTown.Cli -- project provision <folder> [--check] [--json]
```

- `<folder>` is the top folder of the repository.
- `--check` only says what it would do, and writes nothing at all. Run it first.
- `--json` prints the same results as one JSON document.

Running it twice is safe: the second run finds everything present and writes nothing.

## What it adds

| Item | Where |
|---|---|
| Picard, the orchestrator agent (only if the project has none) | `.claude/agents/picard.md` |
| Picard's rules (only if the project has none) | `docs/Characters.md` |
| How agents report to MarsTown | `.marstown/docs/Agent_Project.md`, `.marstown/docs/colony-report-template.md` |
| The reporting command for agents | `.marstown/tools/marstown.ps1` |
| The quota log tool | `.marstown/tools/log-quota.ps1` |
| The hook script that reports when one of the project's agents starts or stops; a subagent with no definition file (an unnamed helper) is reported too, with `detail.agent_id`, and is drawn as a red figure | `.marstown/tools/marstown-hook.ps1` |
| The hook settings that make Claude Code run it (only if the project has no such file; otherwise the result is `needs-manual` with the JSON to add by hand) | `.claude/settings.local.json` |
| The Gemini / Antigravity orchestration skill that reuses `.claude/agents/` (only if the project has none) | `.agents/skills/picard-orchestration/SKILL.md` |
| Gemini / Antigravity project instructions pointing to the skill (only if the project has none) | `GEMINI.md` |
| A list of everything it added, with a fingerprint of each file | `.marstown/manifest.json` |
| The colony database | the repository's git folder, `marstown/colony.db` (not in the working tree) |

It never stages or commits anything. The new files stay uncommitted until you decide. `.marstown/` does not have to be git-ignored: you may commit it. Only `dev_tools/`, where the quota log goes, should be ignored; when it is not, the result says so as `needs-manual`.

## The results

Each item gets one line: the result, the item's id, its path, and a detail.

| Result | Meaning |
|---|---|
| `created` | a new file was written |
| `skipped` | the file already exists and was left exactly as it was |
| `needs-manual` | MarsTown will not change an existing file; the detail is the exact text you may add by hand, for example `add to .gitignore: dev_tools/` |
| `failed` | a step failed; everything this run created was removed again |

With `--check` the results read `would-create`, `would-skip` and `would-need-manual`.

Exit codes: 0 when no item failed, 1 when one failed, 2 when the folder is not a git repository's top folder or has no `specs/`.

## Taking it out again

```text
dotnet run --project src/MarsTown.Cli -- project uninstall [<folder>] [--remove-store] [--force]
```

It removes only the files listed in `.marstown/manifest.json` that nobody has edited since; an edited file is kept and named. The colony database is kept unless you add `--remove-store` and answer `yes` on standard input. It refuses the project MarsTown currently remembers unless you add `--force`.
