# Data model: Anonymous agents (017)

## StoredReport (Presence, internal)

Adds `File` (string?, `detail.file` of the report when it is a string) and `InstanceId` (string?, `detail.agent_id` when 1 to 64 characters of `[A-Za-z0-9_-]`). Both are data only (005 FR-011).

## RepoPath (Presence, new, pure)

`Normalize(string? path) -> string?`: a relative path with `/` separators, no leading `./`, no `..` that leaves the root, not rooted, not a drive or UNC path, at most 512 characters, no control characters; null for anything else (FR-010). Never touches the disk.

## AnonymousGroup (Presence, internal)

Key: worktree path (ignoring case), lower-cased trimmed name, instance id (or empty). Holds the group's reports oldest first.

## PresenceRow (Presence, extended)

New init properties, default off: `Anonymous` (bool) and `File` (string?). For an anonymous row: `Agent` is the lower-case name, `Label` the display name, `AtHouse` false, `InsideBuilding` per the named rule for a figure working at a building, `State` is Working or WaitingForDecision or Walking (during a walk), never Sleeping.

State by time (T = first report time, W = walking time, E = expiry, `place` = last known place or the center):

| When | Row |
|---|---|
| T to T+W with a place other than the center | Walking, Walk(center to place, Arrival) |
| after that, report live | Working (or WaitingForDecision) at place |
| `done` at D | Walking, Walk(place to center, Done, ends D+W); no row from D+W |
| latest report older than E (at L) | Walking, Walk(place to center, Expiry, ends L+E+W); no row after |
| no place ever | Working at colony-center, no walk |

## Colony JSON

`anonymous_presence`: array of row objects, see `contracts/colony-anonymous-presence.md`.

## ColonyView (Scene, extended)

`Anonymous`: list of `PresenceView` plus `Name` and `File`; empty when the field is absent.

## Place ids used

`colony-center`, `farm`, and the building place ids the 005 place directory resolves for a feature. A plot is not a place id: the row has `place` `farm` and `file`; the scene resolves the plot.
