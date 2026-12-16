# Contract: command line

Tool name: `docs-mirror` (project `src/MarsTown.Docs.Cli`).

```text
docs-mirror generate [--docs <folder>]
docs-mirror check    [--docs <folder>]
```

- `--docs`: folder holding the tree folders; default `docs`. The trees are the subfolders `wiki` and `style-guide` (FR-001); other subfolders, such as `docs/lessons`, are not mirrored. A missing tree folder is an empty tree.
- `generate`: writes HTML for every Markdown page that is missing or stale, deletes orphaned mirror pages, prints one line per page written and one per broken-link warning. Exit 0 (a broken link is a warning only).
- `check`: prints nothing and exits 0 on pass. On failure prints one line per problem and exits 1:

```text
FAIL wiki/new-page.md: no HTML page (run: docs-mirror generate)
FAIL style-guide/colors.md: HTML is stale: its Markdown changed (run: docs-mirror generate)
FAIL wiki/old.md: HTML page has no Markdown file (run: docs-mirror generate)
```

- Exit 2: unknown command or option, or the docs folder is missing; one line on standard error.
- No network, no prompts, output is plain text, deterministic order.
