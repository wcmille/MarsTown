namespace MarsTown.Scene.Tests.Bva;

public sealed class BannerWidthTests
{
    // Boundary: the refusal banner (scale-2 text) in the smallest window the game allows, 640 by 480
    // (MapSession.MinimumSize). FR-026 and the resize edge case: "the banner and tooltip stay inside the window".
    [Fact]
    public void The_refusal_banner_stays_inside_the_smallest_window()
    {
        var view = ColonyReader.Read("""{ "model_version": 2 }""");

        var scene = SceneBuilder.Build(view, [], new SceneSize(640, 480));

        var box = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "banner_box");
        Assert.InRange(box.Points.Min(p => p.X), 0, 640);
        Assert.InRange(box.Points.Max(p => p.X), 0, 640);
    }
}
