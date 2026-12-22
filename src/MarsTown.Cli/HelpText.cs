using MarsTown.Store;

namespace MarsTown.Cli;

/// <summary>The help of <c>marstown</c> (SC-006). The template part is built from <see cref="ReportTemplate"/>.</summary>
internal static class HelpText
{
    public static string Text { get; } = Build();

    private static string Build()
    {
        static string Quoted(IEnumerable<string> values) => string.Join(", ", values.Select(v => $"`{v}`"));

        return $$"""
            marstown - the MarsTown colony store: report what you are doing, ask who is on what.
            Output is one JSON document on standard output (help is plain text). Full description: docs/colony-report-template.md.

            Usage:
              marstown report [--json <report>]   store a report, given with --json or on standard input
              marstown query <query>              answer one of the queries below
              marstown [report|query] --help      this text
              marstown project provision <folder> [--check] [--json]
                  make a git repository with specs/ MarsTown-ready by adding new files only; one line per item:
                  created, skipped, needs-manual (the exact text to add by hand) or failed; --check only says
                  what it would do (would-create, would-skip, would-need-manual) and writes nothing.
                  Exit 0 no item failed, 1 an item failed (this run's files removed again), 2 unusable folder.
              marstown project uninstall [<folder>] [--remove-store] [--force]
                  remove what provision added and nobody edited (from .marstown/manifest.json); the colony
                  database only with --remove-store and "yes" on standard input. Output is JSON.
                  Exit 0 all removed, 1 items kept, 2 refused (no manifest, or the project MarsTown remembers).
            From Windows PowerShell 5.1, pipe the report: it removes the double quotes inside a --json argument.

            Exit codes: 0 stored or answered, 1 report rejected (with reasons), 2 tool error (no git repository found,
            database locked or invalid, bad arguments).

            Report template ({{string.Join(" or ", ReportTemplate.Versions.Select(v => $"`template_version` {v}"))}}): one JSON object with only these fields.
              `template_version`  integer, required; accepted: {{string.Join(", ", ReportTemplate.Versions)}}
              `actor`             required: {{Quoted(ReportTemplate.Actors)}}
              `agent`             string, required, 1 to {{ReportTemplate.MaxAgentLength}} characters, not blank
              `kind`              required: {{Quoted(ReportTemplate.Kinds)}}
              `feature`           string, optional, 1 to {{ReportTemplate.MaxFeatureLength}} characters, not blank (a spec folder name)
              `place_type`        string, optional, 1 to {{ReportTemplate.MaxPlaceTypeLength}} characters, not blank (for example farm)
              `message`           string, optional, at most {{ReportTemplate.MaxMessageLength}} characters
              `detail`            object, optional
              Kind `spec_status` needs `feature` and `detail.status` ({{Quoted(ReportTemplate.SpecStatuses)}});
              `detail.changed_by` and `detail.changed_at` are optional strings.
              A report is at most {{ReportTemplate.MaxReportBytes}} bytes (UTF-8). The worktree and branch come from the
              current directory and the time from the store, never from the report.
              Example: {"template_version":1,"actor":"agent","agent":"Hodor","kind":"started","feature":"002-colony-store","message":"building"}

            Version 2 (`template_version` 2): the kinds above from `answer` on need it, and `detail` is checked.
            Other detail keys are kept as data. Version 1 reports keep a free detail.
              `bug_found`   `detail.count` (0 or more) and `detail.bugs`, exactly that many objects with
                            `detail.bugs[].id` (unique), `detail.bugs[].description`, optional `detail.bugs[].test`
                            and optional `detail.bugs[].priority` (1 high, 2 medium, 3 low; none is unknown)
              `question`    optional `detail.request` (a typed request such as `download`, not a desk question)
              `narration`   optional `detail.replaces_event_id` (an earlier event)
              `answer`      `detail.question_id` (an open desk question)
              `decision_request`  `detail.subject_kind` `merge`, `detail.subject` (the branch)
              `decision_acted`    `detail.decision_id` (an `approve` or `reject` not acted on)
              `test_result` `detail.source` (`agent`, `game`), `detail.outcome` (`ok`, `unreadable`: then empty results),
                            optional `detail.sol`, `detail.results` with `detail.results[].test`,
                            `detail.results[].result` (`red`, `green`), optional `detail.results[].bug` (only on red)
              `alien_closed` `detail.alien`, `detail.reason` `lost`
              `suggestion`, `finding`  `detail.id`, `detail.title`; finding optional `detail.needs_decision`
              `resolved`    `detail.ref` (the id it ends)
              `decision`    shape by the first key present:
                1 `detail.refused` true with `detail.action`, `detail.actor`, `detail.reason`, optional `detail.target`
                2 `detail.choice` `approve`, `reject`, `defer` (each with `detail.request_id`) or `back_to_draft`
                  (with `detail.subject`)
                3 `detail.type` `carol_list` (`detail.fingerprint`, `detail.items`) or `carol_approval`
                  (`detail.list_id`, `detail.remove_count`, `detail.overrides_rest_rule`)
                4 `detail.approval` `download` with `detail.download_id`
                5 `detail.state` `built` or `destroyed`, `detail.subject` `house` (with `detail.agent`) or `facility`,
                  `detail.action` `build-house`, `demolish-house`, `build-facility` or `demolish-facility`,
                  `detail.result` `done`
              First recorded wins: a second answer, approve or reject, or decision_acted is "already handled".
              Conventions (not checked): `progress` with `detail.red` or `detail.code_change`; `MarsTown` farm
              `progress` with `detail.event` `new_day_ok` or `new_day_failed`, `detail.sol`, `detail.reason`;
              Carol's `carol_sweep` with `detail.list_id`, `detail.removed`, `detail.failed`.
              Reserved names: `Commander`, `Watney`, `StatusSync`, `MarsTown`.

            Queries (marstown query, exactly one of):
              --on-feature <feature>        is anyone on this feature? "answer" is "on it" or "nobody"
              --in-worktree <path>          is anyone in this worktree?
              --view agents-now             the latest report of each agent
              --view on-feature             everyone on any feature
              --view in-worktree            everyone in any worktree
              --view spec-status [--status Draft|Planned]   the latest recorded status of each spec
              --view open-questions         desk questions with no answer
              --view pending-decisions      requests with no approve or reject ("deferred" after a defer)
              --view decisions              every developer choice with "actionable" and "acted_on"
              --view pending-actions        approve and reject choices not acted on
              --view subject-state          the latest state of each house and the facility
              --history [--agent <name>] [--worktree <path>] [--branch <name>] [--feature <feature>]
                        [--place-type <type>] [--kind <kind>] [--since <time>] [--until <time>]
                                            events oldest first; --since is inclusive, --until exclusive;
                                            times in ISO 8601, UTC when no offset is given
              Kinds {{Quoted(ReportTemplate.PresenceKinds)}} put an agent on a feature and in its worktree; `done` takes
              it off; a report older than settings.expiry_minutes (30 by default) no longer counts.
              Rows written under a newer template version are listed under "skipped".

            {{ColonyHelp.Text}}
            """;
    }
}
