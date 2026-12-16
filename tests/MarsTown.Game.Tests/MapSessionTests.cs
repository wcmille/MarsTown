using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Task T038: the window's state. The scene is rebuilt from the latest colony JSON every 2 seconds and on focus (FR-001).</summary>
public sealed class MapSessionTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-session-" + Guid.NewGuid().ToString("N"));
    private string colony = Fixture("three-specs.json");
    private int reads;

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_first_update_builds_the_scene_from_the_source()
    {
        var session = NewSession();

        Assert.True(session.Update(TimeSpan.Zero, focused: false));
        Assert.Equal(SceneBuilder.Build(ColonyReader.Read(colony)), session.Scene);
    }

    [Fact]
    public void The_scene_is_rebuilt_every_two_seconds_and_follows_the_source()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        colony = Fixture("progress.json");

        Assert.False(session.Update(TimeSpan.FromSeconds(1.9), focused: false));
        Assert.Equal(SceneBuilder.Build(ColonyReader.Read(Fixture("three-specs.json"))), session.Scene);
        Assert.True(session.Update(TimeSpan.FromSeconds(2), focused: false));
        Assert.Equal(SceneBuilder.Build(ColonyReader.Read(colony)), session.Scene);
        Assert.Equal(2, reads);
    }

    [Fact]
    public void Gaining_focus_rebuilds_at_once()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        Assert.True(session.Update(TimeSpan.FromSeconds(0.5), focused: true));
    }

    [Fact]
    public void Arrow_keys_and_the_wheel_move_the_camera()
    {
        var session = NewSession();

        session.Key(Direction.Left);
        session.Wheel(2);

        Assert.Equal(new Camera(Camera.PanStep, 0, 1.2), session.Camera);
    }

    [Fact]
    public void Hover_looks_through_the_camera()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.Key(Direction.Left);
        var tile = Layout.BuildingTile(0);
        var world = Layout.Project(tile.X + 1, tile.Y + 1);

        Assert.Equal("001 Alpha", session.HoverAt(session.Camera.ToScreen(world)));
        Assert.Null(session.HoverAt(new Point2(2, 2)));
    }

    [Fact]
    public void A_folder_without_specs_shows_the_plain_message_and_is_left_unchanged()
    {
        Directory.CreateDirectory(folder);
        var before = Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories);

        var session = MapSession.ForFolder(folder);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.Equal(FolderCheck.NotAProjectFolder, session.Scene.Banner);
        Assert.Equal(before, Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories));
    }

    private MapSession NewSession() => new(() =>
    {
        reads++;
        return new ColonySnapshot(colony, "");
    });

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
