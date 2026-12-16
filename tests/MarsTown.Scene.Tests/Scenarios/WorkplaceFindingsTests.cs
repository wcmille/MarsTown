namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Feature 014 T030 (reader) and T062 (amendment A1): the scene reads <c>places[].findings</c> for the office's
/// tooltip, and draws no findings tag (FR-017, D21; the tag of T030, T031 and T054 is superseded by the beacon over
/// the audit office).
/// </summary>
public sealed class WorkplaceFindingsTests
{
    private const string Site = "construction-site:004-map-ui-shell";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);
    private static readonly AgentView Scrooge = new("Scrooge", "house:scrooge", null) { WorkplaceTypes = ["audit-office"] };

    private static FindingView F(string id, bool decision = false) => new(id, "title of " + id, decision);

    private static Scene Build(params PlaceFindingsView[] findings) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [A], Agents = [Scrooge], Findings = [.. findings] });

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

    /// <summary>014 T062 (A1, FR-017, D21): no findings tag is drawn on a building or the audit office; the scene equals the one without findings.</summary>
    [Fact]
    public void Open_findings_draw_no_tag_and_the_scene_equals_the_one_without_them()
    {
        var none = Build();
        var findings = Build(new PlaceFindingsView(Site, [F("F-12", true), F("F-13")]), new PlaceFindingsView("audit-office", [F("F-2", true)]));

        Assert.Equal(none.Primitives, findings.Primitives);
        Assert.Equal(none.Labels, findings.Labels);
        Assert.DoesNotContain(findings.Primitives.OfType<TextPrimitive>(), t => t.Text == "!" || t.Text.StartsWith("decision", StringComparison.Ordinal) || t.Text.EndsWith("findings", StringComparison.Ordinal));
    }

    [Fact]
    public void The_audit_office_tooltip_still_counts_its_findings()
    {
        var view = ColonyView.Empty with { Features = [A], Agents = [Scrooge], Findings = [new PlaceFindingsView("audit-office", [F("F-1", true), F("F-2")])] };
        var scene = SceneBuilder.Build(view);
        var wall = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == "workplace:audit-office" && p.Part == "office_wall");
        var at = new Point2((int)wall.Points.Average(p => p.X), (int)wall.Points.Average(p => p.Y));

        Assert.EndsWith(" · 2 findings", Hover.At(scene, view, at), StringComparison.Ordinal);
    }
}
