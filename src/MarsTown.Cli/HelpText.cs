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
            From Windows PowerShell 5.1, pipe the report: it removes the double quotes inside a --json argument.

            Exit codes: 0 stored or answered, 1 report rejected (with reasons), 2 tool error (no git repository found,
            database locked or invalid, bad arguments).

            Report template (`template_version` {{string.Join(", ", ReportTemplate.Versions)}}): one JSON object with only these fields.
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

            Queries (marstown query, exactly one of):
              --on-feature <feature>        is anyone on this feature? "answer" is "on it" or "nobody"
              --in-worktree <path>          is anyone in this worktree?
              --view agents-now             the latest report of each agent
              --view on-feature             everyone on any feature
              --view in-worktree            everyone in any worktree
              --view spec-status [--status Draft|Planned]   the latest recorded status of each spec
              --history [--agent <name>] [--worktree <path>] [--branch <name>] [--feature <feature>]
                        [--place-type <type>] [--since <time>] [--until <time>]
                                            events oldest first; --since is inclusive, --until exclusive;
                                            times in ISO 8601, UTC when no offset is given
              Kinds {{Quoted(ReportTemplate.PresenceKinds)}} put an agent on a feature and in its worktree; `done` takes
              it off; a report older than settings.expiry_minutes (30 by default) no longer counts.
              Rows written under a newer template version are listed under "skipped".

            {{ColonyHelp.Text}}
            """;
    }
}
