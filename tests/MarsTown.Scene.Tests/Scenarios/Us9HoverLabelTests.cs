using MarsTown.Colony.Registry;
using MarsTown.Scene.Tests.Pins;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Tasks T053 and T081, US9: a name label, and a full progress bar, are drawn only on hover (FR-020, FR-022, FR-028).</summary>
public sealed class Us9HoverLabelTests
{
    private static readonly string[] LabelParts = ["label", "label_box"];

    private static readonly string[] BarParts = ["progress_bar", "progress_fill", "progress_text"];

    /// <summary>
    /// Every kind in 003's registry and every drawn kind, with how it is covered here: a sample scene that draws it, or the
    /// reason it has no label. A kind added to the registry without an entry fails <see cref="Sc9_every_kind_of_the_registry_has_a_hover_label_entry"/>.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, string> Entries = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["building"] = "sample scenes",
        ["house"] = "sample scenes",
        ["agent"] = "sample scenes",
        ["data-core"] = "sample scenes",
        ["colony-center"] = "sample scenes",
        ["farm"] = "sample scenes",
        ["workplace"] = "Offices()",
        ["alien"] = "no name label (US9 sc.6): its tooltip only",
        ["trash-item"] = "not drawn yet (a later feature)",
        ["greenhouse"] = "not drawn yet (a later feature)",
        ["beacon"] = "not drawn yet (a later feature)",
    };

    private static IEnumerable<(string Name, Scene Scene)> Scenes() =>
        SceneOutputPinTests.Scenes()
            .Select(s => s.Name == "sample-sheet" ? (s.Name, s.Scene with { Primitives = [.. s.Scene.Primitives.Where(p => SampleSheet.Band(p) == 0)] }) : s)
            .Concat([("offices", Offices()), ("figures", Figures())]);

    private static Scene Offices() => SceneBuilder.Build(ColonyView.Empty with
    {
        Agents = [WorkplaceSceneTests.Agent("Scrooge", "audit-office"), WorkplaceSceneTests.Agent("Picard", "review-office")],
    });

    private static Scene Figures() => SceneBuilder.Build(ColonyView.Empty with
    {
        Features = [Feature(0.4)],
        Agents = [new AgentView("Hodor", "house:hodor", "construction-site:004-map-ui-shell"), new AgentView("Floyd", "house:floyd", null)],
    });

    private static FeatureView Feature(double progress, string id = "004-map-ui-shell") =>
        new(id, 4, "Map, UI Shell and Watney's Data Core with a long name", "Planned", true, "solid", 4, 6, false, progress);

    [Fact]
    public void Sc1_no_scene_built_without_a_hover_has_a_label_for_any_kind()
    {
        var atRest = Scenes()
            .SelectMany(s => s.Scene.Primitives.Where(p => LabelParts.Contains(p.Part)).Select(p => $"{s.Name}: {p.Kind} {p.ObjectId}"))
            .Distinct()
            .ToList();

        Assert.Empty(atRest);
    }

    [Theory]
    [InlineData("building")]
    [InlineData("house")]
    [InlineData("agent")]
    [InlineData("data-core")]
    [InlineData("colony-center")]
    [InlineData("farm")]
    [InlineData("workplace")]
    public void Sc1_each_drawn_kind_is_drawn_at_rest_and_has_a_label_for_hover(string kind)
    {
        var scenes = Scenes().Where(s => s.Scene.Primitives.Any(p => p.Kind == kind)).ToList();

        Assert.NotEmpty(scenes);
        Assert.All(scenes, s => Assert.DoesNotContain(s.Scene.Primitives, p => p.Kind == kind && LabelParts.Contains(p.Part)));
        Assert.Contains(scenes, s => s.Scene.Labels.Any(p => p.Kind == kind && p.Part == "label"));
    }

    [Fact]
    public void Sc9_every_kind_of_the_registry_has_a_hover_label_entry()
    {
        var missing = ObjectKinds.All.Concat(SampleSheet.DrawnKinds).Where(k => !Entries.ContainsKey(k)).Distinct().ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Sc9_no_drawing_writes_a_label_outside_the_one_label_path()
    {
        var root = RepoRoot();
        var offenders = new[] { "MarsTown.Scene", "MarsTown.Farm" }
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(root, "src", p), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && Path.GetFileName(f) != "Shapes.cs")
            .Where(f =>
            {
                var text = File.ReadAllText(f);
                return text.Contains("\"label_box\"", StringComparison.Ordinal) || text.Contains("Text(\"label\"", StringComparison.Ordinal)
                    || (text.Contains("\"progress_fill\"", StringComparison.Ordinal) && Path.GetFileName(f) != "BuildingDrawing.cs");
            })
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Sc2_hovering_a_building_adds_its_label_with_the_full_name_and_task_count_and_no_other()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(0.4), Feature(0.5, "005-other")], Agents = [new AgentView("Hodor", "house:hodor", null)] });

        var hovered = scene.WithHover("building:004-map-ui-shell");

        var labels = hovered.Primitives.Where(p => LabelParts.Contains(p.Part)).ToList();
        Assert.All(labels, p => Assert.Equal("building:004-map-ui-shell", p.ObjectId));
        Assert.Equal("004 Map, UI Shell and Watney's Data Core with a long name · 10 tasks", Assert.Single(labels.OfType<TextPrimitive>()).Text);
        Assert.Equal(scene.Primitives, hovered.Primitives.Take(scene.Primitives.Count));
    }

    [Fact]
    public void Sc3_the_farm_title_appears_only_on_hover()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty, [], new FarmLayer("sol 3", []));

        Assert.DoesNotContain(scene.Primitives.OfType<TextPrimitive>(), t => t.Text.StartsWith(SceneBuilder.FarmTitle, StringComparison.Ordinal));
        Assert.Contains(scene.WithHover("farm").Primitives.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text == "Farm · sol 3");
    }

    [Fact]
    public void Sc7_a_long_name_is_not_shortened_on_hover()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(0.4)] });

        var label = scene.WithHover("building:004-map-ui-shell").Primitives.OfType<TextPrimitive>().Single(t => t.Part == "label");

        Assert.DoesNotContain("...", label.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Hovering_nothing_or_an_unknown_id_adds_nothing()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(0.4)] });

        Assert.Equal(scene.Primitives, scene.WithHover(null).Primitives);
        Assert.Equal(scene.Primitives, scene.WithHover("building:nope").Primitives);
    }

    [Fact]
    public void A_figure_has_a_label_naming_the_agent_and_its_state_on_hover()
    {
        var hodor = new AgentView("Hodor", "house:hodor", null) { Presence = [new("working", "welding", "construction-site:004-map-ui-shell", true, null, null)] };
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(0.4)], Agents = [hodor] });

        Assert.Equal("Hodor · working", scene.WithHover("agent:hodor").Primitives.OfType<TextPrimitive>().Single(t => t.Part == "label").Text);
    }

    [Fact]
    public void Sc10_a_full_bar_and_its_percent_are_drawn_only_on_hover()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(1)] });

        Assert.DoesNotContain(scene.Primitives, p => BarParts.Contains(p.Part));
        var hovered = scene.WithHover("building:004-map-ui-shell");
        Assert.All(BarParts, part => Assert.Contains(hovered.Primitives, p => p.Part == part));
        Assert.Contains(hovered.Primitives.OfType<TextPrimitive>(), t => t.Part == "progress_text" && t.Text == "100%");
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(0.4)]
    [InlineData(0)]
    public void Sc10_a_bar_below_100_percent_stays_at_rest(double progress)
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature(progress)] });

        Assert.All(new[] { "progress_bar", "progress_text" }, part => Assert.Contains(scene.Primitives, p => p.Part == part));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test folder");
    }
}
