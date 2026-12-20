using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Store;

namespace MarsTown.Game.Menu;

/// <summary>The steps a switch runs, in the order of contracts/provisioning.md "Switch order"; the game gives the real ones, tests fakes.</summary>
public sealed record SwitchSteps(
    Func<string, ProjectCandidate?> Check,
    Func<string, ProvisioningPlan> Plan,
    Func<ProvisioningPlan, ProvisioningReport> Apply,
    Action<string> Sync,
    Func<string, ProjectSession> Open);

/// <summary>What a switch did: whether the project changed, and the log lines it wrote.</summary>
public sealed record SwitchResult(bool Switched, IReadOnlyList<string> Lines);

/// <summary>
/// Switches the game to another project live (016 US2, FR-008, FR-009, contracts/provisioning.md "Switch order"):
/// check, plan, apply when something is missing and the developer confirmed it (D2), the first status sync, the new
/// session, the swap, then the settings and the log lines. Every step that can fail runs before the swap, so a
/// failure leaves the open project and the settings as they were and logs one line in the open project's ticker.
/// </summary>
public sealed class ProjectSwitcher(ProjectHost host, MenuSettings settings, SwitchSteps steps)
{
    private readonly ProjectHost host = host ?? throw new ArgumentNullException(nameof(host));
    private readonly MenuSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly SwitchSteps steps = steps ?? throw new ArgumentNullException(nameof(steps));

    public SwitchResult Switch(string path, bool confirmed)
    {
        var name = MenuLogLines.NameOf(path);
        if (MenuSettings.SamePath(path, host.Folder))
        {
            return Stay(MenuLogLines.Already(MenuLogLines.NameOf(host.Folder)));
        }

        if (steps.Check(path) is not { Setup: not ProjectSetup.NoSpecs })
        {
            return Failed(name, "it is not a git project with specs directly under the projects folder");
        }

        ProvisioningPlan plan;
        try
        {
            plan = steps.Plan(path);
        }
        catch (Exception e) when (e is ProjectNotUsableException or StoreException or IOException or UnauthorizedAccessException)
        {
            return Failed(name, e.Message);
        }

        var added = 0;
        if (!plan.NothingToDo)
        {
            if (!confirmed)
            {
                return Failed(name, "its setup was not confirmed");
            }

            var report = steps.Apply(plan);
            if (!report.Ok)
            {
                return SetupFailed(name, report);
            }

            added = report.FilesCreated;
        }

        steps.Sync(path);
        ProjectSession next;
        try
        {
            next = steps.Open(path);
        }
        catch (Exception e) when (e is StoreException or IOException or UnauthorizedAccessException)
        {
            return Failed(name, e.Message);
        }

        host.Swap(path, next);
        var lines = new List<string> { MenuLogLines.Opened(name) };
        if (added > 0)
        {
            lines.Add(MenuLogLines.Added(added, name));
        }

        if (settings.Remember(path) is { Ok: false } written)
        {
            lines.Add(MenuLogLines.NotRemembered(written.Reason ?? "unknown reason"));
        }

        lines.ForEach(next.Map.AddNote);
        return new SwitchResult(true, lines);
    }

    private SwitchResult Failed(string name, string reason) =>
        Stay(MenuLogLines.SwitchFailed(name, reason, MenuLogLines.NameOf(host.Folder)));

    /// <summary>The item that stopped the run: the failed one that was neither rolled back nor left unrun.</summary>
    private SwitchResult SetupFailed(string name, ProvisioningReport report)
    {
        var failed = report.Items.FirstOrDefault(i => i.State == ItemState.Failed
            && !(i.Detail ?? string.Empty).StartsWith("rolled back", StringComparison.Ordinal)
            && !(i.Detail ?? string.Empty).StartsWith("not run", StringComparison.Ordinal));
        return Stay(MenuLogLines.SetupFailed(
            name,
            failed is null ? "an item" : $"{failed.Id} {failed.Target}",
            failed?.Detail ?? "unknown cause",
            report.LeftBehind));
    }

    private SwitchResult Stay(string line)
    {
        host.Session.Map.AddNote(line);
        return new SwitchResult(false, [line]);
    }
}
