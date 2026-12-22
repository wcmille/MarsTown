using static MarsTown.Scene.Tests.Presence.AnonymousScene;

namespace MarsTown.Scene.Tests.Presence;

/// <summary>017 T018, FR-009: hover-only text for an anonymous figure.</summary>
public sealed class AnonymousHoverTests
{
    private static string? LabelOf(Scene scene, string id) =>
        scene.Labels.OfType<TextPrimitive>().SingleOrDefault(t => t.ObjectId == id && t.Part == "label")?.Text;

    [Theory]
    [InlineData("colony-center", null, "Anonymous · explore · b0 at colony-center")]
    [InlineData(Site, null, "Anonymous · explore · b0 at construction-site:004-map-ui-shell")]
    [InlineData("farm", PlotA, "Anonymous · explore · b0 at farm")]
    public void The_label_names_the_helper_its_branch_and_its_place(string place, string? file, string text)
    {
        Assert.Equal(text, LabelOf(Build([Row(place, file: file)], farm: Farm), "anon:explore:0"));
    }

    [Fact]
    public void With_no_name_it_reads_Anonymous_and_walking_it_names_no_place()
    {
        Assert.Equal("Anonymous · b0 at colony-center", LabelOf(Build([Row("colony-center", name: null)]), "anon:anonymous:0"));

        var walk = new WalkView("colony-center", Site, "2026-12-22T07:00:00.000Z", "2026-12-22T07:00:10.000Z");
        Assert.Equal("Anonymous · explore · b0", LabelOf(Build([Row(Site, animation: "walking", walk: walk)]), "anon:explore:0"));
    }

    [Fact]
    public void A_long_name_is_cut_by_the_shared_text_rule()
    {
        var name = new string('x', 300);
        var text = LabelOf(Build([Row("colony-center", name: name)]), "anon:" + name + ":0");

        Assert.NotNull(text);
        Assert.EndsWith("...", text, StringComparison.Ordinal);
        Assert.Equal(TextFit.Fit(text!, SceneBuilder.AnonymousLabelWidth), text);
    }

    [Fact]
    public void Nothing_is_drawn_as_text_unless_hovered()
    {
        var scene = Build([Row("colony-center")]);
        Assert.DoesNotContain(scene.Primitives.OfType<TextPrimitive>(), t => t.ObjectId == "anon:explore:0" && t.Text.Contains("explore", StringComparison.Ordinal));
    }

    [Fact]
    public void The_mouse_over_the_figure_gives_its_text_and_the_id_resolves_to_its_row()
    {
        var scene = Build([Row("colony-center")]);
        var feet = AnonymousFeet(scene)["anon:explore:0"];

        Assert.Equal("anon:explore:0", Hover.ObjectAt(scene, feet with { Y = feet.Y - 8 }));
        Assert.Equal("Anonymous · explore · b0 at colony-center", Hover.At(scene, ColonyView.Empty with { Anonymous = [Row("colony-center")] }, feet with { Y = feet.Y - 8 }));
    }
}
