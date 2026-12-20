using MarsTown.Store;

namespace MarsTown.Projects.Provisioning;

/// <summary>
/// One <see cref="ProjectProvisioner.Apply"/>: creates the missing items in the plan's order, records what it made,
/// and on the first failure removes it again in reverse order (contracts/provisioning.md Rules 2 to 4).
/// </summary>
internal sealed class ApplyRun(ProvisioningPlan plan, IProjectFileSystem fs, IStoreProvisioner store, IClock clock)
{
    /// <summary>Paths this run made, in order: (absolute path, is a folder).</summary>
    private readonly List<(string Path, bool Folder)> made = [];
    private readonly List<ManifestEntry> entries = [];
    private (string Path, byte[] Old)? replacedManifest;
    private bool createdStore;

    public ProvisioningReport Execute()
    {
        var results = new List<ProvisioningItem>();
        for (var index = 0; index < plan.Items.Count; index++)
        {
            var item = plan.Items[index];
            try
            {
                results.Add(Do(item));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or StoreException)
            {
                var leftBehind = Rollback();
                var cause = $"{item.Id} failed";
                var report = results.Select(r => r.State == ItemState.Created ? r with { State = ItemState.Failed, Detail = $"rolled back: {cause}" } : r).ToList();
                report.Add(item with { State = ItemState.Failed, Detail = e.Message });
                report.AddRange(plan.Items.Skip(index + 1).Select(rest => rest.Mode == ItemMode.Check
                    ? Checked(rest)
                    : rest with { State = ItemState.Failed, Detail = $"not run: {cause}" }));
                return new ProvisioningReport(false, plan.Project, report, leftBehind);
            }
        }

        return new ProvisioningReport(true, plan.Project, results, []);
    }

    private ProvisioningItem Do(ProvisioningItem item) => item.Mode switch
    {
        ItemMode.Folder => Folder(item),
        ItemMode.Create when item.State == ItemState.NeedsManual => item,
        ItemMode.Create => File(item),
        ItemMode.Check => Checked(item),
        ItemMode.Manifest => Manifest(item),
        _ => Store(item),
    };

    private static ProvisioningItem Checked(ProvisioningItem item) =>
        item with { State = item.State == ItemState.NeedsManual ? ItemState.NeedsManual : ItemState.Skipped };

    private static ProvisioningItem Skipped(ProvisioningItem item) => item with { State = ItemState.Skipped, Detail = "exists" };

    private ProvisioningItem Folder(ProvisioningItem item)
    {
        var path = ProjectProvisioner.Full(plan.Project, item.Target);
        if (fs.DirectoryExists(path))
        {
            return Skipped(item);
        }

        fs.CreateDirectory(path);
        made.Add((path, true));
        entries.Add(new ManifestEntry(item.Id, item.Target, "Folder", null, null, null));
        return item with { State = ItemState.Created, Detail = "folder" };
    }

    private ProvisioningItem File(ProvisioningItem item)
    {
        var path = ProjectProvisioner.Full(plan.Project, item.Target);
        if (fs.FileExists(path))
        {
            return Skipped(item);
        }

        var template = ProjectProvisioner.TemplateOf(item.Target);
        var content = ProjectProvisioner.ContentOf(template);
        WriteNew(path, content);
        var sha = Templates.Sha256(content);
        entries.Add(new ManifestEntry(item.Id, item.Target, "Create", sha, content.Length, $"{template}@{Templates.Sha256(Templates.Bytes(template))}"));
        return item with { State = ItemState.Created, Detail = $"{content.Length} bytes, sha256 {sha[..12]}" };
    }

    /// <summary>P11: a new manifest, or this run's items added to the existing one; untouched when the run created nothing.</summary>
    private ProvisioningItem Manifest(ProvisioningItem item)
    {
        var path = ProjectProvisioner.Full(plan.Project, item.Target);
        if (!fs.FileExists(path))
        {
            var content = InstallManifest.Write(InstallManifest.Empty, entries, clock);
            WriteNew(path, content);
            return item with { State = ItemState.Created, Detail = $"{entries.Count} items" };
        }

        if (entries.Count == 0)
        {
            return Skipped(item);
        }

        var old = fs.ReadAllBytes(path);
        var existing = InstallManifest.Read(old);
        if (existing is not null && existing.Version != InstallManifest.CurrentVersion)
        {
            throw new IOException($"the MarsTown manifest is from a newer MarsTown (version {existing.Version})");
        }

        var updated = InstallManifest.Write(existing ?? InstallManifest.Empty, entries, clock);
        var temporary = path + ProjectProvisioner.TemporarySuffix;
        fs.WriteAllBytes(temporary, updated);
        fs.Move(temporary, path, overwrite: true);
        replacedManifest = (path, old);
        return item with { State = ItemState.Created, Detail = $"updated: {entries.Count} items added" };
    }

    private ProvisioningItem Store(ProvisioningItem item)
    {
        var before = store.Schema(plan.Repository);
        if (before == DatabaseSchema.Current)
        {
            return Skipped(item);
        }

        createdStore = before == DatabaseSchema.Missing;
        store.Ensure(plan.Repository);
        return createdStore
            ? item with { State = ItemState.Created, Detail = "colony database at the current schema" }
            : item with { State = ItemState.Skipped, Detail = "exists; migrated to the current schema" };
    }

    /// <summary>Writes <c>&lt;name&gt;.marstown-tmp</c> then moves it into place; a target that appeared meanwhile is never replaced.</summary>
    private void WriteNew(string path, byte[] content)
    {
        var temporary = path + ProjectProvisioner.TemporarySuffix;
        made.Add((temporary, false));
        fs.WriteAllBytes(temporary, content);
        fs.Move(temporary, path, overwrite: false);
        made[^1] = (path, false);
    }

    /// <summary>Removes what this run made, newest first; returns what could not be removed (a partial report).</summary>
    private List<string> Rollback()
    {
        var leftBehind = new List<string>();
        if (createdStore)
        {
            try
            {
                if (store.HasEvents(plan.Repository))
                {
                    leftBehind.Add(plan.Repository.DatabasePath);
                }
                else
                {
                    store.Delete(plan.Repository);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or StoreException)
            {
                leftBehind.Add(plan.Repository.DatabasePath);
            }
        }

        if (replacedManifest is var (manifest, old))
        {
            Attempt(manifest, leftBehind, () =>
            {
                fs.WriteAllBytes(manifest + ProjectProvisioner.TemporarySuffix, old);
                fs.Move(manifest + ProjectProvisioner.TemporarySuffix, manifest, overwrite: true);
            });
        }

        foreach (var (path, folder) in Enumerable.Reverse(made))
        {
            if (folder)
            {
                Attempt(path, leftBehind, () => fs.DeleteEmptyDirectory(path));
            }
            else if (fs.FileExists(path))
            {
                Attempt(path, leftBehind, () => fs.DeleteFile(path));
            }
        }

        return leftBehind;
    }

    private static void Attempt(string path, List<string> leftBehind, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            leftBehind.Add(path);
        }
    }
}
