namespace MarsTown.Scene.Tests;

/// <summary>
/// Feature 014 T032 (FR-008, FR-009, SC-004): with colors and positions removed, the two offices, the findings tags (with
/// and without a decision, at a building and at the audit office) and the Wright figure states still differ.
/// </summary>
public sealed class WorkplaceNotByColorTests
{
    private const string Site = "construction-site:004-map-ui-shell";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static string Signature(Scene scene, string objectId) => string.Join(
        ';',
        scene.Primitives.Where(p => p.ObjectId == objectId && p.Part != "label").Select(p => p switch
        {
            PolygonPrimitive polygon => $"polygon {polygon.Part} {polygon.Fill} {polygon.Dashed} {polygon.Points.Count}",
            LinePrimitive line => $"line {line.Part} {line.Dashed} {line.Faint}",
            TextPrimitive text => $"text {text.Part} {text.Text}",
            _ => p.Part,
        }));

    private static AgentView Agent(string name, string[] types, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [.. types], Presence = [.. rows] };

    [Fact]
    public void The_two_offices_differ_without_their_colors()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Agents = [Agent("Scrooge", ["audit-office"]), Agent("Xavier", ["review-office"])] });

        Assert.NotEqual(Signature(scene, "workplace:audit-office"), Signature(scene, "workplace:review-office"));
    }

    [Fact]
    public void A_findings_tag_with_a_decision_differs_from_one_without_at_a_building_and_at_the_audit_office()
    {
        Scene With(bool decision) => SceneBuilder.Build(ColonyView.Empty with
        {
            Features = [A],
            Agents = [Agent("Scrooge", ["audit-office"])],
            Findings =
            [
                new PlaceFindingsView(Site, [new FindingView("F-1", "t", decision)]),
                new PlaceFindingsView("audit-office", [new FindingView("F-1", "t", decision)]),
            ],
        });

        Assert.NotEqual(Signature(With(false), "findings:" + Site), Signature(With(true), "findings:" + Site));
        Assert.NotEqual(Signature(With(false), "findings:audit-office"), Signature(With(true), "findings:audit-office"));
    }

    [Fact]
    public void A_Wright_working_walking_and_asleep_at_the_farm_differ_without_their_colors()
    {
        var walk = new WalkView("house:wright", "farm", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        PresenceView[] rows =
        [
            new("working", "welding", "farm", false, null, null) { WorktreePath = "C:/w/a" },
            new("walking", "walking", "farm", false, walk, null) { WorktreePath = "C:/w/b" },
            new("sleeping", "sleeping", null, false, null, null),
        ];

        var signatures = rows.Select(row =>
            Signature(SceneBuilder.Build(ColonyView.Empty with { Agents = [Agent("Wright", ["farm"], row)], PresenceAt = "2026-12-16T10:00:05.000Z" }), "agent:wright")).ToList();

        Assert.Equal(3, signatures.Distinct().Count());
    }
}
