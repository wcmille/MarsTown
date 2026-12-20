using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Scene;
using MarsTown.Scene.Menu;
using MarsTown.Store;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T033 (US2 sc.1 to sc.6, US6 sc.1, FR-008, FR-009, FR-014, SC-002, contracts/provisioning.md "Switch order").</summary>
public sealed class ProjectSwitcherTests
{
    private const string Root = @"C:\GitProjects";
    private static readonly string Alpha = Path.Combine(Root, "Alpha");
    private static readonly string Beta = Path.Combine(Root, "Beta");

    private readonly List<string> trace = [];
    private readonly FakeSettings settings;
    private readonly ProjectHost host;
    private ProvisioningPlan plan;
    private ProvisioningReport? report;
    private Exception? planFailure;
    private Exception? openFailure;
    private ProjectSetup betaSetup = ProjectSetup.Ready;

    public ProjectSwitcherTests()
    {
        settings = new FakeSettings(trace) { Current = new ProjectSettings(Root, Alpha, @"C:\Tools\marstown.dll") };
        host = new ProjectHost(Alpha, new ProjectSession(Session("three-specs.json"), null));
        host.Session.Map.Update(TimeSpan.Zero, focused: false);
        host.Session.Map.AddNote("an old line of Alpha");
        host.Session.Map.Menu = MenuState.Closed(Root);
        plan = Plan(ItemState.Present);
    }

    private static MapSession Session(string fixture)
    {
        var colony = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        return new MapSession(() => new ColonySnapshot(colony, "{\"rows\":[]}"));
    }

    private static ProvisioningPlan Plan(ItemState state) => new(Beta, new RepositoryInfo(Beta + @"\.git", Beta, "main"),
    [
        new ProvisioningItem("P8", ".marstown", ItemMode.Folder, state, null),
        new ProvisioningItem("P5", ".marstown/tools/marstown.ps1", ItemMode.Create, state, null),
        new ProvisioningItem("P11", ".marstown/manifest.json", ItemMode.Manifest, state, null),
        new ProvisioningItem("P9", Beta + @"\.git\marstown\colony.db", ItemMode.EnsureStore, state, null),
    ]);

    private static ProvisioningReport Created() => new(true, Beta,
    [
        new ProvisioningItem("P8", ".marstown", ItemMode.Folder, ItemState.Created, null),
        new ProvisioningItem("P5", ".marstown/tools/marstown.ps1", ItemMode.Create, ItemState.Created, "1 KiB"),
        new ProvisioningItem("P11", ".marstown/manifest.json", ItemMode.Manifest, ItemState.Created, "1 KiB"),
        new ProvisioningItem("P9", "db", ItemMode.EnsureStore, ItemState.Created, null),
    ], []);

    private ProjectSwitcher Switcher() => new(host, new MenuSettings(settings, null), new SwitchSteps(
        path =>
        {
            trace.Add("check");
            return path.StartsWith(Root, StringComparison.OrdinalIgnoreCase) && !path.EndsWith("Gone", StringComparison.Ordinal)
                ? new ProjectCandidate(Path.GetFileName(path), path, false, betaSetup)
                : null;
        },
        path =>
        {
            trace.Add("plan");
            if (planFailure is not null)
            {
                throw planFailure;
            }

            return path.EndsWith("Broken", StringComparison.Ordinal) ? throw new ProjectNotUsableException("'Broken' is not a git repository") : plan;
        },
        p =>
        {
            trace.Add("apply");
            return report ?? Created();
        },
        path => trace.Add("sync"),
        path =>
        {
            trace.Add("open");
            if (openFailure is not null)
            {
                throw openFailure;
            }

            var session = Session("progress.json");
            return new ProjectSession(session, null);
        }));

