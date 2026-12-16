# Data Model: Documentation Trees

All types are immutable records in `MarsTown.Docs`.

## Tree

| Field | Type | Notes |
|---|---|---|
| Name | string | `wiki` or `style-guide`: the folder name under the docs folder |
| SourceRoot | path | `<docs>/<Name>` |
| MirrorRoot | path | `<docs>/html/<Name>` |

The two trees are fixed by FR-001: `wiki` and `style-guide`. Other folders under the docs folder (for example `docs/lessons`, which agents write to) are not trees and are not mirrored. A missing tree folder is an empty tree.

## PagePath

The identity of a page: its path relative to the tree, with `/` separators, extension removed (`overview`, `agents/hodor`). Maps to `<SourceRoot>/<PagePath>.md` and `<MirrorRoot>/<PagePath>.html`. Case and spaces are kept.

## Page

| Field | Type | Notes |
|---|---|---|
| Tree | string | tree name |
| Path | PagePath | identity |
| SourceHash | string | SHA-256 hex of LF-normalized Markdown |

## MirrorPage

| Field | Type | Notes |
|---|---|---|
| Tree, Path | as above | identity |
| RecordedHash | string or null | read from the marker meta tag; null if absent (treated as stale) |

## GenerateResult

`Written` (list of PagePath), `Unchanged` (list), `Removed` (list of orphaned mirror pages deleted: assumption A10, see below), `Warnings` (list of LinkWarning: page, target).

## CheckProblem and CheckResult

`CheckProblem` = (Tree, Path, Reason in {Missing, Stale, Orphaned}). `CheckResult` = list of problems; `Passed` is true when the list is empty. Problems are ordered by tree, then path, then reason, so output is deterministic.

## State transitions

Page states are derived, not stored: no mirror file = Missing; mirror hash differs from source hash (or marker absent) = Stale; mirror hash equals = Current; mirror file with no Markdown = Orphaned. `generate` moves Missing and Stale to Current and deletes Orphaned mirror pages.

## Assumption A10

`generate` deletes orphaned mirror pages so one command always brings the mirror to a passing check (spec US2 scenario 3 only requires the check to name them). Recommendation: accept; it keeps SC-004 honest.
