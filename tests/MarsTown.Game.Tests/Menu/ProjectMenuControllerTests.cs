using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T031 (US4 sc.1 to sc.7, FR-004, FR-005, FR-007, FR-021, FR-022, D2, D11, D14): the controller fed screen points and keys.</summary>
public sealed class ProjectMenuControllerTests
{
    private const string Root = @"C:\GitProjects";
    private static readonly SceneSize Size = SceneSize.Default;

    private readonly FakeSource source = new();

    private static ProjectCandidate Project(string name, ProjectSetup setup = ProjectSetup.Ready) => new(name, Path.Combine(Root, name), false, setup);

    private ProjectMenuController Controller(params ProjectCandidate[] projects)
    {
        source.Projects = [.. projects];
        return new ProjectMenuController(source);
    }

    private static Point2 Center(Bounds b) => new((b.Left + b.Right) / 2, (b.Top + b.Bottom) / 2);

    private static Point2 RowAt(int visible) => Center(MenuLayout.Row(Size, visible));

    private static Point2 Ok => Center(MenuLayout.Ok(Size));

    private static Point2 Cancel => Center(MenuLayout.Cancel(Size));

    [Fact]
    public void A_click_on_the_button_opens_the_dialog_as_does_F2()
    {
        var byClick = Controller(Project("Alpha"));
        Assert.Equal(MenuAction.None, byClick.Click(Center(MenuLayout.Button(Size)), Size));
        Assert.Equal(MenuMode.List, byClick.State.Mode);

        var byKey = Controller(Project("Alpha"));
        byKey.Key(MenuKey.F2);
        Assert.Equal(MenuMode.List, byKey.State.Mode);
        Assert.True(byKey.IsOpen);
    }

    [Fact]
    public void A_click_elsewhere_while_closed_does_nothing()
    {
        var menu = Controller(Project("Alpha"));

        Assert.Equal(MenuAction.None, menu.Click(new Point2(600, 300), Size));
        Assert.False(menu.IsOpen);
        Assert.Equal(MenuAction.None, menu.Key(MenuKey.Enter));
    }

    [Fact]
    public void Opening_selects_the_current_project_or_the_first_row_and_lists_names_states_and_root()
    {
        source.Current = Path.Combine(Root, "Beta");
        var menu = Controller(Project("Alpha"), Project("Beta", ProjectSetup.NeedsSetup), Project("Gamma", ProjectSetup.NoSpecs));

        menu.Open();

        Assert.Equal(1, menu.State.Selected);
        Assert.Equal(
            [new MenuRow("Alpha", MenuRowState.Ready, false, false), new MenuRow("Beta", MenuRowState.NeedsSetup, false, true), new MenuRow("Gamma", MenuRowState.NoSpecs, false, false)],
            menu.State.Rows);
        Assert.Equal(Root, menu.State.Root);
        Assert.True(menu.State.OkEnabled);

        source.Current = @"D:\Elsewhere";
        menu.Key(MenuKey.Escape);
        menu.Open();
        Assert.Equal(0, menu.State.Selected);
        Assert.Equal(@"D:\Elsewhere", menu.State.Current);
    }

    [Fact]
    public void Arrows_home_end_and_pages_move_without_wrapping_and_skip_rows_with_no_specs()
    {
        var projects = Enumerable.Range(0, 25).Select(i => Project($"P{i:D2}", i is 1 or 24 ? ProjectSetup.NoSpecs : ProjectSetup.Ready)).ToArray();
        var menu = Controller(projects);
        menu.Open();

        menu.Key(MenuKey.Up);
        Assert.Equal(0, menu.State.Selected);
        menu.Key(MenuKey.Down);
        Assert.Equal(2, menu.State.Selected);
        menu.Key(MenuKey.End);
        Assert.Equal(23, menu.State.Selected);
        Assert.True(menu.State.Scroll is >= 14 and <= 23);
        menu.Key(MenuKey.Down);
        Assert.Equal(23, menu.State.Selected);
        menu.Key(MenuKey.Home);
        Assert.Equal((0, 0), (menu.State.Selected, menu.State.Scroll));
        menu.Key(MenuKey.PageDown);
        Assert.Equal(10, menu.State.Selected);
        Assert.True(menu.State.Scroll is >= 1 and <= 10);
        menu.Key(MenuKey.PageUp);
        Assert.Equal(0, menu.State.Selected);
    }

