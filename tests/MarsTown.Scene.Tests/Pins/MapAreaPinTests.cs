namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins the map area of a scene, the part of the window above the 68 px ticker strip (US11), before the game
/// session's copy of the rectangle is merged into it.
/// </summary>
public class MapAreaPinTests
{
    [Theory]
    [InlineData(1280, 720, 652)]
    [InlineData(640, 480, 412)]
    [InlineData(1921, 1081, 1013)]
    [InlineData(1080, 1920, 1852)]
    public void The_map_area_is_the_scene_above_the_ticker_strip(int width, int height, int bottom)
    {
        Assert.Equal(new Bounds(0, 0, width, bottom), new Scene(width, height, [], null).MapArea);
    }
}
