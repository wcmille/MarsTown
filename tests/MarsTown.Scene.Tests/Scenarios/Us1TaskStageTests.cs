using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 1, FR-015 as amended 2026-12-16 (T056): without task tags, a feature with tasks and none done is told
/// from a plan-only feature by its drawing and its label: one outline floor per task with floor lines under an outline roof
/// and the task count, against the one-floor hologram box with no lines and no count.
/// </summary>
public class Us1TaskStageTests
{
    [Fact]
    public void Eight_tasks_none_done_and_a_plan_only_feature_differ_with_colors_ignored()
    {
        Assert.NotEqual(BodySignature(Build("annotated-hologram", "Draft", 0, 8)), BodySignature(Build("hologram", "Draft", 0, 0)));
    }

    [Fact]
    public void Eight_tasks_none_done_draw_eight_outline_floors_seven_line_pairs_and_a_roof()
    {
        var scene = Build("annotated-hologram", "Draft", 0, 8);

        Assert.Equal(8, FloorsOf(scene, "floor_outline"));
        Assert.Equal(14, Lines(scene, "floor_line").Count);
        Assert.Single(Polygons(scene, "roof"));
        Assert.Empty(Polygons(scene, "floor_hologram"));
    }

    [Fact]
    public void A_plan_only_feature_is_one_hologram_floor_with_no_floor_line()
    {
        var scene = Build("hologram", "Draft", 0, 0);

        Assert.Equal(1, FloorsOf(scene, "floor_hologram"));
        Assert.Empty(Lines(scene, "floor_line"));
        Assert.Empty(Polygons(scene, "roof"));
    }

    [Fact]
    public void The_label_of_a_feature_with_tasks_ends_in_the_count_and_a_plan_only_label_has_none()
    {
        Assert.EndsWith("8 tasks", Label(Build("annotated-hologram", "Draft", 0, 8)), StringComparison.Ordinal);
        Assert.Equal("001 A", Label(Build("hologram", "Draft", 0, 0)));
    }

    [Fact]
    public void With_exactly_one_task_the_two_bodies_have_the_same_ground_points_and_height_and_only_the_label_differs()
    {
        var one = Build("annotated-hologram", "Draft", 0, 1);
        var plan = Build("hologram", "Draft", 0, 0);

        Assert.Equal(Points(plan, "floor_hologram"), Points(one, "floor_outline").Concat(Points(one, "roof")).ToList());
        Assert.NotEqual(Label(one), Label(plan));
    }

    private static string Label(Scene scene) =>
        scene.Labels.OfType<TextPrimitive>().Single(t => t.ObjectId == Id && t.Part == "label").Text;

    private static List<Point2> Points(Scene scene, string part) => Polygons(scene, part).SelectMany(p => p.Points).ToList();
}
