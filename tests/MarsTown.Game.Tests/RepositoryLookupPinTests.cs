using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Farm.Sols;
using MarsTown.Game.Desk;
using MarsTown.Projects.Provisioning;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests;

/// <summary>
/// Pins what each place that looks up a folder's repository does outside one, before they share the lookup: the
/// provisioning probe answers null, the main checkout is the folder itself, the folder source has no presence, the colony
/// query reads no store, and the desk's beacons have no actions. Inside a repository each uses it.
/// </summary>
public sealed class RepositoryLookupPinTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public RepositoryLookupPinTests()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs"));
        Directory.CreateDirectory(Path.Combine(repo.OutsidePath, "specs"));
    }

    public void Dispose() => repo.Dispose();

    private static string Full(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private string[] QueryWarnings(string root)
    {
        using var output = new StringWriter();
        Assert.Equal(0, MarsTownCommand.Run(["query", "colony", "--root", root], new StringReader(string.Empty), output, repo.Root, clock));
        return [.. JsonNode.Parse(output.ToString())!["colony"]!["warnings"]!.AsArray().Select(w => (string)w!["code"]!)];
    }

    [Fact]
    public void The_provisioning_probe_answers_null_outside_a_repository_and_the_worktree_inside()
    {
        var probe = new GitRepositoryProbe();

        Assert.Null(probe.Locate(repo.OutsidePath));
        Assert.Equal(Full(repo.MainPath), Full(probe.Locate(repo.MainPath)!.WorktreePath));
    }

    [Fact]
    public void The_main_checkout_is_the_folder_itself_outside_a_repository_and_the_main_folder_from_a_worktree()
    {
        var worktree = repo.AddWorktree("side", "side");

        Assert.Equal(repo.OutsidePath, MainCheckout.Root(repo.OutsidePath));
        Assert.Equal(Full(repo.MainPath), Full(MainCheckout.Root(worktree)));
    }

    [Fact]
    public void The_folder_source_has_presence_only_inside_a_repository()
    {
        Assert.False(new FolderSource(repo.OutsidePath, clock).HasPresence);
        Assert.True(new FolderSource(repo.MainPath, clock).HasPresence);
    }

    [Fact]
    public void The_colony_query_reads_the_store_only_inside_a_repository()
    {
        Assert.Contains("store-missing", QueryWarnings(repo.MainPath));
        var stored = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock)
            .Report("""{"template_version":1,"actor":"agent","agent":"Hodor","kind":"started"}""");
        Assert.IsType<ReportStored>(stored);

        var inside = QueryWarnings(repo.MainPath);
        var outside = QueryWarnings(repo.OutsidePath);

        Assert.DoesNotContain("store-missing", inside);
        Assert.DoesNotContain("not-a-git-repository", inside);
        Assert.Equal(["not-a-git-repository"], outside);
    }

    [Fact]
    public void The_beacons_of_a_project_folder_outside_a_repository_have_no_actions()
    {
        var beacons = BeaconController.ForFolder(repo.OutsidePath, clock);

        Assert.NotNull(beacons);
        Assert.Null(typeof(BeaconController).GetField("actions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(beacons));
        Assert.NotNull(typeof(BeaconController).GetField("actions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(BeaconController.ForFolder(repo.MainPath, clock)));
    }

    [Fact]
    public void The_parts_of_a_project_folder_locate_its_repository_so_the_beacons_have_actions()
    {
        var actions = typeof(BeaconController).GetField("actions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        Assert.NotNull(actions.GetValue(ProjectParts.For(repo.MainPath, clock).Beacons));
        Assert.Null(ProjectParts.For(Directory.CreateDirectory(Path.Combine(repo.MainPath, "src")).FullName, clock).Beacons);
    }
}
