using System.Globalization;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests;

/// <summary>
/// SC-006 and FR-004: the template documentation and the command help name every field, kind, actor, status and
/// limit the validator applies, and every query option, so an agent needs no other reading.
/// </summary>
public sealed class TemplateDocumentationTests
{
    public const string DocumentPath = "docs/colony-report-template.md";

    public static TheoryData<string> Sources => new() { "document", "marstown --help", "marstown report --help", "marstown query --help" };

    public static IEnumerable<string> TemplateTerms =>
        ReportTemplate.Fields.Concat(ReportTemplate.Kinds).Concat(ReportTemplate.Actors).Concat(ReportTemplate.SpecStatuses)
            .Concat(["detail.status", "detail.changed_by", "detail.changed_at"])
            .Select(t => $"`{t}`")
            .Concat(new[]
            {
                ReportTemplate.MaxReportBytes, ReportTemplate.MaxAgentLength, ReportTemplate.MaxFeatureLength,
                ReportTemplate.MaxPlaceTypeLength, ReportTemplate.MaxMessageLength,
            }.Select(n => n.ToString(CultureInfo.InvariantCulture)))
            .Concat(ReportTemplate.Versions.Select(v => $"`template_version` {v}"));

    public static readonly string[] QueryTerms =
    [
        "--on-feature", "--in-worktree", "--view", "agents-now", "on-feature", "in-worktree", "spec-status", "--status",
        "--history", "--agent", "--worktree", "--branch", "--feature", "--place-type", "--since", "--until",
    ];

    [Theory]
    [MemberData(nameof(Sources))]
    public void Every_template_term_and_limit_is_named(string source)
    {
        var text = Text(source);

        var missing = TemplateTerms.Where(t => !text.Contains(t, StringComparison.Ordinal)).ToList();

        Assert.Empty(missing);
    }

    [Theory]
    [InlineData("document")]
    [InlineData("marstown --help")]
    [InlineData("marstown query --help")]
    public void Every_query_option_and_view_is_named(string source)
    {
        var text = Text(source);

        var missing = QueryTerms.Where(t => !text.Contains(t, StringComparison.Ordinal)).ToList();

        Assert.Empty(missing);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("report", "--help")]
    [InlineData("query", "--help")]
    [InlineData("-h")]
    public void Help_is_text_on_standard_output_with_exit_0_and_names_the_exit_codes(params string[] args)
    {
        var outcome = Command.Run(Path.GetTempPath(), new TestClock(), null, args);

        Assert.Equal(0, outcome.Exit);
        Assert.StartsWith("marstown", outcome.Text, StringComparison.Ordinal);
        Assert.Contains("Exit codes: 0", outcome.Text, StringComparison.Ordinal);
    }

    private static string Text(string source) => source switch
    {
        "document" => File.ReadAllText(RepoFiles.PathOf(DocumentPath)),
        _ => Command.Run(Path.GetTempPath(), new TestClock(), null, [.. source.Split(' ').Skip(1)]).Text,
    };
}
