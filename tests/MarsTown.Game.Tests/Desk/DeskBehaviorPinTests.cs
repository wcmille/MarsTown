using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Desk;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// What the developer does with the list panel, through a driver (T032, US6): the panel shows these texts, buttons
/// and confirmations and records these results. The assertions are on results and view state, never on pixels, so
/// the same pins run against every controller that opens the list (the desk's, then the beacons', T042).
/// </summary>
public interface IPanelDriver
{
    /// <summary>Opens the list panel with <paramref name="kind"/> selected.</summary>
    void Open(string kind);

    /// <summary>Opens the list panel the way that needs no beacon (the desk key, or a click on the colony center).</summary>
    void OpenFirst();

    void Select(string itemRef);

    void Press(string verb, string itemRef);

    void Confirm();

    void Cancel();

    string? Confirmation { get; }

    IReadOnlyList<string> Texts { get; }

    /// <summary>The action buttons drawn now, as <c>verb:ref</c>.</summary>
    IReadOnlyList<string> Buttons { get; }
}

public abstract class PanelBehaviorPins : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    protected PanelBehaviorPins() => Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs"));

    protected string Folder => repo.MainPath;

    protected IClock Clock => clock;

    protected ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    public void Dispose()
    {
        repo.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>The controller under test, on this fixture's folder.</summary>
    protected abstract IPanelDriver Driver();

    private void Spec(string id, string status)
    {
        var dir = Path.Combine(repo.MainPath, "specs", id);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "spec.md"), $"# Feature Specification: {id}\n\n**Status**: {status}\n");
    }

    private string SpecText(string id) => File.ReadAllText(Path.Combine(repo.MainPath, "specs", id, "spec.md"));

    private long Report(JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        return ((ReportStored)Store.Report(report.ToJsonString())).EventId;
    }

    private long Question(string text) => Report(new JsonObject { ["template_version"] = 2, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "question", ["message"] = text });

    private long Merge(string branch) => Report(new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = "Picard",
        ["kind"] = "decision_request",
        ["detail"] = new JsonObject { ["subject_kind"] = "merge", ["subject"] = branch },
    });

    private static string Id(long id) => id.ToString(CultureInfo.InvariantCulture);

    [Fact]
    public void With_nothing_waiting_the_panel_says_so()
    {
        var driver = Driver();

        driver.OpenFirst();

        Assert.Contains(driver.Texts, t => t.StartsWith("Nothing is waiting", StringComparison.Ordinal));
    }

    [Fact]
    public void Opened_without_a_beacon_the_panel_shows_the_first_kind_that_has_items()
    {
        Question("which?");
        Merge("hodor/001-a");
        var driver = Driver();

        driver.OpenFirst();

        Assert.Contains("Questions from agents (1)", driver.Texts);
    }

    [Fact]
    public void Each_list_names_its_items_who_raised_them_and_its_count()
    {
        Spec("001-a", "Draft");
        Spec("002-b", "Draft");
        Question("which of A or B?");
        var driver = Driver();

        driver.Open("draft-spec");
        Assert.Contains("Draft specs awaiting Planned (2)", driver.Texts);
        Assert.Contains("001-a", driver.Texts);
        Assert.Contains("002-b", driver.Texts);

        driver.Open("question");
        Assert.Contains("Questions from agents (1)", driver.Texts);
        Assert.Contains("which of A or B?", driver.Texts);
        Assert.Contains(driver.Texts, t => t.StartsWith("raised by Hodor - ", StringComparison.Ordinal));
    }

    [Fact]
    public void A_selected_item_shows_the_buttons_its_kind_allows()
    {
        Spec("001-a", "Draft");
        var question = Question("which?");
        var merge = Merge("hodor/001-a");
        var driver = Driver();

        driver.Open("draft-spec");
        driver.Select("001-a");
        Assert.Equal(["mark-planned:001-a"], driver.Buttons);

        driver.Open("merge");
        driver.Select(Id(merge));
        Assert.Equal([$"approve:{merge}", $"reject:{merge}", $"defer:{merge}"], driver.Buttons);

        driver.Open("question");
        driver.Select(Id(question));
        Assert.Empty(driver.Buttons);
        Assert.Contains("Answer with: marstown act answer-question", driver.Texts);
    }

    [Fact]
    public void An_action_asks_first_and_changes_the_spec_only_after_Confirm()
    {
        Spec("001-a", "Draft");
        var driver = Driver();
        driver.Open("draft-spec");
        driver.Select("001-a");

        driver.Press("mark-planned", "001-a");

        Assert.NotNull(driver.Confirmation);
        Assert.Contains("**Status**: Draft", SpecText("001-a"), StringComparison.Ordinal);
        driver.Confirm();
        Assert.Null(driver.Confirmation);
        Assert.Contains("**Status**: Planned", SpecText("001-a"), StringComparison.Ordinal);
    }

    [Fact]
    public void Cancel_closes_the_confirmation_and_records_nothing()
    {
        var merge = Merge("hodor/001-a");
        var driver = Driver();
        driver.Open("merge");
        driver.Select(Id(merge));

        driver.Press("approve", Id(merge));
        driver.Cancel();

        Assert.Null(driver.Confirmation);
        Assert.Empty(Store.Decisions().Rows);
    }

    [Fact]
    public void A_merge_choice_is_recorded_for_the_commander_after_Confirm()
    {
        var merge = Merge("hodor/001-a");
        var driver = Driver();
        driver.Open("merge");
        driver.Select(Id(merge));

        driver.Press("reject", Id(merge));
        driver.Confirm();

        var decision = Assert.Single(Store.Decisions().Rows);
        Assert.Equal(("reject", "commander"), ((string)decision["detail"]!["choice"]!, (string)decision["actor"]!));
    }

    [Fact]
    public void An_item_handled_elsewhere_is_not_recorded_twice()
    {
        var merge = Merge("hodor/001-a");
        var driver = Driver();
        driver.Open("merge");
        driver.Select(Id(merge));
        driver.Press("approve", Id(merge));

        new DeskActions(Folder, Store, DeskPermissions.Register(MarsTown.Colony.Permissions.PermissionTable.Default), Clock)
            .RejectMerge(DeskActor.Commander, merge, "elsewhere", confirmed: true);
        driver.Confirm();

        Assert.Equal("reject", (string)Assert.Single(Store.Decisions().Rows)["detail"]!["choice"]!);
    }
}

