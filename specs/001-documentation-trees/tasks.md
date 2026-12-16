---

description: "Task list for Documentation Trees (feature 001)"
---

# Tasks: Documentation Trees

**Input**: Design documents from `specs/001-documentation-trees/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: REQUIRED. The constitution makes Red-Green TDD non-negotiable (FR-016). Every code task is preceded by the test task that covers it, and a "run, see red for the right reason" step sits between them. Run tests with `pwsh tools/check.ps1 -Only MarsTown.Docs.Tests`.

**Organization**: Grouped by user story. Within a story, test tasks come first, then the red run, then the code.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: US1 to US5 from spec.md

## Phase 1: Setup

- [X] T001 Create `src/MarsTown.Docs` (library, net10.0), `src/MarsTown.Docs.Cli` (console, assembly name `docs-mirror`) and `tests/MarsTown.Docs.Tests` (xUnit) and add all three to `MarsTown.sln`. The solution file is created by feature 002 task T001; do this task after it (ordering note, not a spec dependency).
- [X] T002 [P] Make the repository build clean with `pwsh tools/check.ps1 -Only MarsTown.Docs.Tests` (empty test project passes, format check passes).

## Phase 2: Foundational (blocks all stories)

**Test first: harness and shared types**

- [X] T003 Write the failing scenario-harness test: a fixture builder (relative path to text into a temp folder), a step runner (`add`, `edit`, `remove`, `touch-all-files-to`, `generate`, `check`) and an expected-output compare, with one trivial scenario, in `tests/MarsTown.Docs.Tests/Harness/` and `tests/MarsTown.Docs.Tests/Scenarios/HarnessSmokeTests.cs` (contracts/scenario-script.md).
- [X] T004 Run T003 and confirm it fails because the harness and the tool do not exist.
- [X] T005 Implement `Harness/FixtureFolder.cs`, `Harness/StepRunner.cs` and a stub `MirrorGenerator`/`MirrorChecker` surface in `src/MarsTown.Docs` (the harness classes go in `tests/MarsTown.Docs.Tests/Harness/`) until T003 is green.
- [X] T006 [P] Write failing tests for `PagePath` mapping (`wiki/a/b.md` to `html/wiki/a/b.html`, names with spaces and capitals, deep nesting, non-Markdown files ignored) in `tests/MarsTown.Docs.Tests/PagePathTests.cs` (data-model.md PagePath; FR-004, edge cases).
- [X] T007 [P] Write failing tests for `SourceHash` (SHA-256 of LF-normalized bytes, same hash for CRLF and LF, differs on any text change) and the hash marker read-back in `tests/MarsTown.Docs.Tests/SourceHashTests.cs` (contracts/mirror-page-format.md; FR-008, plan A5).
- [X] T008 Run T006 and T007; confirm both fail for the right reason (types missing).
- [X] T009 [P] Implement `PagePath` in `src/MarsTown.Docs/PagePath.cs` (T006 green).
- [X] T010 [P] Implement `SourceHash` in `src/MarsTown.Docs/SourceHash.cs` (T007 green).

**Checkpoint**: harness, path mapping and hash work.

## Phase 3: User Story 1 - Regenerate the HTML after editing a page (P1)

**Goal**: `generate` writes one HTML page per Markdown page at the matching path, with working links, repeatably.

**Independent Test**: run the generator on a fixture docs folder and compare the pages.

- [X] T011 [P] [US1] Write failing tests for the Markdown subset converter (headings, paragraphs, lists, emphasis, code, links; a table passes through as a preformatted block; text is HTML-escaped; the page carries the title and one inline style block; an empty file gives a valid page; American-spelling text passes through) in `tests/MarsTown.Docs.Tests/MarkdownConverterTests.cs` (research R1; edge case empty file).
- [X] T012 [P] [US1] Write failing tests for link rewriting (`.md` link to the matching `.html`; link to a missing page reported as a plain warning, exit 0) in `tests/MarsTown.Docs.Tests/LinkRewriterTests.cs` (US1 sc.3; plan A4).
- [X] T013 [US1] Write failing scenario tests US1 sc.1 to sc.3 (two-page wiki with one nested page and no HTML; edit one page and only the matching page changes; same-tree link), plus idempotence (FR-005), unchanged pages not rewritten byte-for-byte (FR-006), an empty tree, hand-edited HTML overwritten, and an orphaned mirror page deleted by `generate` (plan A10), in `tests/MarsTown.Docs.Tests/Scenarios/GenerateScenarios.cs`.
- [X] T014 [US1] Run T011 to T013 and confirm each fails for the right reason.
- [X] T015 [P] [US1] Implement `MarkdownConverter` behind `IMarkdownConverter` in `src/MarsTown.Docs/MarkdownConverter.cs` with the minimal inline stylesheet (plan A1, A9); T011 green.
- [X] T016 [P] [US1] Implement `LinkRewriter` in `src/MarsTown.Docs/LinkRewriter.cs`; T012 green.
- [X] T017 [US1] Implement `MirrorGenerator` in `src/MarsTown.Docs/MirrorGenerator.cs` (writes missing and stale pages, records the source hash, deletes orphaned mirror pages per plan A10, returns `GenerateResult`); T013 green.

**Checkpoint**: US1 scenarios pass.

## Phase 4: User Story 2 - The check names a missing HTML page (P1)

**Goal**: `check` fails and names pages with no HTML, and orphaned HTML.

- [X] T018 [US2] Write failing scenario tests US2 sc.1 to sc.3 (add `wiki/new-page.md`; generate then check passes; remove Markdown leaves an orphan that is named) and the exact output line format, in `tests/MarsTown.Docs.Tests/Scenarios/CheckMissingScenarios.cs`.
- [X] T019 [US2] Run T018; confirm red for the right reason.
- [X] T020 [US2] Implement `MirrorChecker` (missing and orphaned problems, deterministic order) and `CheckResult` in `src/MarsTown.Docs/MirrorChecker.cs`; T018 green.

## Phase 5: User Story 3 - The check names a stale HTML page (P1)

**Goal**: staleness is decided by the recorded hash, never by file times.

- [X] T021 [US3] Write failing scenario tests US3 sc.1 to sc.4 (edit then check names the page; generate rewrites only that page; unchanged mirror passes; `touch-all-files-to` an arbitrary time still passes with no false failure; mirror page without a marker counts as stale) in `tests/MarsTown.Docs.Tests/Scenarios/CheckStaleScenarios.cs` (FR-008, FR-010).
- [X] T022 [US3] Run T021; confirm red for the right reason.
- [X] T023 [US3] Extend `MirrorChecker` in `src/MarsTown.Docs/MirrorChecker.cs` to compare the recorded hash with the Markdown hash and report Stale; T021 green.

## Phase 6: Command line (serves FR-011, FR-014, SC-004)

- [X] T024 Write failing tests for the `docs-mirror` command line (`generate`, `check`, `--docs`; exit 0 pass, 1 check failure, 2 usage or missing docs folder; failure lines name the page and the command to run; no network: the real console project succeeds with no network access, FR-011) in `tests/MarsTown.Docs.Tests/CliTests.cs`, including one test that runs the real console project (contracts/cli.md).
- [X] T025 Run T024; confirm red.
- [X] T026 Implement argument parsing and exit codes in `src/MarsTown.Docs.Cli/Program.cs`; T024 green.

## Phase 7: User Story 4 - Skeleton trees to point at (P2)

**Goal**: both skeleton trees exist, are linked from their indexes, and pass the check.

- [X] T027 [US4] Write failing repository tests in `tests/MarsTown.Docs.Tests/RepositoryDocsTests.cs`: each tree has an index that links to every other page of the tree (US4 sc.1, SC-003); the style guide has placeholder pages for map, buildings, agents, farm, aliens and trash, and the wiki has overview and how-to-use (FR-003, US4 sc.3); every page has a heading and a one-line purpose (FR-003); the style guide index states that it is the definitive description of the look (FR-002); the real `docs/` passes `check` after `generate` (US4 sc.2, FR-012 per plan A6).
- [X] T028 [US4] Run T027; confirm red (pages missing).
- [X] T029 [P] [US4] Write the wiki skeleton pages in `docs/wiki/` (`index`, `overview`, `how-to-use`; plan A8).
- [X] T030 [P] [US4] Write the style guide skeleton pages in `docs/style-guide/` (`index`, `map`, `buildings`, `agents`, `farm`, `aliens`, `trash`) and state in its index that it is the definitive description of the look (FR-002; asserted by the T027 test).
- [X] T031 [US4] Run `dotnet run --project src/MarsTown.Docs.Cli -- generate` to create and commit-ready `docs/html/`; T027 green.

## Phase 8: User Story 5 - The constitution says the Markdown is definitive (P2)

- [X] T032 [US5] Write the constitution test in `tests/MarsTown.Docs.Tests/ConstitutionTests.cs`: the "Markdown is definitive" line is present and the version is at least 1.1.0 with a "Last Amended" date (US5 sc.1, FR-013, SC-005). The constitution already holds the line, so the test starts green; prove it can fail by running it against a temp copy with the line removed, in the same test file.
- [X] T033 [US5] If the test fails on the real file, amend `.specify/memory/constitution.md` per its governance rule (needs the developer's approval; otherwise report).

## Phase 9: Polish

- [X] T034 Run `pwsh tools/check.ps1` (restore, build with warnings as errors, format, fast tests); fix findings.
- [X] T035 Run the quickstart end to end (`quickstart.md`) and `node tools/check-md-links.mjs specs`.
- [X] T036 Confirm each acceptance scenario name in the test project quotes its spec story and number (contracts/scenario-script.md) and every FR (FR-001 to FR-016) is covered by a test.

## Dependencies and order

- Setup, then Foundational, then US1; US2 and US3 depend on the generator (T017); the command line depends on US1 to US3; US4 depends on the command line (T031 uses it); US5 is independent and can run any time after T001.
- Test, red run, code is binding in every phase.
- Parallel: T006 with T007; T009 with T010; T011 with T012; T015 with T016; T029 with T030.

## Implementation strategy

MVP: Phases 1 to 5 (generate plus a correct check). Then the command line, the skeleton trees, and the constitution test.

## Phase 7: Images in pages (amendment 2026-12-16, FR-017)

- [ ] T037 Write the failing scenario tests: a page with `![alt](../other/pic.png)` renders as an `<img>` with the alt text; its `src` is rewritten so it reaches the same file from the mirror page (one more `../` because the mirror sits under `docs/html/`); the image file is not copied; a missing image file gives a warning and not a failure; a page with no image is unchanged byte for byte.
- [ ] T038 Run T037; confirm it fails because the converter renders the image as an exclamation mark and a link (the current output is `!<a href=...>`).
- [ ] T039 Implement image rendering and path rewriting in the Markdown converter and the link rewriter; T037 green.
- [ ] T040 Run `tools/check.ps1`; regenerate `docs/html` with the generator and confirm `check` passes and the style guide pages show the embedded mockups (`docs/style-guide/map.md`, `buildings.md`, `agents.md` already reference `../mockups/2026-12-16/*.png`).
