using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Game.Tests.Floyd;

/// <summary>
/// Performance G12: a switch from the menu runs its steps (check, plan, setup, sync, the new session's reads) on the
/// runner, not on the game thread; the open project stays on screen until they finish, and a later frame swaps.
/// </summary>
public sealed class BackgroundSwitchTests
{
    private const string Root = @"C:\GitProjects";
    private static readonly string Alpha = Path.Combine(Root, "Alpha");
    private static readonly string Beta = Path.Combine(Root, "Beta");

    private readonly List<string> trace = [];
    private readonly HeldWork work = new();
    private readonly ProjectHost host = new(Alpha, new ProjectSession(Map(), null));
    private readonly ProjectMenu menu;

    public BackgroundSwitchTests()
    {
        var settings = new MenuSettings(new CountingSettings { Current = new ProjectSettings(Root, Alpha, null) }, null);
        var steps = new SwitchSteps(
            p =>
            {
                trace.Add("check");
                return new ProjectCandidate("Beta", p, false, ProjectSetup.Ready);
            },
            p =>
            {
                trace.Add("plan");
                return new ProvisioningPlan(p, new RepositoryInfo(p + @"\.git", p, "main"), []);
            },
            _ => throw new InvalidOperationException("nothing to apply"),
            _ => trace.Add("sync"),
            _ =>
            {
                trace.Add("open");
                return new ProjectSession(Map(), null);
            });
        var controller = new ProjectMenuController(new GameMenuSource(settings, new MemoryFileSystem(), host, _ => throw new ProjectNotUsableException("no")));
        menu = new ProjectMenu(host, controller, new ProjectSwitcher(host, settings, steps, work));
    }

    private static MapSession Map() => new(() => new ColonySnapshot("{}", "[]"));

    [Fact]
    public void A_switch_runs_its_steps_on_the_runner_and_the_open_project_stays_until_they_finish()
    {
        menu.Do(new MenuAction.Switch(Beta, Confirmed: false));

        Assert.Empty(trace);
        Assert.Equal((Alpha, 0, 1), (host.Folder, host.Swaps, work.Waiting));

        work.Finish();
        menu.Update();

        Assert.Equal(["check", "plan", "sync", "open"], trace);
        Assert.Equal((Beta, 1), (host.Folder, host.Swaps));
    }

    [Fact]
    public void A_second_switch_while_one_runs_starts_nothing()
    {
        menu.Do(new MenuAction.Switch(Beta, Confirmed: false));
        menu.Do(new MenuAction.Switch(Path.Combine(Root, "Gamma"), Confirmed: false));

        Assert.Equal(1, work.Waiting);
        work.Finish();
        menu.Update();

        Assert.Equal((Beta, 1), (host.Folder, host.Swaps));
    }
}
