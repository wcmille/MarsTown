# Feature Specification: Documentation Trees

**Feature Branch**: not applicable (spec directory `specs/001-documentation-trees`; no branch per spec)

**Created**: 2026-12-16

**Status**: Done (2026-12-16): built; accepted by the developer 2026-12-16

**History**: Planned 2026-12-16 by the developer. Built 2026-12-16 by Hodor on branch `hodor/001-documentation-trees`: all 40 tasks done (36 plus the image phase T037-T040), `tools/check.ps1` passes. Plan-level correction during the build: the trees are fixed to `wiki` and `style-guide` (FR-001), so other folders under `docs/` such as `docs/lessons` are not mirrored (contracts/cli.md, data-model.md).

**Input**: User description: "Documentation trees (MarsTown feature 1): a wiki and a style guide as multi-file Markdown trees under `docs/`, each starting as a skeleton; a generator that mirrors each tree as HTML; a check that fails when a Markdown file has no matching HTML page or the HTML is older; a constitution line that the Markdown is definitive."

## Summary

The developer gets two documentation trees written in Markdown under `docs/`: the **wiki** (what the game is and does, written for readers on GitHub) and the **style guide** (how the game looks; it will be the definitive description of the look). Each tree has an HTML mirror generated from it. A check tells the developer when a mirror is missing or out of date. Out of date is judged by a hash of the Markdown stored in each HTML page, not by file times. The Markdown is definitive: the HTML mirror and the specs follow it.

## Dependencies

