# Contract: `marstown` additions

Adds to [002's command](../../002-colony-store/contracts/marstown-cli.md). Output is one JSON document on stdout; exit codes as in 002 (0 answered, 1 refused or rejected, 2 tool error). The folder is the current directory, or `--root <path>`. Without `--pretty`, compact JSON.

## `marstown query colony|features|agents|places|trash`

Prints `{"status":"ok","query":"colony", ...}` with the colony document merged in (`colony`) or the named list (`features`, and so on). The colony is the one the game derives for the folder, with the later features' contributions (presence, aliens, findings, desk). Read-only: it never writes the store (a status difference shows as `status_synced: false` and a warning). No `specs/` folder gives exit 2 and `{"status":"error","message":"no specs/ directory found in <path>"}`. Other `query` options (`--view`, `--history` and so on) still go to 002's store query.

## `marstown sync-status`

Runs the status sync. Output `{"status":"ok","synced":[{"feature":"...","to":"Planned","flagged":true}],"unchanged":N}`.

## `marstown act --json '{"action":"...","actor":"...","feature":"...","text":"..."}'`

Input from `--json` or stdin. `actor` is `commander`, `watney` or `agent`.
- Allowed and done: `{"status":"done","action":"mark-planned","feature":"..."}` (also `say`).
- Allowed, owned by a later feature: `{"status":"unavailable","action":"start-new-day","message":"defined by feature 8"}`.
- Refused: exit 1, `{"status":"refused","by":"Watney","action":"mark-planned","actor":"agent","reason":"only the commander may mark a spec Planned"}`; a `decision` event is recorded and nothing else changes.
- Unknown action or bad input: exit 2 with `{"status":"error",...}`, and the message lists the known actions.

## `marstown tools`

Prints `{"tools":[{"name":"query_colony","description":"...","inputSchema":{...}}, ...]}`, generated from the same list the command dispatches on: `query_colony`, `query_features`, `query_agents`, `query_places`, `query_trash`, `act`, `sync_status`. Each tool name maps to one subcommand.

## `marstown project provision <folder> [--check] [--json]` and `marstown project uninstall [<folder>] [--remove-store] [--force]` (added by 016)

Defined in [016's provisioning contract](../../016-center-menu/contracts/provisioning.md) ("The command", "Results", "Uninstall"). `provision` prints one line per item, `<result> <id> <path> <detail>` (a JSON object with `--json`), not one JSON document; exit 0 when no item failed, 1 when one failed, 2 for an unusable folder. `uninstall` prints one JSON document; exit 0 all removed, 1 items kept, 2 refused.

`marstown --help` lists these subcommands and the actions.
