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
    private static readonly string[] Folders = [".claude", ".claude/agents", ".agents", ".agents/skills", ".agents/skills/picard-orchestration", "docs", ".marstown", ".marstown/docs", ".marstown/tools"];

    /// <summary>The report hook script (P12, D18).</summary>
    public const string HookScriptPath = ".marstown/tools/marstown-hook.ps1";

    /// <summary>The hook settings (P13, D18): created when absent; an existing one is never read or merged into.</summary>
    public const string HookSettingsPath = ".claude/settings.local.json";

    /// <summary>The Gemini orchestration skill (P14), reusing the shared <c>.claude/agents/</c> definitions.</summary>
    public const string PicardSkillPath = ".agents/skills/picard-orchestration/SKILL.md";

    /// <summary>The Gemini project instructions file (P15): created when absent; an existing one is skipped.</summary>
    public const string GeminiInstructionsPath = "GEMINI.md";

    /// <summary>The new files (P1 to P6, P12 to P22) and their templates, in the contract order.</summary>
    private static readonly (string Id, string Target, string Template)[] Files =
    [
        ("P1", ".claude/agents/picard.md", Templates.Picard),
        ("P2", "docs/Characters.md", Templates.Characters),
        ("P3", ".marstown/docs/Agent_Project.md", Templates.AgentProject),
        ("P4", ".marstown/docs/colony-report-template.md", Templates.ReportTemplate),
        ("P5", ".marstown/tools/marstown.ps1", Templates.Shim),
        ("P6", ".marstown/tools/log-quota.ps1", Templates.LogQuota),
        ("P12", HookScriptPath, Templates.Hook),
        ("P13", HookSettingsPath, Templates.HookSettings),
        ("P14", PicardSkillPath, Templates.PicardSkill),
        ("P15", GeminiInstructionsPath, Templates.GeminiInstructions),
        ("P16", ".claude/agents/floyd.md", Templates.Floyd),
        ("P17", ".claude/agents/carol.md", Templates.Carol),
        ("P18", ".claude/agents/scrooge.md", Templates.Scrooge),
        ("P19", ".claude/agents/hodor.md", Templates.Hodor),
        ("P20", ".claude/agents/xavier.md", Templates.Xavier),
        ("P21", ".claude/agents/wright.md", Templates.Wright),
        ("P22", "docs/Agent_Workplaces.md", Templates.AgentWorkplaces),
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
        var ours = ListedByManifest(project, fs);
        items.AddRange(Files.Select(file => FileItem(project, file.Id, file.Target, fs, ours)));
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

    /// <summary>
    /// A new file's item: <c>Missing</c> or <c>Present</c>; an existing hook settings file is <c>NeedsManual</c> with the
    /// exact JSON to merge by hand (FR-031, FR-032), unless MarsTown's own manifest lists it as created by MarsTown.
    /// Only its existence is tested: it is never read.
    /// </summary>
    private static ProvisioningItem FileItem(string project, string id, string target, IProjectFileSystem fs, IReadOnlySet<string> ours) =>
        !fs.FileExists(Full(project, target)) ? new ProvisioningItem(id, target, ItemMode.Create, ItemState.Missing, null)
        : target == HookSettingsPath && !ours.Contains(target) ? new ProvisioningItem(id, target, ItemMode.Create, ItemState.NeedsManual, $"merge into {HookSettingsPath}: {HooksJson()}")
        : new ProvisioningItem(id, target, ItemMode.Create, ItemState.Present, null);

    /// <summary>The paths MarsTown's manifest says MarsTown created; none when there is no readable manifest.</summary>
    private static IReadOnlySet<string> ListedByManifest(string project, IProjectFileSystem fs)
    {
        var path = Full(project, ManifestPath);
        if (!fs.FileExists(path))
        {
            return new HashSet<string>();
        }

        try
        {
            var manifest = InstallManifest.Read(fs.ReadAllBytes(path));
            return manifest is null ? new HashSet<string>() : manifest.Items.Select(i => i.Path).ToHashSet(StringComparer.Ordinal);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new HashSet<string>();
        }
    }

    /// <summary>The hook settings template on one line.</summary>
    private static string HooksJson() => System.Text.Json.Nodes.JsonNode.Parse(Templates.Bytes(Templates.HookSettings))!.ToJsonString();

    /// <summary>P7: reads <c>.gitignore</c> (read only) for the two lines; the file is never written.</summary>
    private static IEnumerable<ProvisioningItem> IgnoreChecks(string project, IProjectFileSystem fs)
    {
        var path = Full(project, ".gitignore");
        var lines = fs.FileExists(path)
            ? Encoding.UTF8.GetString(fs.ReadAllBytes(path)).TrimStart('\uFEFF').Split('\n').Select(l => l.Trim()).ToHashSet(StringComparer.Ordinal)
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