- Depends on: none. This is feature 1 of 14 in the build order.
- Relied on by: feature 4 (Map, UI shell and Watney's data core) and feature 12 (Building visuals), which point to the style guide; later features also add wiki pages.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Regenerate the HTML after editing a page (Priority: P1)

The developer edits a wiki or style guide page in Markdown and runs the generator. The HTML mirror of that tree is updated so that each Markdown page has a matching HTML page with the same relative location and the same content.

**Why this priority**: Without the generator there is no HTML mirror, and every other story depends on it.

**Independent Test**: Run the generator on a fixture docs folder and compare the produced pages to the expected pages.

**Acceptance Scenarios**:

1. **Given** a fixture docs folder with a wiki of two pages (one in a subfolder) and no HTML, **When** the generator runs, **Then** the HTML mirror contains two pages at the matching relative paths and the check passes.
2. **Given** a generated mirror, **When** the developer changes the text of one Markdown page and runs the generator, **Then** the matching HTML page shows the new text, the other HTML page is unchanged, and the check passes.
3. **Given** a Markdown page that links to another page in the same tree, **When** the generator runs, **Then** the link in the HTML points to the matching HTML page.

---

### User Story 2 - The check names a missing HTML page (Priority: P1)

The developer adds a Markdown page and forgets to generate. The check fails and names the page that has no HTML.

**Why this priority**: The check is what keeps the mirror honest; it is the second half of the feature.

**Independent Test**: Fixture folder with a generated mirror; add a Markdown file; run the check; compare the check output.

**Acceptance Scenarios**:

1. **Given** a generated mirror, **When** the developer adds `wiki/new-page.md` and runs the check, **Then** the check fails and its output names `wiki/new-page.md` as having no HTML page.
2. **Given** that failure, **When** the developer runs the generator and then the check, **Then** the check passes.
3. **Given** an HTML page whose Markdown file was removed, **When** the check runs, **Then** the check fails and names the orphaned HTML page.

---

### User Story 3 - The check names a stale HTML page (Priority: P1)

The developer edits a Markdown page after generating. The check fails and names the page whose HTML was generated from different Markdown (the hash recorded in the page does not match the Markdown file).

**Why this priority**: Stale HTML silently contradicts the definitive Markdown.

**Independent Test**: Fixture folder with a generated mirror; edit one Markdown file; run the check.

**Acceptance Scenarios**:

1. **Given** a generated mirror, **When** the developer edits `style-guide/colors.md` and runs the check, **Then** the check fails and names that page as stale.
2. **Given** that failure, **When** the developer runs the generator, **Then** the check passes and only the stale page was rewritten.
3. **Given** a generated mirror, **When** nothing changes, **Then** the check passes and names nothing.
4. **Given** a generated mirror, **When** every file's modification time is reset (as in a fresh clone) and no Markdown changed, **Then** the check passes.

---

### User Story 4 - Skeleton trees to point at (Priority: P2)

The repository contains a style guide skeleton and a wiki skeleton, each with an index page and a short list of placeholder pages, so later features can point to them and fill them in.

**Why this priority**: Later features (map, buildings, farm) need a place to refer to; the skeleton can be filled over time.

**Independent Test**: Inspect the repository: both trees exist with an index page, every page is linked from its index, and the check passes on the repository itself.

**Acceptance Scenarios**:

1. **Given** the repository after this feature, **When** the developer opens `docs/style-guide/` and `docs/wiki/`, **Then** each has an index page that links to every other page of its tree.
2. **Given** the repository after this feature, **When** the generator and then the check run on the real `docs/` folder, **Then** the check passes.
3. **Given** the style guide index, **When** a reader looks for the topic areas the game shows (map, buildings, agents, farm, aliens, trash), **Then** each has a named placeholder page.

---

### User Story 5 - The constitution says the Markdown is definitive (Priority: P2)

The constitution states that the Markdown trees are definitive and that the HTML mirror and the specs follow them.

**Why this priority**: It settles which source wins when they disagree, but it needs no behavior.

**Independent Test**: Read the constitution: the line is present, and the version and amended date changed.

**Acceptance Scenarios**:

1. **Given** the constitution, **When** this feature is accepted, **Then** it contains the line (added in version 1.1.0, principle IV, approved by the developer) and its version and "Last Amended" date were updated according to its governance rule.

---

### Edge Cases

- A tree with no Markdown files: the generator produces no pages and the check passes.
- A Markdown file in a nested folder several levels deep: the HTML page appears at the same relative path.
- A Markdown file that is empty: an HTML page is still produced, so the check does not report it missing.
- A Markdown link to a page that does not exist: the generator reports it (a warning or a failure is a plan-level choice, see Assumptions).
- Non-Markdown files in a tree (for example an image): not mirrored and not reported. A Markdown image reference to such a file is rendered as an image (FR-017).
- File names with spaces or capitals: mirrored with the same name apart from the extension.
- The check run in a fresh clone, where file times may all be equal or reset: no false failure, because staleness uses a content hash, not file times (User Story 3, scenario 4).
- The developer edits an HTML page by hand: the next generator run overwrites it; the check does not treat hand edits as authoritative.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The repository MUST contain a wiki tree under `docs/wiki/` and a style guide tree under `docs/style-guide/`, each made of several Markdown files with an index page that links to all other pages of the tree.
- **FR-002**: The wiki MUST be written to explain the game and what it does to a reader on GitHub; the style guide MUST be written to explain how the game looks and MUST be stated as the definitive description of the look.
- **FR-003**: Both trees MUST start as skeletons: headings and one-line purpose statements for each page, ready to be filled in by later features. The style guide MUST have a named placeholder page for each of: map, buildings, agents, farm, aliens, trash. The wiki MUST have placeholder pages for its overview and how-to-use pages.
- **FR-004**: A generator MUST produce, for each Markdown file in a tree, an HTML page at the matching relative path in a mirror tree, and keep the relative links between pages working.
- **FR-005**: The generator MUST be repeatable: running it twice on unchanged Markdown gives the same pages.
- **FR-006**: The generator MUST rewrite only pages whose Markdown changed (a page whose Markdown did not change is left byte-for-byte as it was); the result MUST match a full rebuild.
- **FR-007**: A check MUST fail, and name each offending page, when a Markdown file has no matching HTML page.
- **FR-008**: The check MUST fail, and name each offending page, when an HTML page is stale: the hash of the Markdown source recorded in the page differs from the hash of the Markdown file. File modification times MUST NOT be used.
- **FR-009**: The check MUST fail, and name each offending page, when an HTML page has no Markdown file.
- **FR-010**: The check MUST pass, naming nothing, when every Markdown file has a current HTML page and no HTML page is orphaned. Each generated page MUST carry the hash of its Markdown source, and the generated HTML MUST be committed to git beside the Markdown.
- **FR-011**: The generator and the check MUST be runnable from the command line by the developer and by agents, with an exit status that distinguishes pass from fail, and MUST need no network access and no downloads.
- **FR-012**: The check MUST be usable as part of the project's normal checks, so a stale or missing mirror is found before work is accepted.
- **FR-013**: The constitution MUST gain a line stating that the Markdown trees are definitive and that the HTML mirror and the specs follow them, and its version and amendment date MUST be updated per its governance rule.
- **FR-014**: The generator and check MUST work on a docs folder given to them, so tests can run against a small fixture folder instead of the real `docs/`.
- **FR-015**: All text in the skeletons MUST use American spelling.
- **FR-016**: The generator and the check MUST be built Red-Green TDD, with the acceptance scenarios above written as scenario-harness tests (fixture docs folder, a script of steps such as add, edit, generate and check, and the expected check output).
- **FR-017** (added 2026-12-16, developer request to embed the approved mockups in the style guide): The generator MUST render a Markdown image reference (`![alt text](relative/path.png)`) as an image in the HTML page, with the alt text kept. The path is relative to the Markdown file and MUST be rewritten so it still reaches the same file from the page in the mirror tree. The image file is not copied; the generator checks that it exists, and a missing file is a warning, not a failure.

### Key Entities

- **Documentation tree**: a folder of Markdown pages with an index page (the wiki, the style guide).
- **Page**: one Markdown file; its identity is its path relative to the tree.
- **Mirror page**: the generated HTML page that corresponds to a page, at the matching relative path.
- **Check result**: pass, or fail with a list of pages, each with a reason (missing, stale, orphaned).
- **Source hash**: the hash of a page's Markdown, stored in its mirror page, used to decide staleness.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After editing one page, the developer gets an up-to-date mirror with one command, quickly enough that it is not worth skipping (the plan sets any timing check).
- **SC-002**: The check reports 100% of missing, stale and orphaned pages in the fixture scenarios, each by page name, with no false failures on an unchanged generated mirror.
- **SC-003**: Both trees exist after this feature, every page of each is reachable from its index in one step, and the check passes on the real `docs/` folder.
- **SC-004**: A developer reading the check failure can tell which file to fix and what command to run without opening any other file.
- **SC-005**: The constitution contains the "Markdown is definitive" line with a new version and date.

## Assumptions

- The skeleton page list is chosen by the developer later; this spec only requires an index and placeholder pages for the main topics (map, buildings, agents, farm, aliens, trash, plus the wiki's overview and how-to-use pages).
- How the HTML looks (styling) is not decided here; a plain readable default is enough until the style guide says otherwise.
- Whether the generator and check become subcommands of the `marstown` command is not decided here; they are standalone tools for now and may be folded in later.
- DECIDED: staleness uses a content hash. Each generated page carries a hash of its Markdown source, since a fresh clone resets file times. (The developer's original wording said "older"; the hash replaces it.)
- DECIDED: the generated HTML is committed to git beside the Markdown.
- A link to a page that does not exist is reported by the generator; whether that blocks the build is a plan-level choice.
- The mirror mirrors Markdown pages only; image files are not copied, but a Markdown image reference renders as an image (FR-017, added 2026-12-16 at the developer's request).
- The specs follow the Markdown: when a spec and the style guide disagree, the style guide wins and the spec is corrected. This feature only records the rule; it does not check specs against the guide.
- The tools are C# for Windows per the constitution; this spec does not choose a Markdown converter.
