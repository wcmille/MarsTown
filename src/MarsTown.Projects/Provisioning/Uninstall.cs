using MarsTown.Store;

namespace MarsTown.Projects.Provisioning;

/// <summary>What uninstall does with a manifest item (D17).</summary>
public enum UninstallAction
{
    /// <summary>Unchanged since provisioning: removed.</summary>
    Remove,

    /// <summary>Its hash differs from the manifest's: kept and reported.</summary>
    KeepEdited,

    /// <summary>Already gone: reported.</summary>
    KeepMissing,

    /// <summary>A folder that still holds something MarsTown did not create: kept.</summary>
    KeepNotEmpty,
}

/// <summary>One manifest item and what uninstall does with it.</summary>
public sealed record UninstallItem(string Id, string Path, string Mode, UninstallAction Action);

/// <summary>The uninstall plan, read from <c>.marstown/manifest.json</c>; <see cref="Refusal"/> says why nothing can be removed.</summary>
public sealed record UninstallPlan(string Project, RepositoryInfo? Repository, IReadOnlyList<UninstallItem> Items, string? Refusal);

/// <summary>The outcome of an uninstall.</summary>
public sealed record UninstallReport(
    bool Ok,
    string Project,
    IReadOnlyList<UninstallItem> Items,
    IReadOnlyList<string> LeftBehind,
    bool StoreRemoved,
    string Message);
