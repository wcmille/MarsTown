using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// Pins how a resize moves the camera (US11 sc.3): the middle of the map area, the window above the 68 px ticker
/// strip, stays at the middle. The session keeps its own copy of the map area's rectangle until it is merged.
/// </summary>
public sealed class MapAreaResizePinTests
{
    private static MapSession Session() => new(() => new ColonySnapshot("", ""));

    [Fact]
    public void Growing_the_window_moves_the_camera_by_the_shift_of_the_map_areas_middle()
    {
        var session = Session();

        session.Resize(1920, 1080);

        Assert.Equal(new Camera(320, 180, 1), session.Camera);
    }

    [Fact]
    public void Odd_sizes_round_the_middle_down_on_each_axis()
    {
        var session = Session();
        session.Resize(1920, 1080);

        session.Resize(641, 481);

        Assert.Equal(new Camera(-320, -120, 1), session.Camera);
    }

    [Fact]
    public void A_portrait_window_moves_the_middle_left_and_down()
    {
        var session = Session();

        session.Resize(1080, 1920);

        Assert.Equal(new Camera(-100, 600, 1), session.Camera);
    }
}
