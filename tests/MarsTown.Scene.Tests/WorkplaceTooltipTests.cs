namespace MarsTown.Scene.Tests;

/// <summary>
/// Feature 014 T039: the hover text of the new objects, as 004's tooltip gives one for buildings and houses: an office
/// names its agent (the audit office says it is the fallback) and its findings; a building names Scrooge auditing and
/// its findings; a Wright figure at the farm names its branch and worktree.
/// </summary>
public sealed class WorkplaceTooltipTests
{
    private const string Site = "construction-site:004-map-ui-shell";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static AgentView Agent(string name, string[] types, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [.. types], Presence = [.. rows] };

    private static string? HoverAt(ColonyView view, Point2 point) => Hover.At(SceneBuilder.Build(view), view, point);

    private static Point2 OfficeWall(string type)
    {
        var tile = Layout.WorkplaceTile(type)!.Value;
        var p = Layout.Project(tile.X + 1, tile.Y + 2);
        return p with { Y = p.Y - 10 };
    }

    [Fact]
    public void The_audit_office_names_Scrooge_says_it_is_the_fallback_and_counts_its_findings()
    {
        var view = ColonyView.Empty with
        {
            Agents = [Agent("Scrooge", ["audit-office"])],
            Findings = [new PlaceFindingsView("audit-office", [new FindingView("F-1", "t", true), new FindingView("F-2", "t", false)])],
        };

        Assert.Equal("Audit office · Scrooge, when no feature building · 2 findings", HoverAt(view, OfficeWall("audit-office")));
    }

    [Fact]
    public void The_review_office_names_Xavier()
    {
        var view = ColonyView.Empty with { Agents = [Agent("Xavier", ["review-office"])] };

        Assert.Equal("Review office · Xavier", HoverAt(view, OfficeWall("review-office")));
    }

    [Fact]
    public void A_building_with_Scrooge_auditing_and_findings_names_both_after_its_own_label()
    {
        var view = ColonyView.Empty with
        {
            Features = [A],
            Agents = [Agent("Scrooge", ["audit-office"], new PresenceView("working", "welding", Site, true, null, null))],
            Findings = [new PlaceFindingsView(Site, [new FindingView("F-1", "t", true)])],
        };
        var tile = Layout.BuildingTile(0);
        var wall = Layout.Project(tile.X + 1, tile.Y + 2) with { Y = Layout.Project(tile.X + 1, tile.Y + 2).Y - 6 };

        Assert.Equal("004 Map · 10 tasks · Scrooge auditing · 1 finding", HoverAt(view, wall));
    }

    [Fact]
    public void A_Wright_figure_at_the_farm_names_its_branch_and_worktree()
    {
        var row = new PresenceView("working", "welding", "farm", false, null, "Wright (fix-parser)") { WorktreePath = "C:/work/a", Branch = "fix-parser" };
        var view = ColonyView.Empty with { Agents = [Agent("Wright", ["farm"], row)] };
        var tile = Layout.FarmFigureTile(0);
        var feet = Layout.Project(tile.X, tile.Y) with { Y = Layout.Project(tile.X, tile.Y).Y + (Layout.TileHeight / 2) };

        Assert.Equal("Wright · fix-parser · C:/work/a", HoverAt(view, feet with { Y = feet.Y - 8 }));
    }

    [Fact]
    public void A_building_without_Scrooge_or_findings_keeps_its_tooltip()
    {
        var view = ColonyView.Empty with { Features = [A] };
        var tile = Layout.BuildingTile(0);
        var wall = Layout.Project(tile.X + 1, tile.Y + 2) with { Y = Layout.Project(tile.X + 1, tile.Y + 2).Y - 6 };

        Assert.Equal("004 Map · 10 tasks", HoverAt(view, wall));
    }
}
