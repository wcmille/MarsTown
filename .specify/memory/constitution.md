# MarsTown Constitution

## Core Principles

### I. What MarsTown Is
MarsTown is a gamified visualizer of building software. Every feature serves that purpose: it shows the work of building software as a game the user can watch and play.

### II. A Windows Desktop App in C#
MarsTown is a desktop app written in C#, for Windows only. It does not target other operating systems, the web or mobile, and no feature is planned or built for them.

### III. Red-Green TDD for Everything (NON-NEGOTIABLE)
MarsTown always uses Red-Green TDD for anything it ever builds. Tests are written first, run, and seen to fail (red) for the right reason. Only then is the code written to make them pass (green). This holds for every feature, fix and refactor, with no exceptions for size, speed or convenience. A change with no test that failed first is not accepted.

### IV. Markdown Is Definitive
The Markdown documentation trees under `docs/` (the wiki and the style guide) are the definitive description of MarsTown and how it looks. Their generated HTML mirrors and the specs follow them. When they disagree, the Markdown wins and the other is corrected. A check fails when a mirror is missing or stale.

## Governance

This constitution supersedes other practices. Amendments are written here, with the version and date updated. Every plan, task list and review checks compliance with it. Principles beyond these four are added only when the developer decides them.

**Version**: 1.1.0 | **Ratified**: 2026-12-15 | **Last Amended**: 2026-12-16
