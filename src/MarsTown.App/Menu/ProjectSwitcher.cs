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
/// From the menu the steps up to the new session run on the runner; the swap, the settings and the lines on the game thread.
/// </summary>
public sealed class ProjectSwitcher(ProjectHost host, MenuSettings settings, SwitchSteps steps, IWorkRunner? work = null)
{
    private readonly ProjectHost host = host ?? throw new ArgumentNullException(nameof(host));
    private readonly MenuSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly SwitchSteps steps = steps ?? throw new ArgumentNullException(nameof(steps));
    private readonly IWorkRunner work = work ?? InlineWork.Instance;
    private Task<Prepared>? pending;

    /// <summary>The steps' outcome, made off the game thread: the new session, or why the switch stays.</summary>
    private sealed record Prepared(string Path, ProjectSession? Next, int Added = 0, string? Reason = null, ProvisioningReport? Setup = null);

    /// <summary>The whole switch at once, on the calling thread.</summary>
    public SwitchResult Switch(string path, bool confirmed) =>
        MenuSettings.SamePath(path, host.Folder) ? Already() : Finish(Prepare(path, confirmed));

    /// <summary>
    /// Starts a switch whose steps run on the runner (performance G12): the open project stays on screen until
    /// <see cref="Collect"/> swaps. Null while the steps run; a switch asked for while one runs starts nothing.
    /// </summary>
    public SwitchResult? Start(string path, bool confirmed)
    {
        if (pending is not null)
        {
            return null;
        }

        if (MenuSettings.SamePath(path, host.Folder))
        {
            return Already();
        }

        // The settings are read here, on the game thread, which also reads them for the menu's list.
        _ = settings.Current;
        pending = work.Run(() => Prepare(path, confirmed));
        return Collect();
    }

    /// <summary>On the game thread: finishes the switch whose steps are done; null when there is none.</summary>
    public SwitchResult? Collect()
    {
        if (pending is not { IsCompleted: true } done)
        {
            return null;
        }

        pending = null;
        return Finish(done.GetAwaiter().GetResult());
    }

    private SwitchResult Already() => Stay(MenuLogLines.Already(MenuLogLines.NameOf(host.Folder)));

    /// <summary>Check, plan, apply when confirmed, sync and open; touches neither the open project nor the settings.</summary>
    private Prepared Prepare(string path, bool confirmed)
    {
        if (steps.Check(path) is not { Setup: not ProjectSetup.NoSpecs })
        {
            return new Prepared(path, null, Reason: "it is not a git project with specs directly under the projects folder");
        }

        ProvisioningPlan plan;
        try
        {
            plan = steps.Plan(path);
        }
        catch (Exception e) when (e is ProjectNotUsableException or StoreException or IOException or UnauthorizedAccessException)
        {
            return new Prepared(path, null, Reason: e.Message);
        }

        var added = 0;
        if (!plan.NothingToDo)
        {
            if (!confirmed)
            {
                return new Prepared(path, null, Reason: "its setup was not confirmed");
            }

            var report = steps.Apply(plan);
            if (!report.Ok)
            {
                return new Prepared(path, null, Setup: report);
            }

            added = report.FilesCreated;
        }

        steps.Sync(path);
        try
        {
            return new Prepared(path, steps.Open(path), added);
        }
        catch (Exception e) when (e is StoreException or IOException or UnauthorizedAccessException)
        {
            return new Prepared(path, null, Reason: e.Message);
        }
    }

    /// <summary>On the game thread: the swap, the settings and the log lines, or the line that says why it stays.</summary>
    private SwitchResult Finish(Prepared prepared)
    {
        var (path, added) = (prepared.Path, prepared.Added);
        var name = MenuLogLines.NameOf(path);
        if (prepared.Setup is { } report)
        {
            return SetupFailed(name, report);
        }

        if (prepared.Next is not { } next)
        {
            return Failed(name, prepared.Reason ?? "unknown reason");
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
