using MarsTown.Store;

namespace MarsTown.Projects.Provisioning;

/// <summary>What an item does (data-model "Provisioning plan and report").</summary>
public enum ItemMode
{
    /// <summary>A folder created when absent (P8).</summary>
    Folder,

    /// <summary>A new file created when absent (P1 to P6); a copy is a create whose content is a repository file.</summary>
    Create,

    /// <summary>A read-only check that may ask for a manual step (P7).</summary>
    Check,

    /// <summary>The install manifest (P11).</summary>
    Manifest,

    /// <summary>The colony database (P9).</summary>
    EnsureStore,
}

/// <summary>An item's state: <see cref="Present"/>, <see cref="Missing"/>, <see cref="Outdated"/> and <see cref="NeedsManual"/> in a plan; the last four in a report.</summary>
public enum ItemState
{
    Present,
    Missing,

    /// <summary>The colony database exists at an older schema: the store's own code migrates it.</summary>
    Outdated,
    NeedsManual,
    Created,
    Skipped,
    Failed,
}

/// <summary>One item of the inventory (contracts/provisioning.md), with its target relative to the project (forward slashes) or the store path.</summary>
public sealed record ProvisioningItem(string Id, string Target, ItemMode Mode, ItemState State, string? Detail)
{
    /// <summary>The printed result (FR-031): the would- forms for a plan, the four results for a report.</summary>
    public string Result => State switch
    {
        ItemState.Present or ItemState.Outdated => "would-skip",
        ItemState.Missing => "would-create",
        ItemState.NeedsManual => "needs-manual",
        ItemState.Created => "created",
        ItemState.Skipped => "skipped",
        _ => "failed",
    };

    /// <summary>The result as printed in a plan (<c>--check</c>): needs-manual becomes would-need-manual.</summary>
    public string PlanResult => State == ItemState.NeedsManual ? "would-need-manual" : Result;

    /// <summary>One output line: <c>&lt;result&gt; &lt;id&gt; &lt;path&gt; &lt;detail&gt;</c>.</summary>
    public string Line(bool plan) => $"{(plan ? PlanResult : Result)} {Id} {Target} {Detail}".TrimEnd();
}

/// <summary>The items to add to a project, computed without writing (the <c>--check</c> view and the confirm list, D2).</summary>
public sealed record ProvisioningPlan(string Project, RepositoryInfo Repository, IReadOnlyList<ProvisioningItem> Items)
{
    /// <summary>True when nothing would be written: no item is missing and the database is current.</summary>
    public bool NothingToDo => Items.All(i => i.State is ItemState.Present or ItemState.NeedsManual);
}

/// <summary>The outcome of <see cref="ProjectProvisioner.Apply"/>: each item's result and what a failed rollback left behind.</summary>
public sealed record ProvisioningReport(bool Ok, string Project, IReadOnlyList<ProvisioningItem> Items, IReadOnlyList<string> LeftBehind)
{
    /// <summary>The files this run created (the log line "added", the database not counted).</summary>
    public int FilesCreated => Items.Count(i => i.State == ItemState.Created && i.Mode is ItemMode.Create or ItemMode.Manifest);
}

/// <summary>The folder cannot be provisioned: not a git repository's top folder, or no <c>specs/</c> (exit code 2).</summary>
public sealed class ProjectNotUsableException(string message) : Exception(message);
