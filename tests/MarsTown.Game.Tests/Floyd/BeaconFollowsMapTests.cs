using System.Text.Json.Nodes;
using MarsTown.Desk;
using MarsTown.Game.Desk;
using MarsTown.Game.Tests.Desk;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Floyd;

/// <summary>
/// The map reads the whole colony, desk section included, every two seconds; an open panel that follows the map takes
/// its periodic refresh from the map's read instead of deriving the colony a second time. Opening and actions still
/// read the folder at once.
/// </summary>
public sealed class BeaconFollowsMapTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public BeaconFollowsMapTests()
    {
        var dir = Path.Combine(repo.MainPath, "specs", "004-map");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "spec.md"), "# Feature Specification: 004-map\n\n**Status**: Draft\n");
    }

    public void Dispose() => repo.Dispose();

    private ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private void Merge(string branch) => Store.Report(new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = "Picard",
        ["kind"] = "decision_request",
        ["detail"] = new JsonObject { ["subject_kind"] = "merge", ["subject"] = branch },
    }.ToJsonString());

    [Fact]
    public void The_periodic_refresh_takes_the_desk_from_the_maps_read_without_reading_the_folder()
    {
        var map = MapSession.ForFolder(repo.MainPath, clock);
        map.Update(TimeSpan.Zero, focused: true);
        var reads = 0;
        var controller = new BeaconController(
            () =>
            {
                reads++;
                return DeskView.Section(Composition.ComposedFolder.BeaconsOf(), DeskContext.Open(repo.MainPath, Store));
            },
            actions: null);
        controller.Follow(map);
        controller.Click(map.Scene, map.Camera, BeaconControllerTests.ColonyCenter(map.Scene), map.Size);
        controller.Update(TimeSpan.Zero);
        Merge("hodor/005-presence");

        controller.Update(TimeSpan.FromSeconds(2));
        Assert.Equal(1, reads);
        Assert.DoesNotContain(controller.Panel(map.Size).Primitives, p => p.ObjectId == "strip:merge");
        map.Update(TimeSpan.FromSeconds(2), focused: false);
        controller.Update(TimeSpan.FromSeconds(4));

        Assert.Contains(controller.Panel(map.Size).Primitives, p => p.ObjectId == "strip:merge");
        Assert.Equal(1, reads);
    }
}
