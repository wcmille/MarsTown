using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Desk;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Composition.Tests;

/// <summary>One project folder's objects, built once for the game and the command line.</summary>
public sealed class ComposedFolderTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public ComposedFolderTests()
    {
        foreach (var folder in new[] { repo.MainPath, repo.OutsidePath })
        {
            Directory.CreateDirectory(Path.Combine(folder, "specs", "001-a"));
            File.WriteAllText(Path.Combine(folder, "specs", "001-a", "spec.md"), "# Feature Specification: A\n\n**Status**: Draft\n");
        }
    }

    public void Dispose() => repo.Dispose();

    private ComposedFolder Inside() => ComposedFolder.Open(repo.MainPath, clock, RepositoryLocator.Locate(repo.MainPath), main: null);

    private ComposedFolder Outside() => ComposedFolder.Open(repo.OutsidePath, clock, repository: null, main: null);

    [Fact]
    public void The_beacon_kinds_are_the_desks_three_then_xaviers_and_scrooges()
    {
        Assert.Equal(
            ["DraftSpecBeacon", "QuestionBeacon", "MergeBeacon", "XavierSuggestionBeaconKind", "ScroogeFindingBeaconKind"],
            Inside().Registry.Kinds.Select(k => k.GetType().Name));
    }

    [Fact]
    public void The_permission_table_has_003s_rows_and_the_desks()
    {
        var actions = Inside().Table.Actions.Select(a => a.Name).ToList();

        Assert.Contains("mark-planned", actions);
        Assert.Contains(DeskPermissions.AskQuestion, actions);
        Assert.Contains(DeskPermissions.ApproveMerge, actions);
    }

    [Fact]
    public void Inside_a_repository_presence_the_aliens_the_findings_and_the_desk_contribute_in_that_order()
    {
        var composed = Inside();

        Assert.Equal(["presence", "aliens", "workplaces", "desk"], composed.Contributors.Select(c => c.Name));
        Assert.Same(composed.Presence, composed.Contributors[0]);
        Assert.NotNull(composed.Store);
        Assert.NotNull(composed.Actions);
        Assert.NotNull(composed.Service);
        Assert.NotNull(composed.Sync());
    }

    [Fact]
    public void Outside_a_repository_only_the_desk_contributes_and_nothing_acts()
    {
        var composed = Outside();

        Assert.Equal(["desk"], composed.Contributors.Select(c => c.Name));
        Assert.Null(composed.Store);
        Assert.Null(composed.Reader);
        Assert.Null(composed.Writer);
        Assert.Null(composed.Actions);
        Assert.Null(composed.Service);
        Assert.Null(composed.Presence);
        Assert.Null(composed.Sync());
    }

    [Fact]
    public void The_colony_carries_every_contributors_section_and_building_it_writes_nothing()
    {
        var colony = JsonNode.Parse(ColonyJson.Write(Inside().Colony()))!;

        Assert.NotNull(colony["desk"]);
        Assert.NotNull(colony["presence_at"]);
        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void The_service_acts_through_the_desks_handlers()
    {
        var result = Inside().Service!.Act(new Colony.Permissions.ActionRequest(DeskPermissions.AskQuestion, "commander", null, "Why?", new JsonObject()));

        Assert.Equal("done", result.Status);
    }
}