    private static IEnumerable<string> TickerTexts(MapSession session) =>
        session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text);

    private List<string> Notes(MapSession session)
    {
        session.Update(TimeSpan.FromHours(1), focused: true);
        return [.. TickerTexts(session)];
    }

    [Fact]
    public void A_good_switch_runs_check_plan_apply_sync_open_swap_write_in_order_and_logs_opened_and_added()
    {
        plan = Plan(ItemState.Missing);
        var old = host.Session;

        var result = Switcher().Switch(Beta, confirmed: true);

        Assert.True(result.Switched);
        Assert.Equal(["check", "plan", "apply", "sync", "open", "write"], trace);
        Assert.Equal(1, host.Swaps);
        Assert.Equal(Beta, host.Folder);
        Assert.NotSame(old, host.Session);
        Assert.Equal(["Opened project Beta.", "Added 2 files to Beta; commit them when you wish."], result.Lines);
        Assert.Equal(new ProjectSettings(Root, Beta, @"C:\Tools\marstown.dll"), settings.Current);
    }

    [Fact]
    public void A_ready_project_is_not_applied_and_logs_only_opened()
    {
        var result = Switcher().Switch(Beta, confirmed: false);

        Assert.Equal(["check", "plan", "sync", "open", "write"], trace);
        Assert.Equal(["Opened project Beta."], result.Lines);
    }

    [Fact]
    public void The_new_scene_holds_nothing_of_the_old_project_and_the_ticker_starts_with_opened()
    {
        Switcher().Switch(Beta, confirmed: false);

        var session = host.Session.Map;
        var lines = Notes(session);
        Assert.DoesNotContain(session.Scene.Primitives, p => p.ObjectId is "building:001-alpha" or "building:002-beta" or "building:003-gamma");
        Assert.Contains(session.Scene.Primitives, p => p.ObjectId == "building:001-none-done");
        Assert.Equal("Opened project Beta.", lines[^1]);
        Assert.DoesNotContain("an old line of Alpha", lines);
        Assert.Contains(session.Scene.Primitives, p => p.Part == "menu_button");
        Assert.Equal(Camera.Default, session.Camera);
    }

    [Fact]
    public void The_window_size_and_full_screen_carry_over_to_the_new_session()
    {
        host.Session.Map.Resize(1600, 900);

        Switcher().Switch(Beta, confirmed: false);

        Assert.Equal(new SceneSize(1600, 900), host.Session.Map.Size);
    }

    [Fact]
    public void A_project_that_fails_the_check_leaves_everything_as_it_was()
    {
        var old = host.Session;

        var result = Switcher().Switch(Path.Combine(Root, "Gone"), confirmed: true);

        Assert.False(result.Switched);
        Assert.Same(old, host.Session);
        Assert.Equal(["check"], trace);
        Assert.Equal(0, settings.Writes);
        var line = Assert.Single(result.Lines);
        Assert.StartsWith("Could not open project Gone: ", line, StringComparison.Ordinal);
        Assert.EndsWith("Still using Alpha.", line, StringComparison.Ordinal);
        Assert.Contains(line, Notes(old.Map));
    }

    [Fact]
    public void A_project_with_no_specs_is_refused()
    {
        betaSetup = ProjectSetup.NoSpecs;

        var result = Switcher().Switch(Beta, confirmed: true);

        Assert.False(result.Switched);
        Assert.Equal(["check"], trace);
    }

    [Fact]
    public void A_plan_that_cannot_be_made_leaves_everything_as_it_was()
    {
        var result = Switcher().Switch(Path.Combine(Root, "Broken"), confirmed: true);

        Assert.False(result.Switched);
        Assert.Equal(["check", "plan"], trace);
        Assert.Equal("Could not open project Broken: 'Broken' is not a git repository. Still using Alpha.", Assert.Single(result.Lines));
    }

    [Theory]
    [InlineData("store")]
    [InlineData("io")]
    [InlineData("access")]
    public void A_plan_that_throws_store_io_or_access_exception_leaves_everything_as_it_was(string kind)
    {
        planFailure = kind switch
        {
            "store" => new StoreException("store failed"),
            "io" => new IOException("io failed"),
            _ => new UnauthorizedAccessException("access denied"),
        };
        var old = host.Session;

        var result = Switcher().Switch(Beta, confirmed: true);

        Assert.False(result.Switched);
        Assert.Same(old, host.Session);
        Assert.Equal(0, host.Swaps);
        Assert.Equal(0, settings.Writes);
        Assert.Equal(["check", "plan"], trace);
        Assert.Equal($"Could not open project Beta: {planFailure.Message}. Still using Alpha.", Assert.Single(result.Lines));
    }

    [Fact]
    public void Setup_that_was_not_confirmed_is_never_applied()
    {
        plan = Plan(ItemState.Missing);

        var result = Switcher().Switch(Beta, confirmed: false);

        Assert.False(result.Switched);
        Assert.Equal(["check", "plan"], trace);
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void A_failed_setup_logs_setup_failed_and_stays()
    {
        plan = Plan(ItemState.Missing);
        report = new ProvisioningReport(false, Beta,
        [
            new ProvisioningItem("P8", ".marstown", ItemMode.Folder, ItemState.Failed, "rolled back: P5 failed"),
            new ProvisioningItem("P5", ".marstown/tools/marstown.ps1", ItemMode.Create, ItemState.Failed, "access denied."),
            new ProvisioningItem("P9", "db", ItemMode.EnsureStore, ItemState.Failed, "not run: P5 failed"),
        ], []);
        var old = host.Session;

        var result = Switcher().Switch(Beta, confirmed: true);

        Assert.False(result.Switched);
        Assert.Same(old, host.Session);
        Assert.Equal(["check", "plan", "apply"], trace);
        Assert.Equal("Could not set up Beta: P5 .marstown/tools/marstown.ps1 failed (access denied). Nothing was changed.", Assert.Single(result.Lines));
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void A_failed_rollback_names_what_was_left_behind()
    {
        plan = Plan(ItemState.Missing);
        report = new ProvisioningReport(false, Beta, [new ProvisioningItem("P5", "x", ItemMode.Create, ItemState.Failed, "disk full")], [@"C:\GitProjects\Beta\.marstown"]);

        var result = Switcher().Switch(Beta, confirmed: true);

        Assert.Equal(@"Could not set up Beta: P5 x failed (disk full). Left behind: C:\GitProjects\Beta\.marstown.", Assert.Single(result.Lines));
    }

    [Fact]
    public void A_session_that_cannot_be_opened_leaves_the_old_one_and_the_settings()
    {
        openFailure = new StoreException("the colony database is locked by another writer; try again");
        var old = host.Session;

        var result = Switcher().Switch(Beta, confirmed: false);

        Assert.False(result.Switched);
        Assert.Same(old, host.Session);
        Assert.Equal(0, host.Swaps);
        Assert.Equal(0, settings.Writes);
        Assert.Equal("Could not open project Beta: the colony database is locked by another writer; try again. Still using Alpha.", Assert.Single(result.Lines));
    }

    [Fact]
    public void A_settings_write_that_fails_still_switches_and_says_so()
    {
        settings.FailWith = "access to the folder is denied";

        var result = Switcher().Switch(Beta, confirmed: false);

        Assert.True(result.Switched);
        Assert.Equal(Beta, host.Folder);
        Assert.Contains("Could not remember the project: access to the folder is denied.", result.Lines);
    }

    [Fact]
    public void The_settings_are_written_only_when_the_project_changed()
    {
        settings.Current = settings.Current with { Project = Beta };
        host.Swap(Path.Combine(Root, "Gamma"), new ProjectSession(Session("progress.json"), null));

        Switcher().Switch(Beta, confirmed: false);

        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void Choosing_the_open_project_does_nothing_but_log_already()
    {
        var old = host.Session;

        var result = Switcher().Switch(@"c:\gitprojects\alpha\", confirmed: false);

        Assert.False(result.Switched);
        Assert.Empty(trace);
        Assert.Same(old, host.Session);
        Assert.Equal(["Already using project Alpha."], result.Lines);
    }

    [Fact]
    public void A_game_opened_by_argument_reads_the_settings_at_the_first_switch_and_keeps_their_other_fields()
    {
        var store = new FakeSettings(trace) { Current = new ProjectSettings(@"D:\Work", null, @"C:\Tools\marstown.dll") };
        var switcher = new ProjectSwitcher(host, new MenuSettings(store, null), new SwitchSteps(
            p => new ProjectCandidate("Beta", p, false, ProjectSetup.Ready), p => plan, p => Created(), p => { }, p => new ProjectSession(Session("progress.json"), null)));

        switcher.Switch(Beta, confirmed: false);

        Assert.Equal(1, store.Reads);
        Assert.Equal(new ProjectSettings(@"D:\Work", Beta, @"C:\Tools\marstown.dll"), store.Current);
    }

    private sealed class FakeSettings(List<string> trace) : ISettingsStore
    {
        public ProjectSettings Current { get; set; } = ProjectSettings.Default;

        public string? FailWith { get; set; }

        public int Reads { get; private set; }

        public int Writes { get; private set; }

        public SettingsRead Read()
        {
            Reads++;
            return new SettingsRead(SettingsState.Valid, Current);
        }

        public SettingsWrite Write(ProjectSettings settings)
        {
            trace.Add("write");
            Writes++;
            if (FailWith is not null)
            {
                return new SettingsWrite(false, FailWith);
            }

            Current = settings;
            return new SettingsWrite(true, null);
        }
    }
}
