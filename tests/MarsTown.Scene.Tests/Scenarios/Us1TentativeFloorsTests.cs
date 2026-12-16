namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Task T043 (developer decision 2026-12-16, 003 T055): floors an agent reports done before the merge are tentative,
/// drawn as a dashed outline with no fill; merged tasks stay solid; the label shows done/total and the tentative count.
/// </summary>
public class Us1TentativeFloorsTests
{
    private const string Id = "building:004-map-ui-shell";

    [Fact]
    public void The_reader_takes_tasks_tentative_done_and_null_when_it_is_missing()
    {
        var view = ColonyReader.Read("""
            { "model_version": 1, "features": [
              { "id": "a", "tasks_done": 4, "tasks_remaining": 6, "tasks_tentative_done": 6 },
              { "id": "b", "tasks_done": 4, "tasks_remaining": 6, "tasks_tentative_done": null },
              { "id": "c", "tasks_done": 4, "tasks_remaining": 6 } ] }
            """);

        Assert.Equal([6, null, null], view.Features.Select(f => f.TasksTentativeDone));
    }

    [Fact]
    public void Tentative_floors_lie_between_the_solid_and_the_outline_floors_dashed_and_unfilled()
    {
        var scene = Build(done: 4, remaining: 6, tentative: 6);

        Assert.Equal(4 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_solid"));
        Assert.Equal(2 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_tentative"));
        Assert.Equal(4 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_outline"));
        Assert.All(Parts(scene, "floor_tentative"), p => Assert.True(p.Dashed && p.Fill == Fill.Outline));
        Assert.Equal(Bottom(scene, "floor_solid") - (4 * SceneBuilder.FloorHeight), Bottom(scene, "floor_tentative"));
    }

    [Fact]
    public void Floor_lines_of_tentative_floors_are_dashed_and_the_others_are_not()
    {
        var lines = Build(done: 4, remaining: 6, tentative: 7).Primitives.OfType<LinePrimitive>().Where(l => l.ObjectId == Id && l.Part == "floor_line").ToList();

        // Floors 1-9 have a line at their top: 1-4 solid, 5-7 tentative (lines at the tops of floors 5, 6 and 7), 8-9 outline.
        Assert.Equal(2 * 3, lines.Count(l => l.Dashed));
        Assert.Equal(2 * 9, lines.Count);
    }

    [Fact]
    public void The_label_shows_done_over_total_and_the_tentative_count_in_brackets()
    {
        Assert.Equal("004 Map · 4/10 tasks (6)", Label(Build(done: 4, remaining: 6, tentative: 6)));
    }

    [Fact]
    public void Without_a_tentative_count_the_building_and_label_are_drawn_as_before()
    {
        var plain = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(4, 6)] }, []);

        Assert.Equal(plain, Build(done: 4, remaining: 6, tentative: null));
        Assert.Empty(Parts(plain, "floor_tentative"));
        Assert.Equal("004 Map · 10 tasks", Label(plain));
    }

    [Fact]
    public void A_tentative_count_not_above_the_merged_count_is_ignored()
    {
        Assert.Equal(Build(done: 4, remaining: 6, tentative: null), Build(done: 4, remaining: 6, tentative: 4));
    }

    [Fact]
    public void When_every_remaining_task_is_tentative_there_is_no_outline_and_the_roof_is_dashed()
    {
        var scene = Build(done: 4, remaining: 6, tentative: 10);

        Assert.Empty(Parts(scene, "floor_outline"));
        Assert.Equal(6 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_tentative"));
        var roof = Assert.Single(Parts(scene, "roof"));
        Assert.True(roof.Dashed && roof.Fill == Fill.Outline);
    }

    [Fact]
    public void Above_thirty_tasks_the_tentative_part_is_scaled_like_the_solid_part()
    {
        var scene = Build(done: 10, remaining: 30, tentative: 20);

        Assert.Equal(7 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_solid"));
        Assert.Equal(8 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_tentative"));
        Assert.Equal(15 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_outline"));
    }

    [Fact]
    public void The_hover_name_carries_the_tentative_count_too()
    {
        Assert.Equal("004 Map · 4/10 tasks (6)", SceneBuilder.FullLabel(Feature(4, 6) with { TasksTentativeDone = 6 }));
    }

    private static FeatureView Feature(int done, int remaining) => new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", done, remaining, false, done / (double)(done + remaining));

    private static Scene Build(int done, int remaining, int? tentative) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(done, remaining) with { TasksTentativeDone = tentative }] }, []);

    private static List<PolygonPrimitive> Parts(Scene scene, string part) =>
        scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == Id && p.Part == part).ToList();

    private static int WallHeight(Scene scene, string part)
    {
        var wall = Parts(scene, part)[0];
        return wall.Points[0].Y - wall.Points[3].Y;
    }

    /// <summary>The lower left corner of a part's left wall.</summary>
    private static int Bottom(Scene scene, string part) => Parts(scene, part)[0].Points[0].Y;

    private static string Label(Scene scene) =>
        Assert.Single(scene.WithHover(Id).Primitives.OfType<TextPrimitive>(), t => t.ObjectId == Id && t.Part == "label").Text;
}
