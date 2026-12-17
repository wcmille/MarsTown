using MarsTown.Scene.Tests.Scenarios;

namespace MarsTown.Scene.Tests;

/// <summary>
/// 006 T047 (FR-020, 004 FR-016): with colors and positions removed, the six beacon shapes and the focus ring still
/// give different primitive signatures; a beacon is never told apart by its color alone.
/// </summary>
public sealed class BeaconNotByColorTests
{
    private static readonly string[] Kinds = ["draft-spec", "question", "merge", "scrooge-finding", "xavier-suggestion", "carol-list"];

    /// <summary>A beacon's parts with the shape's corners relative to its box, and no color.</summary>
    private static string Signature(Scene scene, string kind) => string.Join(
        ';',
        scene.Primitives.Where(p => p.ObjectId == "beacon:" + kind && p.Part != "beacon_stem").Select(p => p switch
        {
            PolygonPrimitive polygon => $"polygon {polygon.Part} {polygon.Fill} {polygon.Dashed} " + string.Join(
                ' ',
                polygon.Points.Select(q => $"{q.X - polygon.Points.Min(r => r.X)},{q.Y - polygon.Points.Min(r => r.Y)}")),
            TextPrimitive text => $"text {text.Part}",
            _ => p.Part,
        }));

    [Fact]
    public void The_six_kinds_have_six_different_shapes_without_their_colors()
    {
        var scene = SceneBuilder.Build(BeaconLayerTests.Fixture() with { Beacons = [.. Kinds.Select(k => BeaconLayerTests.B(k, 1))] });

        Assert.Equal(Kinds.Length, Kinds.Select(k => Signature(scene, k)).Distinct().Count());
    }

    [Fact]
    public void A_focused_beacon_differs_from_the_same_beacon_unfocused_without_color()
    {
        var scene = SceneBuilder.Build(BeaconLayerTests.Fixture());

        Assert.NotEqual(Signature(scene, "question"), Signature(Beacons.WithFocus(scene, "question"), "question"));
    }
}
