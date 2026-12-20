namespace MarsTown.Projects.Provisioning;

/// <summary>Uninstall (contracts/provisioning.md "Uninstall", FR-029, D17): only unedited manifest items are removed.</summary>
internal static class Uninstaller
{
    public static UninstallPlan Plan(string project, IProjectFileSystem fs, IRepositoryProbe probe)
    {
        var repository = probe.Locate(project);
        var path = ProjectProvisioner.Full(project, ProjectProvisioner.ManifestPath);
        if (!fs.FileExists(path))
        {
            return new UninstallPlan(project, repository, [], $"no MarsTown manifest in {project}; nothing was removed");
        }

        var manifest = InstallManifest.Read(fs.ReadAllBytes(path));
        if (manifest is null)
        {
            return new UninstallPlan(project, repository, [], "the MarsTown manifest cannot be read; nothing was removed");
        }

        if (manifest.Version != InstallManifest.CurrentVersion)
        {
            return new UninstallPlan(project, repository, [], $"the MarsTown manifest is from a newer MarsTown (version {manifest.Version}); nothing was removed");
        }

        var items = manifest.Items.Select(entry => new UninstallItem(entry.Id, entry.Path, entry.Mode, ActionOf(project, fs, entry))).ToList();
        return new UninstallPlan(project, repository, items, null);
    }

    public static UninstallReport Run(UninstallPlan plan, IProjectFileSystem fs, bool removeStore, bool confirmed, IStoreProvisioner store)
    {
        if (plan.Refusal is not null)
        {
            return new UninstallReport(false, plan.Project, [], [], false, plan.Refusal);
        }

        var leftBehind = new List<string>();
        var results = new List<UninstallItem>();
        var deleteFailed = false;
        foreach (var item in plan.Items.Where(i => i.Mode == "Create"))
        {
            if (item.Action == UninstallAction.Remove)
            {
                if (Attempt(leftBehind, ProjectProvisioner.Full(plan.Project, item.Path), fs.DeleteFile))
                {
                    results.Add(item);
                }
                else
                {
                    deleteFailed = true;
                }
            }
            else
            {
                results.Add(item);
            }
        }

        if (!deleteFailed)
        {
            Attempt(leftBehind, ProjectProvisioner.Full(plan.Project, ProjectProvisioner.ManifestPath), fs.DeleteFile);
        }

        foreach (var folder in plan.Items.Where(i => i.Mode == "Folder").Reverse())
        {
            results.Add(folder.Action == UninstallAction.Remove
                ? folder with { Action = RemoveFolder(fs, ProjectProvisioner.Full(plan.Project, folder.Path), leftBehind) }
                : folder);
        }

        RemoveFolder(fs, ProjectProvisioner.Full(plan.Project, ".marstown"), leftBehind);

        var storeRemoved = false;
        if (removeStore && confirmed && plan.Repository is { } repository)
        {
            try
            {
                store.Delete(repository);
                storeRemoved = true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                leftBehind.Add(repository.DatabasePath);
            }
        }

        var kept = results.Count(i => i.Action is UninstallAction.KeepEdited or UninstallAction.KeepMissing);
        var removed = results.Count(i => i.Action == UninstallAction.Remove);
        var message = $"removed {removed} items, kept {kept}" + (removeStore && !confirmed ? "; the colony database was kept (not confirmed)" : string.Empty);
        return new UninstallReport(kept == 0 && leftBehind.Count == 0, plan.Project, results, leftBehind, storeRemoved, message);
    }

    private static UninstallAction ActionOf(string project, IProjectFileSystem fs, ManifestEntry entry)
    {
        var path = ProjectProvisioner.Full(project, entry.Path);
        if (entry.Mode == "Folder")
        {
            return fs.DirectoryExists(path) ? UninstallAction.Remove : UninstallAction.KeepMissing;
        }

        if (!fs.FileExists(path))
        {
            return UninstallAction.KeepMissing;
        }

        return string.Equals(Templates.Sha256(fs.ReadAllBytes(path)), entry.Sha256, StringComparison.OrdinalIgnoreCase)
            ? UninstallAction.Remove
            : UninstallAction.KeepEdited;
    }

    private static UninstallAction RemoveFolder(IProjectFileSystem fs, string path, List<string> leftBehind)
    {
        if (!fs.DirectoryExists(path))
        {
            return UninstallAction.Remove;
        }

        if (!fs.IsDirectoryEmpty(path))
        {
            return UninstallAction.KeepNotEmpty;
        }

        return Attempt(leftBehind, path, fs.DeleteEmptyDirectory) ? UninstallAction.Remove : UninstallAction.KeepNotEmpty;
    }

    private static bool Attempt(List<string> leftBehind, string path, Action<string> action)
    {
        try
        {
            action(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            leftBehind.Add(path);
            return false;
        }
    }
}
