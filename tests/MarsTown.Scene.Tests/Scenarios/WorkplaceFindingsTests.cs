namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Feature 014 T030, T054 (FR-013, workplaces.png panel 3): the scene reads <c>places[].findings</c> and draws the
/// findings tag on the place that lists them: "N findings", then a "!" row with the word "decision" for each finding
/// that needs one (at most 3, then "+N more decisions"), above the place's label.
/// </summary>
public sealed class WorkplaceFindingsTests
{
    private const string Site = "construction-site:004-map-ui-shell";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);
    private static readonly AgentView Scrooge = new("Scrooge", "house:scrooge", null) { WorkplaceTypes = ["audit-office"] };

    private static FindingView F(string id, bool decision = false) => new(id, "title of " + id, decision);

    private static Scene Build(params PlaceFindingsView[] findings) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [A], Agents = [Scrooge], Findings = [.. findings] });

    private static List<string> Texts(Scene scene, string objectId) =>
        [.. scene.Primitives.Where(p => p.ObjectId == objectId).OfType<TextPrimitive>().Select(t => t.Text)];

    [Fact]
    public void The_reader_reads_the_findings_of_every_place_and_skips_bad_entries()
    {
        var view = ColonyReader.Read("""
            {"model_version":1,"places":[
              {"id":"construction-site:004-map-ui-shell","type":"construction-site","findings":[{"id":"F-1","title":"a","needs_decision":true},{"id":"F-2"}]},
              {"id":"audit-office","type":"audit-office","findings":[{"id":"F-3","title":"c"}]},
              {"id":"farm","type":"farm"}]}
            """);

        Assert.Equal(
            [new PlaceFindingsView(Site, [new FindingView("F-1", "a", true)]), new PlaceFindingsView("audit-office", [new FindingView("F-3", "c", false)])],
            view.Findings);
    }

    [Fact]
    public void A_building_with_open_findings_shows_the_count_and_a_decision_row_per_decision_finding()
    {
        var scene = Build(new PlaceFindingsView(Site, [F("F-12", true), F("F-13"), F("F-14", true)]));

        Assert.Equal(["3 findings", "!", "decision · F-12", "!", "decision · F-14"], Texts(scene, "findings:" + Site));
    }

    [Fact]
    public void One_finding_reads_1_finding()
    {
        Assert.Equal(["1 finding"], Texts(Build(new PlaceFindingsView(Site, [F("F-1")])), "findings:" + Site));
    }

    [Fact]
    public void Past_three_decision_rows_the_rest_are_counted_in_one_row()
    {
        var scene = Build(new PlaceFindingsView(Site, [.. Enumerable.Range(1, 5).Select(i => F($"F-{i}", true))]));

        var texts = Texts(scene, "findings:" + Site);
        Assert.Equal("5 findings", texts[0]);
        Assert.Equal(3, texts.Count(t => t.StartsWith("decision", StringComparison.Ordinal)));
        Assert.Equal("+2 more decisions", texts[^1]);
    }

    [Fact]
    public void The_tag_sits_above_the_buildings_label_and_the_buildings_own_drawing_is_unchanged()
    {
        var plain = Build();
        var tagged = Build(new PlaceFindingsView(Site, [F("F-1", true)]));

        var building = "building:004-map-ui-shell";
        Assert.Equal(plain.Primitives.Where(p => p.ObjectId == building), tagged.Primitives.Where(p => p.ObjectId == building));
        var labelTop = tagged.Primitives.Where(p => p.ObjectId == building).OfType<PolygonPrimitive>().Single(p => p.Part == "label_box").Points.Min(p => p.Y);
        var tag = tagged.Primitives.Where(p => p.ObjectId == "findings:" + Site).OfType<PolygonPrimitive>().ToList();
        Assert.True(tag.Max(p => p.Points.Max(q => q.Y)) < labelTop, "the tag is above the label");
    }

    [Fact]
    public void The_audit_office_shows_only_the_findings_it_lists()
    {
        var scene = Build(new PlaceFindingsView(Site, [F("F-1")]), new PlaceFindingsView("audit-office", [F("F-2", true)]));

        Assert.Equal(["1 finding", "!", "decision · F-2"], Texts(scene, "findings:audit-office"));
        Assert.Equal(["1 finding"], Texts(scene, "findings:" + Site));
    }

    [Fact]
    public void A_scene_with_no_findings_is_todays_scene_and_a_place_not_on_the_map_gets_no_tag()
    {
        var none = SceneBuilder.Build(ColonyView.Empty with { Features = [A], Agents = [Scrooge] });

        Assert.Equal(none.Primitives, Build().Primitives);
        Assert.DoesNotContain(Build(new PlaceFindingsView("construction-site:099-nothing", [F("F-1")])).Primitives, p => p.Kind == "findings");
    }

    [Fact]
    public void Decision_marks_are_a_shape_and_a_word_not_a_color_alone()
    {
        var tag = Build(new PlaceFindingsView(Site, [F("F-1", true)])).Primitives.Where(p => p.ObjectId == "findings:" + Site).ToList();

        Assert.Contains(tag, p => p.Part == "decision_mark");
        Assert.Contains(tag.OfType<TextPrimitive>(), t => t.Text.StartsWith("decision", StringComparison.Ordinal));
    }
}
