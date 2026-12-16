# Implementation Plan: Documentation Trees

**Branch**: not applicable (spec directory `specs/001-documentation-trees`) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Two Markdown trees (`docs/wiki/`, `docs/style-guide/`) start as skeletons. A small C# command-line tool, `docs-mirror`, has two commands: `generate` turns every Markdown page into an HTML page in a mirror tree under `docs/html/`, and `check` fails, naming pages, when a page is missing, stale or orphaned. Staleness is decided by a SHA-256 hash of the Markdown source, written into each generated page (spec decision). The generated HTML is committed. The core logic is a library with a pure, file-system-free design where possible, so tests run fast against fixture folders in a temp directory. A scenario harness (fixture folder plus a script of steps plus expected check output) carries every acceptance scenario, written test-first. The constitution gains the "Markdown is definitive" line (version 1.1.0).

## Technical Context

**Language/Version**: C# on .NET 10 (SDK 10.0.401 is installed), `net10.0` for the library and the tool.

**Primary Dependencies**: none beyond the .NET base library. A small in-house Markdown subset converter (see [research.md](research.md), R1), because no Markdown package is in the local NuGet cache and downloads are not allowed.

**Storage**: files only: Markdown under `docs/wiki/` and `docs/style-guide/`, HTML under `docs/html/wiki/` and `docs/html/style-guide/`. No database.

**Testing**: xUnit (present in the local NuGet cache), run through `tools/check.ps1`. Tests are fast (`Category!=Slow`); fixtures live in a per-test temp folder.

**Target Platform**: Windows desktop (constitution II); the tool is a console program for Windows.

**Project Type**: library plus console tool (developer and agent tooling, not the game UI).

**Performance Goals**: SC-001: regenerate a 50-page tree in under 10 seconds (expected well under 1 second).

**Constraints**: no network, no downloads (FR-011); exit code 0 = pass, 1 = check failure, 2 = usage or I/O error; deterministic output (FR-005).

**Scale/Scope**: two trees, tens of pages each; skeleton of about 8 to 10 pages per tree.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design.*

| Principle | Gate | Result |
|---|---|---|
| I. What MarsTown is | Serves the visualizer by giving it a definitive description of its look and a wiki. | Pass |
| II. C# Windows desktop | Tools are C# on .NET, Windows only; no other OS support is planned. | Pass |
| III. Red-Green TDD | Every task starts with a failing test that is run and seen red; the quickstart lists the order. See Test-First Order below. | Pass |
| IV. Markdown is definitive | The Markdown trees are the source; the HTML mirror is generated from them and the check fails when a mirror is missing or stale (hash, not file times). The constitution already holds principle IV at 1.1.0; a test asserts it. | Pass |

Post-design re-check: pass. No complexity violations, so Complexity Tracking is empty.

## Test-First Order (Red-Green)

Each step is: write the test, run it, see it fail for the right reason, then write the code. Steps in order:

1. Scenario harness itself (fixture builder, step runner, output compare) with a trivial failing scenario.
2. Page identity and path mapping (`wiki/a/b.md` to `html/wiki/a/b.html`, names with spaces and capitals, nested folders).
3. Source hash and the hash marker in the HTML (read back what was written).
4. Markdown subset converter (headings, paragraphs, lists, emphasis, code, links; empty file gives a valid page).
5. Link rewriting (`.md` link to matching `.html`; link to a missing page reported as a warning).
6. Generator (US1 scenarios 1 to 3; idempotence FR-005; unchanged pages not rewritten FR-006; empty tree).
7. Checker (US2 and US3 scenarios, orphans, non-Markdown files ignored, no false failure after fresh copy with reset file times).
8. Command line (arguments, exit codes, output text that names the file and the command to run, SC-004).
9. Repository test: the real `docs/` passes `check` after `generate` (US4), plus index-links-every-page test.
10. Constitution line test (US5; the constitution already holds the line at 1.1.0, so this test starts green and must be shown able to fail by running it once against a copy without the line): a test that reads the constitution and asserts the line and a changed version.

## Project Structure

### Documentation (this feature)

```text
specs/001-documentation-trees/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── cli.md
│   ├── mirror-page-format.md
│   └── scenario-script.md
└── tasks.md             # task list (/speckit-tasks)
```

### Source Code (repository root)

```text
src/
├── MarsTown.Docs/                 # library: PagePath, SourceHash, MarkdownConverter,
│                                  #   LinkRewriter, MirrorGenerator, MirrorChecker, results
└── MarsTown.Docs.Cli/             # console tool "docs-mirror": argument parsing, exit codes

tests/
└── MarsTown.Docs.Tests/           # xUnit: unit tests and the scenario harness
    ├── Scenarios/                 # scenario scripts and expected outputs
    └── Harness/                   # fixture folder builder, step runner

docs/
├── wiki/                          # Markdown, definitive
├── style-guide/                   # Markdown, definitive
└── html/
    ├── wiki/                      # generated, committed
    └── style-guide/               # generated, committed
```

**Structure Decision**: library plus thin console project plus one test project, in `src/` and `tests/`, matching the project names `tools/check.ps1` expects (`MarsTown.*.Tests`). Feature 2 (task T001 of its tasks.md) owns creating `MarsTown.sln`; this feature adds its three projects to it. Feature 1 has no spec dependency on feature 2, so if feature 1 is built first its setup task creates nothing itself: it waits for, or is preceded by, feature 2's solution task (reported as an ordering note, not a spec dependency). The HTML mirror is a separate `docs/html/` root so GitHub readers of `docs/` see the Markdown first.

## Assumptions

- A1: A small in-house Markdown subset converter is used instead of Markdig, because there is no Markdig in the local NuGet cache and no downloads are allowed. Recommendation: accept; swap to Markdig later behind the same `IMarkdownConverter` interface if the developer allows the package.
- A2: The mirror root is `docs/html/<tree>/`, not beside the Markdown. Recommendation: accept.
- A3: The tool is standalone (`docs-mirror`), not a `marstown` subcommand, per the spec. Recommendation: accept.
- A4: A link to a missing page is a warning from `generate` (exit 0) and `check` does not raise it; a separate `--strict-links` flag turns warnings into a failing exit. Recommendation: keep warnings non-blocking until the skeleton is filled in, then make strict the default.
- A5: The hash is SHA-256 of the Markdown bytes after normalizing line endings to LF, so Windows checkouts with CRLF do not cause false stale results. Recommendation: accept.
- A6: "Check usable as part of normal checks" (FR-012) is met by a test in the test project that runs the checker on the real `docs/`, so `tools/check.ps1` fails when the mirror is stale. No change to `tools/check.ps1` is needed. Recommendation: accept.
- A7: Constitution amendment is a MINOR bump to 1.1.0 dated the day of the change.
- A8: Skeleton page list: wiki gets `index`, `overview`, `how-to-use`, `map`, `buildings`, `agents`, `farm`, `aliens`, `trash`; style guide gets `index`, `map`, `buildings`, `agents`, `farm`, `aliens`, `trash`, plus `colors-and-shapes`. Recommendation: accept; the developer will rename later.
- A9: Placeholder HTML styling is a minimal inline stylesheet, no external files.
- A10: `generate` deletes orphaned mirror pages so one command always brings the mirror to a passing check (spec US2 scenario 3 only requires the check to name them). Recommendation: accept; it keeps SC-004 honest. Also recorded in [data-model.md](data-model.md).
