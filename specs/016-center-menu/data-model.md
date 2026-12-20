# Data Model: Center Menu

No database table is added: the settings are per machine, not per project (answer 8). The colony store schema is unchanged.

## settings.json (version 1)

Location: `%LOCALAPPDATA%\MarsTown\settings.json` (`Environment.SpecialFolder.LocalApplicationData`, tests inject another folder). Encoding UTF-8 without a byte order mark; written indented.

```json
{
  "version": 1,
  "root": "C:\\GitProjects",
  "project": "C:\\GitProjects\\MarsTown",
  "cli": "C:\\GitProjects\\MarsTown\\src\\MarsTown.Cli\\bin\\Release\\net10.0\\marstown.dll"
}
```

| Field | Type | Required | Rule |
|---|---|---|---|
| `version` | integer | yes | `1`. A larger value makes the file "newer": read nothing from it, change nothing in it (FR-013). A missing or non-integer value makes it unreadable. |
| `root` | string | no | Absolute path of the projects root; default `C:\GitProjects` when missing or empty. Must be an absolute local path (drive letter, no `\\?\`, no device names); otherwise the default is used and the log notes it. |
| `project` | string | no | Absolute path of the remembered project: must be a direct child of `root` (parent equals `root` after full-path normalization, compared ignoring case), name a single segment without `..`, `:` or a trailing space or dot. Missing means "nothing remembered". |
| `cli` | string | no (D5) | Absolute path of the running `MarsTown.Cli` entry point, for `.marstown/tools/marstown.ps1`. Written by the game at start and by `marstown project provision` (not `--check`) only when it differs. Never used by the game itself. |
| other fields | any | no | Preserved on write. |

Limits: file at most 64 KiB; strings at most 1024 characters; otherwise unreadable.

### States

| File state | Read result | `project` | Note in the log | Written on a successful switch |
|---|---|---|---|---|
| Missing | defaults | none | none | created (folder created) |
| Valid, project available | settings | the project | none | updated in place |
| Valid, project unavailable | settings | none | "Remembered project <name> is not available; opened <fallback> instead." | updated |
| Unreadable (not JSON, wrong types, too big, no `version`) | defaults | none | "Settings file could not be read; using the starting folder." | old file copied to `settings.json.bad`, then a new file (D10) |
| Newer `version` | defaults | none | the same note | the same as unreadable; the newer file is kept as `settings.json.bad` |
| Folder not writable | settings or defaults | as above | "Could not remember the project: <reason>." after a switch | not written |

## Project candidate

| Field | Type | Meaning |
|---|---|---|
| `Name` | string | the folder name, one path segment; the row text |
| `Path` | string | the full path under the root |
| `IsWorktree` | bool | `.git` is a file (D6); the row shows the suffix "(worktree)" |

Sorted by `Name`, ordinal ignoring case, then by `Name` ordinal to make a tie stable.

## Startup decision

| Input | Output |
|---|---|
| the folder argument or none, the settings result, the current directory, the file system | `Folder` (to open), `Source` (`Argument`, `Remembered`, `StartingFolder`), `Note` (the log line or none), `Remember` (always false at launch) |

Rules in order: an argument gives `Argument`, no settings read (D1); else a valid remembered project gives `Remembered`; else the current directory gives `StartingFolder` with the note when a project was remembered or the file was unreadable.

## Provisioning plan and report

| Field | Meaning |
|---|---|
| `Item` | an id `P1` to `P15` of the contract |
| `Target` | the path or the store path |
| `Mode` | `Folder`, `Create` (a new file; `Copy` is a `Create` whose content is a repository file), `Check` (P7, read only), `Manifest` (P11), `EnsureStore`, `Sync` |
| `State` | `Present`, `Missing`, `NeedsManual` (plan) then `Created`, `Skipped`, `NeedsManual`, `Failed`, `RolledBack` (report); printed as `created`, `skipped`, `needs-manual`, `failed` (FR-031) |
| `Detail` | the reason, the failure cause, or the exact text to add for `needs-manual`, one line |

The plan is computed without writing; it is what `marstown project provision --check` prints (a dry run, FR-030) and what the confirm dialog shows (D2). `Missing` items are the list shown in the confirm dialog.

## Menu state (Scene model, a record)

`Closed`, or `List { Rows, Selected, Scroll, Current, Root, Message }`, or `Confirm { Project, Items }`. `Rows` are the candidates; `Message` is the empty-state text ("No MarsTown projects were found in C:\GitProjects."). The scene reads this record and nothing else; the controller in `MarsTown.Game` owns it.

## Text log lines (templates, source Watney)

| Id | Text |
|---|---|
| `opened` | `Opened project {name}.` |
| `already` | `Already using project {name}.` |
| `unavailable` | `Remembered project {name} is not available; opened {fallback} instead.` |
| `settings-unreadable` | `Settings file could not be read; using the starting folder.` |
| `not-remembered` | `Could not remember the project: {reason}.` |
| `setup-failed` | `Could not set up {name}: {item} failed ({reason}). Nothing was changed.` (or `... Left behind: {paths}.` after a failed rollback) |
| `added` | `Added {n} files to {name}; commit them when you wish.` |
| `gone` | `Project {name} is gone; open another from the menu.` |
| `switch-failed` | `Could not open project {name}: {reason}. Still using {current}.` |

## manifest.json (version 1), in the project at `.marstown/manifest.json` (D16)

```json
{
  "version": 1,
  "installedBy": "MarsTown 0.1",
  "installedAt": "2026-12-16T18:00:00Z",
  "items": [
    { "id": "P5", "path": ".marstown/tools/marstown.ps1", "mode": "Create", "sha256": "<hex>", "size": 1234, "template": "marstown.ps1@<sha256 of the embedded template>" },
    { "id": "P13", "path": ".claude/settings.local.json", "mode": "Create", "sha256": "<hex>", "size": 412, "template": "settings.local.json@<sha256>" }
  ]
}
```

| Field | Rule |
|---|---|
| `version` | 1; a larger value is read-only (uninstall refuses) |
| `items[].id`, `path`, `mode` | as the contract; `path` relative to the project, forward slashes, no `..` |
| `items[].sha256`, `size` | of the file as written; uninstall compares with the file's current hash |
| `items[].template` | the embedded template and its hash, so a later MarsTown can tell an old copy from a new one (an upgrade feature is out of scope, D15 of nothing: not built) |
| listed items | only those this run created; items that existed before are never listed |

The manifest holds no machine path, no user name and no secret; it is plain text meant to be committed or ignored at the project's choice (MarsTown never commits it).
