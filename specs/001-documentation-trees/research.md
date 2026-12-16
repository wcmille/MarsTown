# Research: Documentation Trees

No NEEDS CLARIFICATION remain; each unknown below is resolved with a decision.

## R1: Markdown to HTML conversion

- **Decision**: write a small converter in C# that supports the subset the trees use: ATX headings, paragraphs, bullet and numbered lists, emphasis and strong, inline code, fenced code blocks, links, tables not supported (a table is passed through as a preformatted block), and everything HTML-escaped. It sits behind an `IMarkdownConverter` interface.
- **Rationale**: Markdig is the usual choice, but it is not in the local NuGet cache and downloads are forbidden. The skeleton pages need only simple Markdown.
- **Alternatives considered**: Markdig (best, blocked by no-downloads; revisit); calling `pandoc` or Node (adds a non-C# dependency, against the C# Windows principle); PowerShell `ConvertFrom-Markdown` (Windows PowerShell 5.1 lacks it reliably and it is not C#).

## R2: Staleness test

- **Decision**: SHA-256 of the LF-normalized Markdown text, stored in the page as `<meta name="marstown-source-sha256" content="...">`. `check` recomputes and compares.
- **Rationale**: spec decision; file times reset on a fresh clone. Normalizing line endings avoids false failures with git autocrlf.
- **Alternatives considered**: modification times (false results in fresh clones); a sidecar manifest file (a second file to keep in sync, merge conflicts).

## R3: Where the mirror lives

- **Decision**: `docs/html/<tree>/<relative path>.html`.
- **Rationale**: keeps `docs/wiki/` readable on GitHub; matching relative path preserved under the tree root.
- **Alternatives considered**: HTML beside each `.md` (clutters GitHub listings).

## R4: Link rewriting

- **Decision**: rewrite relative links ending `.md` (with optional `#anchor`) to `.html`; leave absolute URLs and other links unchanged; a relative `.md` link whose target is not a page in the tree is a warning.
- **Rationale**: FR-004 requires working relative links; both trees are separate roots so cross-tree links also resolve because the mirror keeps the `docs/html/<tree>` layout.

## R5: Command-line shape and exit codes

- **Decision**: `docs-mirror generate|check [--docs <folder>]`; folder defaults to `docs`. Exit 0 pass, 1 check failed, 2 usage or I/O error. Failure output names the page, the reason and the fix command.
- **Rationale**: FR-011, FR-014, SC-004.

## R6: Test strategy

- **Decision**: xUnit unit tests plus a scenario harness (fixture folder in a temp directory, an ordered list of steps `add`, `edit`, `remove`, `generate`, `check`, and an expected check output). Real file system under a temp folder, because file behavior is the feature; tests stay fast because the pages are tiny.
- **Rationale**: FR-016, vision doc testing rules. See [contracts/scenario-script.md](contracts/scenario-script.md).

## R7: Constitution amendment

- **Decision**: add a line under a new principle IV "Markdown Is Definitive": the Markdown trees under `docs/` are definitive; the HTML mirror and the specs follow them. Bump to 1.1.0 (MINOR: a principle added).
- **Rationale**: governance says amendments record the version and date. Wording is the developer's to approve (the constitution says principles beyond the three are added only when the developer decides them; the developer already decided this one in the spec).
