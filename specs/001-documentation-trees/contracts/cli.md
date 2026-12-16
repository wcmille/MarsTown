# Contract: command line

Tool name: `docs-mirror` (project `src/MarsTown.Docs.Cli`).

```text
docs-mirror generate [--docs <folder>] [--strict-links]
docs-mirror check    [--docs <folder>]
```

- `--docs`: folder holding the tree folders; default `docs`. Each subfolder except `html` is a tree.
- `generate`: writes HTML for every Markdown page that is missing or stale, deletes orphaned mirror pages, prints one line per page written and one per warning. Exit 0, or 1 with `--strict-links` when a link warning exists.
- `check`: prints nothing and exits 0 on pass. On failure prints one line per problem and exits 1:

```text
FAIL wiki/new-page.md: no HTML page (run: docs-mirror generate)
FAIL style-guide/colors.md: HTML is stale: its Markdown changed (run: docs-mirror generate)
FAIL wiki/old.md: HTML page has no Markdown file (run: docs-mirror generate)
```

- Exit 2: unknown command or option, or the docs folder is missing; one line on standard error.
- No network, no prompts, output is plain text, deterministic order.