/// <summary>T032: the pins through the built desk controller (T028).</summary>
public sealed class DeskControllerPins : PanelBehaviorPins
{
    protected override IPanelDriver Driver() => new DeskDriver(Game.Desk.DeskController.ForFolder(Folder, Clock)!);

    private sealed class DeskDriver(Game.Desk.DeskController desk) : IPanelDriver
    {
        public string? Confirmation => desk.State.Confirmation;

        public IReadOnlyList<string> Texts => [.. desk.Scene.Primitives.OfType<Scene.TextPrimitive>().Select(t => t.Text)];

        public IReadOnlyList<string> Buttons =>
            [.. desk.Scene.Primitives.OfType<Scene.PolygonPrimitive>().Where(p => p.Part == "item_button_box").Select(p => p.ObjectId["action:".Length..])];

        public void OpenFirst()
        {
            if (!desk.IsOpen)
            {
                desk.Toggle();
            }
        }

        public void Open(string kind)
        {
            OpenFirst();
            Click($"beacon:{kind}", "beacon");
        }

        public void Select(string itemRef) => Click($"item:{itemRef}", "item_box");

        public void Press(string verb, string itemRef) => Click($"action:{verb}:{itemRef}", "item_button_box");

        public void Confirm() => Click("dialog:confirm", "dialog_button_box");

        public void Cancel() => Click("dialog:cancel", "dialog_button_box");

        private void Click(string objectId, string part)
        {
            var polygon = desk.Scene.Primitives.OfType<Scene.PolygonPrimitive>().Last(p => p.ObjectId == objectId && p.Part == part);
            desk.Click(new Scene.Point2((int)polygon.Points.Average(p => p.X), (int)polygon.Points.Average(p => p.Y)));
        }
    }
}