    [Fact]
    public void A_click_selects_a_row_and_a_row_with_no_specs_cannot_be_selected()
    {
        var menu = Controller(Project("Alpha"), Project("Beta"), Project("Gamma", ProjectSetup.NoSpecs));
        menu.Open();

        menu.Click(RowAt(1), Size);
        Assert.Equal(1, menu.State.Selected);
        menu.Click(RowAt(2), Size);
        Assert.Equal(1, menu.State.Selected);
        menu.Key(MenuKey.Down);
        Assert.Equal(1, menu.State.Selected);
    }

    [Fact]
    public void Only_rows_with_no_specs_means_nothing_is_selected_and_ok_is_disabled()
    {
        var menu = Controller(Project("Gamma", ProjectSetup.NoSpecs));
        menu.Open();

        Assert.Equal(-1, menu.State.Selected);
        Assert.False(menu.State.OkEnabled);
        Assert.Equal(MenuAction.None, menu.Click(Ok, Size));
        Assert.Equal(MenuAction.None, menu.Key(MenuKey.Enter));
        Assert.True(menu.IsOpen);
    }

    [Fact]
    public void Ok_on_a_ready_project_with_nothing_missing_switches_and_closes()
    {
        var menu = Controller(Project("Alpha"), Project("Beta"));
        menu.Open();
        menu.Click(RowAt(1), Size);

        var action = menu.Click(Ok, Size);

        Assert.Equal(new MenuAction.Switch(Path.Combine(Root, "Beta"), false), action);
        Assert.False(menu.IsOpen);
    }

    [Fact]
    public void Enter_is_ok_and_a_double_click_selects_and_confirms()
    {
        var byEnter = Controller(Project("Alpha"), Project("Beta"));
        byEnter.Open();
        byEnter.Key(MenuKey.Down);
        Assert.Equal(new MenuAction.Switch(Path.Combine(Root, "Beta"), false), byEnter.Key(MenuKey.Enter));

        var byDouble = Controller(Project("Alpha"), Project("Beta"));
        byDouble.Open();
        Assert.Equal(new MenuAction.Switch(Path.Combine(Root, "Beta"), false), byDouble.DoubleClick(RowAt(1), Size));
    }

    [Fact]
    public void Ok_on_a_project_that_needs_setup_always_shows_the_confirmation_first()
    {
        var beta = Project("Beta", ProjectSetup.NeedsSetup);
        source.Setup[beta.Path] = ["create .claude/agents/picard.md", "create the colony database"];
        var menu = Controller(Project("Alpha"), beta);
        menu.Open();
        menu.Key(MenuKey.Down);

        Assert.Equal(MenuAction.None, menu.Key(MenuKey.Enter));

        Assert.Equal(MenuMode.Confirm, menu.State.Mode);
        Assert.Equal(source.Setup[beta.Path], menu.State.SetupItems);
        Assert.Equal(new MenuAction.Switch(beta.Path, true), menu.Click(Ok, Size));
        Assert.False(menu.IsOpen);
    }

    [Fact]
    public void A_needs_setup_project_with_no_lines_still_asks_first()
    {
        var menu = Controller(Project("Beta", ProjectSetup.NeedsSetup));
        menu.Open();

        Assert.Equal(MenuAction.None, menu.Click(Ok, Size));

        Assert.Equal(MenuMode.Confirm, menu.State.Mode);
        Assert.Equal(new MenuAction.Switch(Path.Combine(Root, "Beta"), true), menu.Key(MenuKey.Enter));
    }

    [Fact]
    public void A_ready_project_with_something_missing_asks_too()
    {
        var alpha = Project("Alpha");
        source.Setup[alpha.Path] = ["create .marstown/tools/marstown.ps1"];
        var menu = Controller(alpha);
        menu.Open();

        menu.Click(Ok, Size);

        Assert.Equal(MenuMode.Confirm, menu.State.Mode);
    }

    [Fact]
    public void Cancel_in_the_confirmation_returns_to_the_list_and_Esc_there_closes()
    {
        var beta = Project("Beta", ProjectSetup.NeedsSetup);
        var menu = Controller(Project("Alpha"), beta);
        menu.Open();
        menu.Key(MenuKey.Down);
        menu.Key(MenuKey.Enter);

        Assert.Equal(MenuAction.None, menu.Click(Cancel, Size));
        Assert.Equal((MenuMode.List, 1), (menu.State.Mode, menu.State.Selected));

        menu.Key(MenuKey.Enter);
        Assert.Equal(new MenuAction.Close(null), menu.Key(MenuKey.Escape));
        Assert.False(menu.IsOpen);
    }

    [Fact]
    public void Esc_and_Cancel_close_the_list_and_nothing_else_changes()
    {
        var menu = Controller(Project("Alpha"));
        menu.Open();
        Assert.Equal(new MenuAction.Close(null), menu.Key(MenuKey.Escape));

        menu.Open();
        Assert.Equal(new MenuAction.Close(null), menu.Click(Cancel, Size));
        Assert.False(menu.IsOpen);
    }

