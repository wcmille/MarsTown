using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>016 T029 (US1 sc.4 to sc.6, US4 sc.3, sc.5, sc.6, US6 sc.3, sc.4, FR-005 to FR-007, FR-021): the project dialog.</summary>
public sealed class MenuDialogTests
{
    private const string Root = @"C:\GitProjects";

    internal static readonly MenuRow[] ThreeRows =
    [
        new("Alpha", MenuRowState.Ready, false, true),
        new("Beta", MenuRowState.NeedsSetup, false, false),
        new("Gamma", MenuRowState.NoSpecs, false, false),
    ];

    internal static MenuState List(IReadOnlyList<MenuRow> rows, int selected = 0, int scroll = 0, string? message = null) =>
        new(MenuMode.List, rows, selected, scroll, @"C:\GitProjects\Alpha", Root, message, [], rows.Count > 0 && selected >= 0, false);

    private static Scene Build(MenuState menu, SceneSize? size = null) => MenuButtonTests.Build(menu, size ?? SceneSize.Default);

    private static Bounds BoxOf(IEnumerable<Point2> points) =>
        new(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y));

    private static IEnumerable<Primitive> Row(Scene scene, int n) => scene.Primitives.Where(p => p.ObjectId == $"menu:row:{n}");

    private static IEnumerable<string> Texts(IEnumerable<Primitive> primitives) => primitives.OfType<TextPrimitive>().Select(t => t.Text);

    [Theory]
    [InlineData(1280, 720, 400, 172)]
    [InlineData(640, 480, 80, 52)]
    public void The_dialog_is_480_by_376_and_centered_and_the_backdrop_covers_the_window(int width, int height, int left, int top)
    {
        var scene = Build(List(ThreeRows), new SceneSize(width, height));

        var dialog = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "menu_dialog");
        Assert.Equal(new Bounds(left, top, left + 480, top + 376), BoxOf(dialog.Points));
        Assert.Equal("menu:dialog", dialog.ObjectId);
        var backdrop = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "menu_backdrop");
        Assert.Equal(new Bounds(0, 0, width, height), BoxOf(backdrop.Points));
        Assert.Equal("menu:backdrop", backdrop.ObjectId);
        Assert.All(scene.Primitives.Where(p => p.Part.StartsWith("menu_", StringComparison.Ordinal) && p.Part != "menu_backdrop" && p.ObjectId != "menu:button").OfType<PolygonPrimitive>(),
            p => Assert.True(BoxOf(p.Points).Left >= left && BoxOf(p.Points).Right <= left + 480 && BoxOf(p.Points).Top >= top && BoxOf(p.Points).Bottom <= top + 376, $"{p.Part} {BoxOf(p.Points)}"));
    }

    [Fact]
    public void The_dialog_primitives_are_the_last_in_the_scene()
    {
        var scene = Build(List(ThreeRows));

        var first = scene.Primitives.ToList().FindIndex(p => p.Part == "menu_backdrop");
        Assert.True(first > 0);
        Assert.All(scene.Primitives.Skip(first), p => Assert.Equal(MenuLayout.Kind, p.Kind));
    }

    [Fact]
    public void The_title_and_the_root_are_drawn()
    {
        var texts = Texts(Build(List(ThreeRows)).Primitives).ToList();

        Assert.Contains("Projects", texts);
        Assert.Contains(Root, texts);
    }

    [Fact]
    public void Each_row_state_shows_its_mark_and_words()
    {
        var scene = Build(List(ThreeRows));

        Assert.Contains("Alpha", Texts(Row(scene, 0)));
        Assert.Contains("current", Texts(Row(scene, 0)));
        Assert.Contains(Row(scene, 0), p => p.Part == "menu_current");
        Assert.Contains(Row(scene, 0), p => p.Part == "menu_selected");
        Assert.Contains(Row(scene, 1), p => p.Part == "menu_setup_icon");
        Assert.Contains("needs setup", Texts(Row(scene, 1)));
        Assert.Contains("no specs yet", Texts(Row(scene, 2)));
        Assert.DoesNotContain(Row(scene, 2), p => p.Part == "menu_setup_icon");
        Assert.DoesNotContain(Row(scene, 1), p => p.Part == "menu_current");
        Assert.All(Enumerable.Range(0, 3), n => Assert.Contains(Row(scene, n), p => p.Part == "menu_row"));
    }

    [Fact]
    public void A_row_with_no_specs_never_shows_the_selected_state()
    {
        var scene = Build(List(ThreeRows, selected: 2));

        Assert.DoesNotContain(scene.Primitives, p => p.Part == "menu_selected");
    }

    [Fact]
    public void A_worktree_row_shows_the_suffix()
    {
        var scene = Build(List([new("Main-wt", MenuRowState.Ready, true, false)]));

        Assert.Contains("Main-wt (worktree)", Texts(Row(scene, 0)));
    }

    [Fact]
    public void More_than_ten_rows_show_ten_and_the_counts_above_and_below()
    {
        var rows = Enumerable.Range(0, 25).Select(i => new MenuRow($"P{i:D2}", MenuRowState.Ready, false, false)).ToList();

        var scene = Build(List(rows, selected: 7, scroll: 5));

        Assert.Equal(Enumerable.Range(5, 10), Enumerable.Range(0, 25).Where(n => Row(scene, n).Any()));
        Assert.Contains("5 more above", Texts(scene.Primitives.Where(p => p.ObjectId == "menu:scroll-up")));
        Assert.Contains("10 more below", Texts(scene.Primitives.Where(p => p.ObjectId == "menu:scroll-down")));
        var row7 = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "menu:row:7" && p.Part == "menu_row");
        Assert.Equal(new Bounds(416, 172 + 40 + (2 * 28), 864, 172 + 40 + (3 * 28)), BoxOf(row7.Points));
    }

    [Fact]
    public void Ten_rows_or_fewer_show_no_more_lines()
    {
        var scene = Build(List(ThreeRows));

        Assert.DoesNotContain(scene.Primitives, p => p.Part == "menu_more");
    }

    [Fact]
    public void A_message_with_a_line_break_is_drawn_on_one_line()
    {
        var scene = Build(List([], selected: -1, message: "No git projects\nwere found."));

        Assert.Equal(["No git projects were found."], Texts(scene.Primitives.Where(p => p.Part == "menu_message")));
    }

    [Fact]
    public void An_empty_list_shows_the_message_and_a_dashed_ok()
    {
        var scene = Build(List([], selected: -1, message: @"No git projects were found in C:\GitProjects."));

        Assert.Contains(@"No git projects were found in C:\GitProjects.", Texts(scene.Primitives.Where(p => p.Part == "menu_message")));
        var ok = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "menu:ok" && p.Part == "menu_ok");
        Assert.True(ok.Dashed);
        Assert.False(Build(List(ThreeRows)).Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "menu:ok" && p.Part == "menu_ok").Dashed);
        Assert.Contains(scene.Primitives, p => p.ObjectId == "menu:cancel" && p.Part == "menu_cancel");
    }

    [Fact]
    public void The_current_folder_is_named_when_no_row_is_current()
    {
        var rows = ThreeRows.Select(r => r with { IsCurrent = false }).ToList();

        var texts = Texts(Build(List(rows) with { Current = @"D:\Other\Project" }).Primitives).ToList();

        Assert.Contains(@"Current: D:\Other\Project", texts);
        Assert.DoesNotContain(@"Current: C:\GitProjects\Alpha", Texts(Build(List(ThreeRows)).Primitives));
    }

    [Fact]
    public void The_confirm_mode_names_the_project_and_lists_one_line_per_item()
    {
        string[] items = ["create .claude/agents/picard.md", "create .marstown/tools/marstown.ps1", "create .marstown/manifest.json", "create the colony database"];
        var menu = List(ThreeRows, selected: 1) with { Mode = MenuMode.Confirm, SetupItems = items };

        var scene = Build(menu);

        var lines = Texts(scene.Primitives.Where(p => p.Part == "menu_setup_list")).ToList();
        Assert.Contains("Setup needed for Beta", lines);
        Assert.All(items, item => Assert.Contains(item, lines));
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "menu_row");
        Assert.Contains(scene.Primitives, p => p.ObjectId == "menu:ok");
        Assert.Contains(scene.Primitives, p => p.ObjectId == "menu:cancel");
    }

    [Fact]
    public void A_long_or_unicode_name_is_clipped_to_the_row_with_an_ellipsis()
    {
        var name = string.Concat(Enumerable.Repeat("Very-long-project-name-", 6)) + "é";
        var scene = Build(List([new(name, MenuRowState.NeedsSetup, false, true)]));

        var text = Row(scene, 0).OfType<TextPrimitive>().Single(t => t.Part == "menu_row_name");
        Assert.EndsWith("...", text.Text, StringComparison.Ordinal);
        Assert.True(text.Position.X + BitmapFont.Measure(text.Text, 1).Width < 864);
        var words = Row(scene, 0).OfType<TextPrimitive>().Where(t => t.Part != "menu_row_name").ToList();
        Assert.All(words, w => Assert.True(w.Position.X > text.Position.X + BitmapFont.Measure(text.Text, 1).Width));
    }

    [Fact]
    public void The_closed_menu_draws_no_dialog()
    {
        var scene = Build(MenuState.Closed(Root));

        Assert.DoesNotContain(scene.Primitives, p => p.Part is "menu_backdrop" or "menu_dialog");
    }

    [Fact]
    public void The_same_state_gives_the_same_scene()
    {
        Assert.Equal(Build(List(ThreeRows)), Build(List(ThreeRows)));
    }
}
