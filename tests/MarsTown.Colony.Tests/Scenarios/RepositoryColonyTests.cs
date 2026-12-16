using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T034, SC-005: the colony of this repository, derived read-only.</summary>
public sealed class RepositoryColonyTests
{
    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !(Directory.Exists(Path.Combine(dir.FullName, "specs")) && Directory.Exists(Path.Combine(dir.FullName, ".claude", "agents"))))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repository root not found");
    }

    [Fact]
    public void The_repository_has_a_building_per_spec_folder_and_a_house_per_agent_file_with_its_listed_workplaces()
    {
        var root = RepositoryRoot();

        var colony = ColonyOpener.Open(root, store: null);

        var specs = Directory.EnumerateDirectories(Path.Combine(root, "specs")).Select(Path.GetFileName).Order(StringComparer.Ordinal);
        Assert.Equal(specs, colony.Objects.Where(o => o.Kind == "building").Select(o => o.Id["building:".Length..]).Order(StringComparer.Ordinal));
        var agents = Directory.EnumerateFiles(Path.Combine(root, ".claude", "agents"), "*.md").Select(f => $"house:{Path.GetFileNameWithoutExtension(f)}").Order(StringComparer.Ordinal);
        Assert.Equal(agents, colony.Objects.Where(o => o.Kind == "house").Select(o => o.Id).Order(StringComparer.Ordinal));
        var listed = AgentFileReader.ReadWorkplaces(root);
        Assert.All(colony.Agents.Where(a => listed.ContainsKey(a.Name.ToLowerInvariant())),
            a => Assert.Equal(listed[a.Name.ToLowerInvariant()], a.WorkplaceTypes));
        Assert.Equal(["construction-site"], colony.Agents.Single(a => a.Name == "Hodor").WorkplaceTypes);
    }

    [Fact]
    public void Every_status_line_in_this_repository_is_recognized()
    {
        var colony = ColonyOpener.Open(RepositoryRoot(), store: null);

        Assert.DoesNotContain(colony.Warnings, w => w.Code is "status-unrecognized" or "status-missing");
    }
}
