using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Desk;

/// <summary>T028: the desk panel in the live window; the window only forwards keys and clicks to this class.</summary>
public sealed class DeskControllerTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly ColonyStore store;

    public DeskControllerTests()
    {
        Spec("004-map", "Draft");
        store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
    }

    public void Dispose() => repo.Dispose();

    private void Spec(string id, string status)
    {
        var dir = Path.Combine(repo.MainPath, "specs", id);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "spec.md"), $"# Feature Specification: {id}\n\n**Status**: {status}\n");
    }

    private string SpecText(string id) => File.ReadAllText(Path.Combine(repo.MainPath, "specs", id, "spec.md"));

    private long MergeRequest(string branch) => ((ReportStored)store.Report(new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = "Picard",
        ["kind"] = "decision_request",
        ["detail"] = new JsonObject { ["subject_kind"] = "merge", ["subject"] = branch },
    }.ToJsonString())).EventId;

    private DeskController Open()
    {
        var desk = DeskController.ForFolder(repo.MainPath, clock)!;
        desk.Toggle();
        return desk;
    }

    /// <summary>The center of the topmost polygon with this id and part.</summary>
    private static Point2 Center(DeskController desk, string objectId, string part)
    {
        var polygon = desk.Scene.Primitives.OfType<PolygonPrimitive>().Last(p => p.ObjectId == objectId && p.Part == part);
        return new Point2((int)polygon.Points.Average(p => p.X), (int)polygon.Points.Average(p => p.Y));
    }

    private static List<string> Texts(DeskController desk) => [.. desk.Scene.Primitives.OfType<TextPrimitive>().Select(t => t.Text)];

    [Fact]
    public void The_desk_is_closed_until_toggled_and_shows_the_panel_when_open()
    {
        var desk = DeskController.ForFolder(repo.MainPath, clock)!;

        Assert.False(desk.IsOpen);
        desk.Toggle();
        Assert.True(desk.IsOpen);
        Assert.Contains("Draft specs awaiting Planned (1)", Texts(desk));
        desk.Close();
        Assert.False(desk.IsOpen);
    }

    [Fact]
    public void A_folder_that_is_not_a_project_has_no_desk()
    {
        Assert.Null(DeskController.ForFolder(repo.OutsidePath, clock));
    }

    [Fact]
    public void Clicking_a_beacon_opens_its_list_and_clicking_an_item_selects_it()
    {
        var request = MergeRequest("hodor/004-map");
        var desk = Open();

        desk.Click(Center(desk, "beacon:merge", "beacon"));
        Assert.Equal("merge", desk.State.OpenKind);

        desk.Click(Center(desk, $"item:{request}", "item_box"));
        Assert.Equal(request.ToString(System.Globalization.CultureInfo.InvariantCulture), desk.State.SelectedRef);
    }

    [Fact]
    public void Mark_Planned_asks_first_and_changes_the_spec_only_after_Confirm()
    {
        var desk = Open();
        desk.Click(Center(desk, "item:004-map", "item_box"));

        desk.Click(Center(desk, "action:mark-planned:004-map", "item_button_box"));

        Assert.NotNull(desk.State.Confirmation);
        Assert.Contains("**Status**: Draft", SpecText("004-map"), StringComparison.Ordinal);
        desk.Click(Center(desk, "dialog:confirm", "dialog_button_box"));
        Assert.Null(desk.State.Confirmation);
        Assert.Contains("**Status**: Planned", SpecText("004-map"), StringComparison.Ordinal);
        Assert.Contains(DeskPanel.NothingWaiting, Texts(desk));
    }

    [Fact]
    public void Cancel_closes_the_dialog_and_changes_nothing()
    {
        var desk = Open();
        desk.Click(Center(desk, "item:004-map", "item_box"));
        desk.Click(Center(desk, "action:mark-planned:004-map", "item_button_box"));

        desk.Click(Center(desk, "dialog:cancel", "dialog_button_box"));

        Assert.Null(desk.State.Confirmation);
        Assert.Contains("**Status**: Draft", SpecText("004-map"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("defer")]
    public void A_merge_choice_is_recorded_after_Confirm(string choice)
    {
        var request = MergeRequest("hodor/004-map");
        var desk = Open();
        desk.Click(Center(desk, "beacon:merge", "beacon"));
        desk.Click(Center(desk, $"item:{request}", "item_box"));

        desk.Click(Center(desk, $"action:{choice}:{request}", "item_button_box"));
        desk.Click(Center(desk, "dialog:confirm", "dialog_button_box"));

        var decision = Assert.Single(store.Decisions().Rows);
        Assert.Equal(choice, (string)decision["detail"]!["choice"]!);
        Assert.Equal("commander", (string)decision["actor"]!);
    }

    [Fact]
    public void An_open_desk_reads_new_items_every_two_seconds()
    {
        var desk = Open();
        desk.Update(TimeSpan.Zero);
        MergeRequest("hodor/005-presence");

        desk.Update(TimeSpan.FromSeconds(1.9));
        Assert.DoesNotContain(desk.Scene.Primitives, p => p.ObjectId == "beacon:merge");
        desk.Update(TimeSpan.FromSeconds(2));
        Assert.Contains(desk.Scene.Primitives, p => p.ObjectId == "beacon:merge");
    }

    [Fact]
    public void A_click_on_nothing_changes_nothing()
    {
        var desk = Open();
        var before = desk.State;

        desk.Click(new Point2(5, 700));

        Assert.Equal(before, desk.State);
    }
}
