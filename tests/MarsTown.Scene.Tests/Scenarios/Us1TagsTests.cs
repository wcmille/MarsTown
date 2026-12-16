using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 012 User Story 1 (T007): an annotated hologram carries task tags T1 and T2 (FR-015, research R11).</summary>
public class Us1TagsTests
{
    [Fact]
    public void Sc3_tasks_with_none_done_draw_tags_T1_and_T2_in_boxes_on_the_left_wall_at_the_two_lowest_floors()
    {
        var scene = Build("annotated-hologram", "Draft", 0, 8);
        var ground = Diamond(0);

        Assert.Equal(["T1", "T2"], Tags(scene).Select(t => t.Text));
        var boxes = Polygons(scene, "task_tag_box");
        Assert.Equal(2, boxes.Count);
        Assert.All(boxes, b => Assert.Equal(Fill.Solid, b.Fill));
        for (var i = 0; i < 2; i++)
        {
            var box = boxes[i];
            var center = new Point2((box.Points.Min(p => p.X) + box.Points.Max(p => p.X)) / 2, (box.Points.Min(p => p.Y) + box.Points.Max(p => p.Y)) / 2);
            Assert.InRange(center.X, ground[3].X, ground[2].X);
            Assert.InRange(center.Y, ground[3].Y - (8 * SceneBuilder.FloorHeight), ground[2].Y);
        }

        Assert.True(Center(boxes[0]).Y > Center(boxes[1]).Y, "T1 is below T2");
    }

    [Fact]
    public void A_single_task_draws_one_tag()
    {
        Assert.Equal(["T1"], Tags(Build("annotated-hologram", "Draft", 0, 1)).Select(t => t.Text));
    }

    [Theory]
    [InlineData(1, 7)]
    [InlineData(0, 0)]
    [InlineData(8, 0)]
    public void With_a_task_done_or_without_tasks_there_are_no_tags(int done, int remaining)
    {
        var scene = Build("solid", "Draft", done, remaining);

        Assert.DoesNotContain(Parts(scene), p => p is "task_tag" or "task_tag_box");
    }

    private static List<TextPrimitive> Tags(Scene scene) =>
        scene.Primitives.OfType<TextPrimitive>().Where(t => t.ObjectId == Id && t.Part == "task_tag").ToList();

    private static Point2 Center(PolygonPrimitive p) =>
        new((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2);
}
