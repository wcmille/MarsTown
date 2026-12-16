using System.Text.RegularExpressions;
using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests;

/// <summary>Spec 001 User Story 5: the constitution says the Markdown is definitive (FR-013, SC-005).</summary>
public sealed partial class ConstitutionTests
{
    private static readonly string ConstitutionFile = Path.Combine(RepositoryPaths.Root(), ".specify", "memory", "constitution.md");

    [Fact]
    public void US5_sc1_the_constitution_has_the_markdown_is_definitive_line_version_1_1_0_or_later_and_an_amended_date()
    {
        Assert.Empty(Problems(File.ReadAllText(ConstitutionFile)));
    }

    [Fact]
    public void The_constitution_test_fails_on_a_copy_without_the_line()
    {
        var text = File.ReadAllText(ConstitutionFile);
        var copy = Path.Combine(Path.GetTempPath(), "marstown-tests", "constitution-" + Guid.NewGuid().ToString("N") + ".md");
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        try
        {
            File.WriteAllText(copy, DefinitiveLine().Replace(text, string.Empty));

            Assert.Contains(MissingLine, Problems(File.ReadAllText(copy)));
        }
        finally
        {
            File.Delete(copy);
        }
    }

    [Theory]
    [InlineData("**Version**: 1.0.0 | **Ratified**: 2026-12-15 | **Last Amended**: 2026-12-16", "version 1.0.0 is below 1.1.0")]
    [InlineData("**Version**: 1.1.0 | **Ratified**: 2026-12-15", "no Last Amended date")]
    [InlineData("no version line", "no version")]
    public void The_constitution_test_fails_on_an_old_version_or_a_missing_date(string footer, string problem)
    {
        var text = File.ReadAllText(ConstitutionFile);

        Assert.Contains(problem, Problems(VersionLine().Replace(text, footer)));
    }

    private const string MissingLine = "no line saying the Markdown trees are definitive and the HTML mirror and specs follow them";

    private static List<string> Problems(string constitution)
    {
        var problems = new List<string>();
        if (!DefinitiveLine().IsMatch(constitution))
        {
            problems.Add(MissingLine);
        }

        var version = VersionLine().Match(constitution);
        if (!version.Success)
        {
            problems.Add("no version");
            return problems;
        }

        var number = Version.Parse(version.Groups[1].Value);
        if (number < new Version(1, 1, 0))
        {
            problems.Add($"version {number} is below 1.1.0");
        }

        if (!AmendedDate().IsMatch(version.Value))
        {
            problems.Add("no Last Amended date");
        }

        return problems;
    }


    [GeneratedRegex(@"The Markdown documentation trees under `docs/`[^\n]*are the definitive description[^\n]*\. Their generated HTML mirrors and the specs follow them\.")]
    private static partial Regex DefinitiveLine();

    [GeneratedRegex(@"^\*\*Version\*\*: (\d+\.\d+\.\d+)[^\n]*$", RegexOptions.Multiline)]
    private static partial Regex VersionLine();

    [GeneratedRegex(@"\*\*Last Amended\*\*: \d{4}-\d{2}-\d{2}")]
    private static partial Regex AmendedDate();
}
