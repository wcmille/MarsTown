using MarsTown.Scene.Tests.Scenarios;

namespace MarsTown.Scene.Tests;

/// <summary>
/// 009 T030 and T053 (FR-009, SC-004): open, wounded, dead and closed aliens differ in shape, fill or outline, not by
/// color. A signature keeps each primitive's type, fill, dash, text and points relative to the alien's slot, and drops
/// colors and part names; the four states must give four signatures, the same in every site.
/// </summary>
public class AlienNotByColorAloneTests
{
    private static readonly string[] States = ["open", "wounded", "dead", "closed"];

    internal static string Signature(Scene scene, string objectId, Point2 origin) => string.Join(
        ';',
        scene.Primitives.Where(p => p.ObjectId == objectId).Select(p => p switch
        {
            PolygonPrimitive polygon => $"polygon {polygon.Fill} {polygon.Dashed} {string.Join(' ', polygon.Points.Select(q => $"{q.X - origin.X},{q.Y - origin.Y}"))}",
            LinePrimitive line => $"line {line.Dashed} {line.Faint} {line.From.X - origin.X},{line.From.Y - origin.Y} {line.To.X - origin.X},{line.To.Y - origin.Y}",
            TextPrimitive text => $"text {text.Text} {text.Position.X - origin.X},{text.Position.Y - origin.Y}",
            _ => p.GetType().Name,
        }));

    [Fact]
    public void The_four_states_give_four_signatures_in_each_of_two_sites_and_the_same_ones_in_both()
    {
        var shapes = States.Select((s, i) => AlienSiteTests.Shape($"a{i}", s, i)).ToArray();
        var second = States.Select((s, i) => AlienSiteTests.Shape($"b{i}", s, i, worktree: "C:/work/b")).ToArray();
        var scene = SceneBuilder.Build(AlienSiteTests.With(sites: [AlienSiteTests.Site(0, "home", 4, shapes), AlienSiteTests.Site(1, "home", 4, second)]), []);

        var one = States.Select((_, i) => Signature(scene, $"alien:a{i}", SceneBuilder.AlienSlotSpot(0, i))).ToList();
        var two = States.Select((_, i) => Signature(scene, $"alien:b{i}", SceneBuilder.AlienSlotSpot(1, i))).ToList();

        Assert.Equal(4, one.Distinct().Count());
        Assert.All(one, s => Assert.NotEqual(string.Empty, s));
        Assert.Equal(one, two);
    }

    /// <summary>018 T013 (US1 sc.6, FR-008): triage adds size only; the states still differ by shape at every priority.</summary>
    [Theory]
    [InlineData("high")]
    [InlineData("medium")]
    [InlineData("low")]
    [InlineData("unknown")]
    public void At_each_priority_the_four_states_give_four_signatures(string priority)
    {
        var shapes = States.Select((s, i) => AlienSiteTests.Shape($"a{i}", s, i) with { Priority = priority }).ToArray();
        var scene = SceneBuilder.Build(AlienSiteTests.With(sites: AlienSiteTests.Site(0, "home", 4, shapes)), []);

        var signatures = States.Select((_, i) => Signature(scene, $"alien:a{i}", SceneBuilder.AlienSlotSpot(0, i))).ToList();

        Assert.Equal(4, signatures.Distinct().Count());
    }

    /// <summary>018 T013 (US1 sc.6): high, normal and low differ in the color-free signature, so by size alone; medium and unknown are the same size.</summary>
    [Theory]
    [InlineData("open")]
    [InlineData("wounded")]
    [InlineData("dead")]
    [InlineData("closed")]
    public void High_normal_and_low_differ_without_color(string state)
    {
        string Of(string priority)
        {
            var scene = SceneBuilder.Build(AlienSiteTests.With(sites: AlienSiteTests.Site(0, "home", 1, AlienSiteTests.Shape("x", state, 0) with { Priority = priority })), []);
            return Signature(scene, "alien:x", SceneBuilder.AlienSlotSpot(0, 0));
        }

        var (high, medium, low, unknown) = (Of("high"), Of("medium"), Of("low"), Of("unknown"));

        Assert.Equal(3, new[] { high, medium, low }.Distinct().Count());
        Assert.Equal(medium, unknown);
    }
}
