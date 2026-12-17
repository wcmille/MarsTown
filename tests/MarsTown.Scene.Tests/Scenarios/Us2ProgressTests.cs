namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 004 User Story 2: read progress at a glance (FR-003, FR-004). Floors: 4 px per task, capped at 30 floors; above 30
/// tasks the solid part is 30 x done / total floors, rounded down (docs/mockups/README.md decisions).
/// </summary>
public class Us2ProgressTests
{
    private const string Id = "building:004-map-ui-shell";

    [Fact]
    public void Sc1_ten_tasks_with_four_done_give_four_solid_floors_six_outline_floors_and_40_percent()
    {
        var scene = Build(done: 4, remaining: 6, progress: 0.4);

        Assert.Equal(4 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_solid"));
        Assert.Equal(6 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_outline"));
        Assert.All(Parts(scene, "floor_outline"), p => Assert.Equal(Fill.Outline, p.Fill));
        Assert.All(Parts(scene, "floor_solid"), p => Assert.Equal(Fill.Solid, p.Fill));
        Assert.Equal("40%", Text(scene, "progress_text"));
        Assert.Equal(16, FillWidth(scene));
    }

    [Fact]
    public void Sc1_each_floor_but_the_top_has_a_faint_line_on_both_walls()
    {
        var lines = Build(done: 4, remaining: 6, progress: 0.4).Primitives.OfType<LinePrimitive>().Where(l => l.ObjectId == Id && l.Part == "floor_line").ToList();

        Assert.Equal(2 * 9, lines.Count);
        Assert.All(lines, l => Assert.True(l.Faint));
    }

    [Fact]
    public void Sc2_no_tasks_give_the_placeholder_height_and_an_empty_bar()
    {
        var scene = Build(done: 0, remaining: 0, progress: 0, placeholder: true);

        Assert.Empty(Parts(scene, "floor_solid"));
        Assert.Empty(Parts(scene, "floor_outline"));
        // Spec 012 (T009): the placeholder of a feature with no tasks and a stage other than blueprint is the hologram box.
        Assert.Equal(SceneBuilder.PlaceholderFloors * SceneBuilder.FloorHeight, WallHeight(scene, "floor_hologram"));
        Assert.Empty(Parts(scene, "progress_fill"));
        Assert.Single(Parts(scene, "progress_bar"));
        Assert.Equal("0%", Text(scene, "progress_text"));
    }

    [Fact]
    public void Sc3_all_tasks_done_give_a_full_bar_and_no_outline()
    {
        var scene = Build(done: 10, remaining: 0, progress: 1.0);

        Assert.Equal(10 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_solid"));
        Assert.Empty(Parts(scene, "floor_outline"));
        Assert.Equal(Fill.Solid, Assert.Single(Parts(scene, "roof")).Fill);
        Assert.Equal(SceneBuilder.ProgressBarWidth, FillWidth(scene));
        Assert.Equal("100%", Text(scene, "progress_text"));
        Assert.DoesNotContain(scene.Primitives, p => p.Part is "progress_bar" or "progress_fill" or "progress_text");
    }

    [Fact]
    public void Sc4_forty_tasks_with_ten_done_give_thirty_floors_a_label_of_40_tasks_and_25_percent()
    {
        var scene = Build(done: 10, remaining: 30, progress: 0.25);

        var tile = Layout.BuildingTile(0);
        // 012 US6: the roof stands on the body, inset 1/4 tile (8 px lower at the top corner); the height is unchanged.
        Assert.Equal(Layout.BuildingBody(tile)[0].Y - (30 * SceneBuilder.FloorHeight), Assert.Single(Parts(scene, "roof")).Points.Min(p => p.Y));
        Assert.Equal("004 Map, UI Shell and Watney's Data Core · 40 tasks", Text(scene, "label"));
        Assert.Equal("25%", Text(scene, "progress_text"));
    }

    [Fact]
    public void Sc4_above_thirty_tasks_the_solid_part_is_scaled_and_rounded_down()
    {
        var scene = Build(done: 10, remaining: 30, progress: 0.25);

        Assert.Equal(7 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_solid"));
        Assert.Equal(23 * SceneBuilder.FloorHeight, WallHeight(scene, "floor_outline"));
    }

    [Fact]
    public void The_bar_draws_the_progress_from_the_model_even_when_it_disagrees_with_the_counts()
    {
        var scene = Build(done: 4, remaining: 6, progress: 0.9);

        Assert.Equal("90%", Text(scene, "progress_text"));
        Assert.Equal(36, FillWidth(scene));
    }

    [Fact]
    public void A_label_counts_one_task_in_the_singular()
    {
        Assert.EndsWith("· 1 task", Text(Build(done: 0, remaining: 1, progress: 0), "label"), StringComparison.Ordinal);
    }

    private static Scene Build(int done, int remaining, double progress, bool placeholder = false) =>
        SceneBuilder.Build(ColonyView.Empty with
        {
            Features = [new FeatureView("004-map-ui-shell", 4, "Map, UI Shell and Watney's Data Core", "Draft", true, "solid", done, remaining, placeholder, progress)],
        });

    /// <summary>The building's parts as drawn with the mouse over it: a full bar and the label show only then (FR-020, FR-028).</summary>
    private static List<PolygonPrimitive> Parts(Scene scene, string part) =>
        scene.WithHover(Id).Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == Id && p.Part == part).ToList();

    /// <summary>The height of a part's first polygon, its left wall: lower left corner minus upper left corner.</summary>
    private static int WallHeight(Scene scene, string part)
    {
        var wall = Parts(scene, part)[0];
        return wall.Points[0].Y - wall.Points[3].Y;
    }

    private static int FillWidth(Scene scene)
    {
        var fill = Assert.Single(Parts(scene, "progress_fill"));
        return fill.Points.Max(p => p.X) - fill.Points.Min(p => p.X);
    }

    private static string Text(Scene scene, string part) =>
        Assert.Single(scene.WithHover(Id).Primitives.OfType<TextPrimitive>(), t => t.ObjectId == Id && t.Part == part).Text;
}