    [Fact]
    public void Clicks_on_the_backdrop_and_the_empty_parts_of_the_dialog_do_nothing()
    {
        var menu = Controller(Project("Alpha"), Project("Beta"));
        menu.Open();
        var before = menu.State;

        Assert.Equal(MenuAction.None, menu.Click(new Point2(20, 20), Size));
        Assert.Equal(MenuAction.None, menu.Click(new Point2(410, 180), Size));
        Assert.Equal(MenuAction.None, menu.Click(Center(MenuLayout.Button(Size)), Size));
        Assert.Equal(MenuAction.None, menu.Click(RowAt(7), Size));

        Assert.Equal(before, menu.State);
    }

    [Fact]
    public void The_wheel_scrolls_the_list_within_its_bounds()
    {
        var menu = Controller([.. Enumerable.Range(0, 25).Select(i => Project($"P{i:D2}"))]);
        menu.Open();

        menu.Wheel(-3);
        Assert.Equal(3, menu.State.Scroll);
        menu.Wheel(-30);
        Assert.Equal(15, menu.State.Scroll);
        menu.Wheel(40);
        Assert.Equal(0, menu.State.Scroll);
        Assert.Equal(0, menu.State.Selected);
    }

    [Fact]
    public void An_empty_list_shows_why_and_ok_does_nothing()
    {
        var menu = Controller();
        menu.Open();
        Assert.Equal(@"No git projects were found in C:\GitProjects.", menu.State.Message);
        Assert.False(menu.State.OkEnabled);
        Assert.Equal(MenuAction.None, menu.Key(MenuKey.Enter));

        source.Problem = DiscoveryProblem.RootMissing;
        menu.Key(MenuKey.Escape);
        menu.Open();
        Assert.Equal(@"The projects folder C:\GitProjects cannot be read.", menu.State.Message);
    }

    [Fact]
    public void Ok_on_the_current_project_closes_with_the_already_line()
    {
        source.Current = Path.Combine(Root, "Alpha");
        var menu = Controller(Project("Alpha"), Project("Beta"));
        menu.Open();

        Assert.Equal(new MenuAction.Close("Already using project Alpha."), menu.Click(Ok, Size));
        Assert.Empty(source.SetupAsked);
    }

    [Fact]
    public void Hover_over_the_button_sets_the_hover_state_only_while_closed()
    {
        var menu = Controller(Project("Alpha"));

        menu.Hover(Center(MenuLayout.Button(Size)), Size);
        Assert.True(menu.State.ButtonHover);
        menu.Hover(new Point2(600, 300), Size);
        Assert.False(menu.State.ButtonHover);
    }

    [Fact]
    public void Opening_reads_the_list_each_time()
    {
        var menu = Controller(Project("Alpha"));
        menu.Open();
        menu.Key(MenuKey.Escape);
        source.Projects = [Project("Alpha"), Project("Beta")];

        menu.Open();

        Assert.Equal(2, menu.State.Rows.Count);
        Assert.Equal(2, source.Lists);
    }

    [Fact]
    public void Linked_worktrees_are_hidden_from_the_projects_list()
    {
        var menu = Controller(
            Project("CodeMetrics"),
            new ProjectCandidate("CodeMetrics-wt-floyd", Path.Combine(Root, "CodeMetrics-wt-floyd"), IsWorktree: true, ProjectSetup.Ready),
            new ProjectCandidate("CodeMetrics-wt-other", Path.Combine(Root, "CodeMetrics-wt-other"), IsWorktree: true, ProjectSetup.NeedsSetup),
            Project("MarsTown"));

        menu.Open();

        Assert.Equal(["CodeMetrics", "MarsTown"], menu.State.Rows.Select(r => r.Name));
        Assert.All(menu.State.Rows, r => Assert.False(r.IsWorktree));
    }

    private sealed class FakeSource : IProjectMenuSource
    {
        public List<ProjectCandidate> Projects { get; set; } = [];

        public DiscoveryProblem? Problem { get; set; }

        public string? Current { get; set; }

        public Dictionary<string, IReadOnlyList<string>> Setup { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> SetupAsked { get; } = [];

        public int Lists { get; private set; }

        public MenuListing List()
        {
            Lists++;
            return new MenuListing(new DiscoveryResult(Problem is null ? [.. Projects] : [], Problem), Root, Current);
        }

        public SetupLinesResult SetupLines(string path)
        {
            SetupAsked.Add(path);
            return SetupLinesResult.FromLines(Setup.GetValueOrDefault(path) ?? []);
        }
    }
}
