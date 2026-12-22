namespace MarsTown.Scene.Tests.Perf;

/// <summary>The hover hit test runs on every mouse move, so its cost must not grow with the number of objects drawn.</summary>
public sealed class HoverAllocationTests
{
    private static readonly Rgba Gray = new(90, 90, 90);

    /// <summary>A ground tile under (5000, 5000), then <paramref name="plots"/> farm plots and their labels far from it.</summary>
    internal static Scene Farm(int plots)
    {
        List<Primitive> primitives = [new PolygonPrimitive("ground", "ground", "tile", Square(4000, 4000, 2000), Fill.Solid, Gray, Gray, false)];
        List<Primitive> labels = [];
        for (var i = 0; i < plots; i++)
        {
            var (x, y) = (20 * (i % 100), 20 * (i / 100));
            primitives.Add(new PolygonPrimitive($"farm:plot{i}", "farm", "plot", Square(x, y, 16), Fill.Solid, Gray, Gray, false));
            labels.Add(new TextPrimitive($"farm:plot{i}", "farm", "label", $"plot {i}", new Point2(x, y), 1, Gray));
        }

        return new Scene(1280, 720, [.. primitives], null) { Labels = [.. labels] };
    }

    internal static EquatableArray<Point2> Square(int left, int top, int size) =>
        [new(left, top), new(left + size, top), new(left + size, top + size), new(left, top + size)];

    [Fact]
    public void Object_at_over_empty_ground_allocates_a_constant_whatever_the_label_count()
    {
        var scene = Farm(2000);
        string? hit = "unset";

        var bytes = Allocations.Of(() => hit = Hover.ObjectAt(scene, new Point2(5000, 5000)));

        Assert.Null(hit);
        Assert.True(bytes <= 256, $"ObjectAt allocated {bytes} bytes over 2,000 plots");
    }

    [Fact]
    public void A_miss_reads_no_figure_of_the_colony()
    {
        var agents = new List<AgentView>();
        List<Primitive> figures = [];
        for (var i = 0; i < 30; i++)
        {
            var name = $"Agent{i}";
            agents.Add(new AgentView(name, null, "farm") { Presence = [new PresenceView("working", "sleeping", "farm", false, null, null) { WorktreePath = $"C:/w/{i}", Branch = "b" }] });
            figures.Add(new PolygonPrimitive($"agent:{name}:0", "agent", "body", Square(30 * i, 0, 20), Fill.Solid, Gray, Gray, false));
        }

        var view = new ColonyView(1, [], agents, [], [], null);
        var scene = new Scene(1280, 720, [.. figures], null);
        string? hit = "unset";

        var bytes = Allocations.Of(() => hit = Hover.At(scene, view, new Point2(5000, 5000)));

        Assert.Null(hit);
        Assert.Equal("Agent3 · b · C:/w/3", Hover.At(scene, view, new Point2(95, 5)));
        Assert.True(bytes <= 64, $"a miss over 30 figures allocated {bytes} bytes");
    }

    [Fact]
    public void Object_at_over_a_plot_still_finds_it()
    {
        var scene = Farm(2000);

        Assert.Equal("farm:plot101", Hover.ObjectAt(scene, new Point2(28, 28)));
    }
}
