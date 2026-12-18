using MarsTown.Colony.Registry;

namespace MarsTown.Scene.Tests;

/// <summary>
/// Task T041, SC-006 and FR-016: every state that differs by color also differs by shape, texture or text. Each object
/// of the sample sheet is reduced to its signature without colors; objects in different states must differ there.
/// </summary>
public class NotByColorAloneTests
{
    [Fact]
    public void Objects_in_different_states_on_the_sample_sheet_differ_without_their_colors()
    {
        var sheet = SampleSheet.Build(ObjectKinds.All);
        var buildings = new[] { "building:001-no-tasks", "building:002-in-progress", "building:003-done", "building:004-stale" };

        var signatures = buildings.Select(id => Signature(sheet, id)).ToList();

        Assert.Equal(buildings.Length, signatures.Distinct().Count());
    }

    [Fact]
    public void A_signature_ignores_colors_and_names_so_two_equal_states_have_equal_signatures()
    {
        var view = ColonyView.Empty with
        {
            Features =
            [
                new FeatureView("001-a", 1, "A", "Planned", true, "solid", 2, 2, false, 0.5),
                new FeatureView("002-b", 2, "B", "Planned", true, "solid", 2, 2, false, 0.5),
            ],
        };
        var scene = SceneBuilder.Build(view, []);

        Assert.Equal(Signature(scene, "building:001-a"), Signature(scene, "building:002-b"));
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "construction-site:002-b")]
    public void A_stale_feature_or_one_with_an_agent_inside_differs_from_a_plain_one_without_colors(bool synced, string? place)
    {
        var view = ColonyView.Empty with
        {
            Features =
            [
                new FeatureView("001-a", 1, "A", "Planned", true, "solid", 2, 2, false, 0.5),
                new FeatureView("002-b", 2, "B", "Planned", synced, "solid", 2, 2, false, 0.5),
            ],
            Agents = place is null ? [] : [new AgentView("Hodor", null, place)],
        };
        var scene = SceneBuilder.Build(view, []);

        Assert.NotEqual(Signature(scene, "building:001-a"), Signature(scene, "building:002-b"));
    }

    [Fact]
    public void The_ticker_names_every_source_as_a_word()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty, [new("commander", "1", "x", false), new("Watney", "2", "y", true), new("Hodor", "3", "z", false)]);

        Assert.Equal(["COMMANDER", "WATNEY", "HODOR"], scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_source").Select(t => t.Text));
    }

    /// <summary>The object's primitives without colors, positions and its name: type, part, fill, dash, and non-name text.</summary>
    private static string Signature(Scene scene, string objectId) => string.Join(
        ';',
        // The roof number (012 FR-024) is the feature's name, as the label is.
        scene.Primitives.Where(p => p.ObjectId == objectId && p.Part is not ("label" or "roof_number")).Select(p => p switch
        {
            PolygonPrimitive polygon => $"polygon {polygon.Part} {polygon.Fill} {polygon.Dashed}",
            LinePrimitive line => $"line {line.Part} {line.Dashed} {line.Faint}",
            TextPrimitive text => $"text {text.Part} {text.Text}",
            _ => p.Part,
        }));
}
