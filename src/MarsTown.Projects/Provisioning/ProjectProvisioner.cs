using System.Text;
using MarsTown.Store;

namespace MarsTown.Projects.Provisioning;

/// <summary>
/// Makes a git repository with <c>specs/</c> MarsTown-ready by adding NEW FILES ONLY (contracts/provisioning.md, D3):
/// <see cref="Plan"/> writes nothing, <see cref="Apply"/> creates what is missing and rolls back on failure,
/// <see cref="Uninstall"/> removes what the manifest lists and nothing edited.
/// </summary>
public sealed class ProjectProvisioner(IClock clock)
{
    public const string ManifestPath = ".marstown/manifest.json";
    public const string TemporarySuffix = ".marstown-tmp";

    /// <summary>The folders (P8), in the order they are created.</summary>
    private static readonly string[] Folders = [".claude", ".claude/agents", "docs", ".marstown", ".marstown/docs", ".marstown/tools"];

    /// <summary>The new files (P1 to P6) and their templates, in the contract order.</summary>
    private static readonly (string Id, string Target, string Template)[] Files =
    [
        ("P1", ".claude/agents/picard.md", Templates.Picard),
        ("P2", "docs/Characters.md", Templates.Characters),
        ("P3", ".marstown/docs/Agent_Project.md", Templates.AgentProject),
        ("P4", ".marstown/docs/colony-report-template.md", Templates.ReportTemplate),
        ("P5", ".marstown/tools/marstown.ps1", Templates.Shim),
        ("P6", ".marstown/tools/log-quota.ps1", Templates.LogQuota),
    ];

    /// <summary>
    /// The ignore lines checked by P7: the line to add and the lines that count as present. Only <c>dev_tools/</c>:
    /// <c>.marstown/</c> need not be ignored (developer, 2026-12-16, T054).
    /// </summary>
    private static readonly (string Line, string[] Accepted)[] IgnoreLines =
    [
        ("dev_tools/", ["dev_tools", "dev_tools/", "/dev_tools", "/dev_tools/"]),
    ];

    /// <summary>The items to add; writes nothing. Throws <see cref="ProjectNotUsableException"/> for an unusable folder.</summary>
    public ProvisioningPlan Plan(string project, IProjectFileSystem fs, IRepositoryProbe probe, IStoreProvisioner store)
    {
        var repository = Usable(project, fs, probe);
        var items = new List<ProvisioningItem>();
        items.AddRange(Folders.Select(folder =>
            new ProvisioningItem("P8", folder, ItemMode.Folder, fs.DirectoryExists(Full(project, folder)) ? ItemState.Present : ItemState.Missing, null)));
        items.AddRange(Files.Select(file =>
            new ProvisioningItem(file.Id, file.Target, ItemMode.Create, fs.FileExists(Full(project, file.Target)) ? ItemState.Present : ItemState.Missing, null)));
        items.AddRange(IgnoreChecks(project, fs));
        items.Add(new ProvisioningItem("P11", ManifestPath, ItemMode.Manifest,
            fs.FileExists(Full(project, ManifestPath)) && items.All(i => i.State != ItemState.Missing) ? ItemState.Present : ItemState.Missing, null));
        items.Add(new ProvisioningItem("P9", repository.DatabasePath, ItemMode.EnsureStore, store.Schema(repository) switch
        {
            DatabaseSchema.Missing => ItemState.Missing,
            DatabaseSchema.Older => ItemState.Outdated,
            _ => ItemState.Present,
        }, null));
        return new ProvisioningPlan(project, repository, [.. items.Select(WithPlanDetail)]);
    }

    /// <summary>Creates the missing items in order; on a failure removes what this run created (FR-018).</summary>
    public ProvisioningReport Apply(ProvisioningPlan plan, IProjectFileSystem fs, IStoreProvisioner store)
    {
        var run = new ApplyRun(plan, fs, store, clock);
        return run.Execute();
    }

    /// <summary>Reads the manifest and checks each listed item's hash; writes nothing.</summary>
    public UninstallPlan PlanUninstall(string project, IProjectFileSystem fs, IRepositoryProbe probe) =>
        Uninstaller.Plan(project, fs, probe);

    /// <summary>Removes the unedited manifest items, then the empty folders, the manifest and, when asked and confirmed, the store.</summary>
    public UninstallReport Uninstall(UninstallPlan plan, IProjectFileSystem fs, bool removeStore, bool confirmed, IStoreProvisioner store) =>
        Uninstaller.Run(plan, fs, removeStore, confirmed, store);

    internal static string Full(string project, string relative) =>
        Path.Combine(project, relative.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>The bytes a file item gets: the template, with the quota tool's own path rewritten to its <c>.marstown/</c> location.</summary>
    internal static byte[] ContentOf(string template)
    {
        var bytes = Templates.Bytes(template);
        return template == Templates.LogQuota
            ? Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace(" tools/log-quota.ps1", " .marstown/tools/log-quota.ps1", StringComparison.Ordinal))
            : bytes;
    }

    internal static string TemplateOf(string target) => Files.Single(f => f.Target == target).Template;

    private static RepositoryInfo Usable(string project, IProjectFileSystem fs, IRepositoryProbe probe)
    {
        if (!fs.DirectoryExists(project))
        {
            throw new ProjectNotUsableException($"the folder '{project}' does not exist");
        }

        var repository = probe.Locate(project)
            ?? throw new ProjectNotUsableException($"'{project}' is not a git repository");
        if (!string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(repository.WorktreePath)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(project)),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectNotUsableException($"'{project}' is not the top folder of its git repository ({repository.WorktreePath})");
        }

        return fs.DirectoryExists(Full(project, "specs"))
            ? repository
            : throw new ProjectNotUsableException($"'{project}' has no specs folder");
    }

    /// <summary>P7: reads <c>.gitignore</c> (read only) for the two lines; the file is never written.</summary>
    private static IEnumerable<ProvisioningItem> IgnoreChecks(string project, IProjectFileSystem fs)
    {
        var path = Full(project, ".gitignore");
        var lines = fs.FileExists(path)
            ? Encoding.UTF8.GetString(fs.ReadAllBytes(path)).Split('\n').Select(l => l.Trim()).ToHashSet(StringComparer.Ordinal)
            : [];
        return IgnoreLines.Select(ignore => ignore.Accepted.Any(lines.Contains)
            ? new ProvisioningItem("P7", ".gitignore", ItemMode.Check, ItemState.Present, "ignored")
            : new ProvisioningItem("P7", ".gitignore", ItemMode.Check, ItemState.NeedsManual, $"add to .gitignore: {ignore.Line}"));
    }

    private static ProvisioningItem WithPlanDetail(ProvisioningItem item) => item.Detail is not null ? item : item with
    {
        Detail = item.State switch
        {
            ItemState.Present => "exists",
            ItemState.Outdated => "exists; the store migrates it to the current schema",
            _ => null,
        },
    };
}
