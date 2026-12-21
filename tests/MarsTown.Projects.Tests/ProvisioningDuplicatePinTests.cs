using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// Pins, on the real disk of any system, the provisioning steps written more than once before they are merged: the
/// manifest replaced through its temporary file (by an update and by a rollback), a failed removal recorded as left
/// behind (by uninstall and by a rollback), and the manifest that makes a discovered project ready.
/// </summary>
public sealed class ProvisioningDuplicatePinTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "marstown-pins", Guid.NewGuid().ToString("N"));
    private readonly RecordingFileSystem fs = new();
    private readonly FakeStore store = new();
    private readonly ProjectProvisioner provisioner = new(new TestClock());

    public ProvisioningDuplicatePinTests()
    {
        Directory.CreateDirectory(Path.Combine(Project, "specs"));
        Directory.CreateDirectory(Path.Combine(Project, ".git"));
        File.WriteAllText(Path.Combine(Project, ".gitignore"), "dev_tools/\n");
        Directory.CreateDirectory(Path.Combine(Project, "docs"));
        File.WriteAllText(Path.Combine(Project, "docs", "Characters.md"), "ours");
    }

    private string Project => Path.Combine(root, "Alpha");

    private string Manifest => Path.Combine(Project, ".marstown", "manifest.json");

    private FakeProbe Probe => new(new RepositoryInfo(Path.Combine(Project, ".git"), Project, "main"));

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private ProvisioningReport Apply() => provisioner.Apply(provisioner.Plan(Project, fs, Probe, store), fs, store);

    private string P(string relative) => Path.Combine(Project, relative.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>A first run that skips the project's own Characters.md, then that file removed so a second run creates it and adds it to the manifest.</summary>
    private byte[] ProvisionedWithCharactersRemoved()
    {
        Assert.True(Apply().Ok);
        File.Delete(P("docs/Characters.md"));
        fs.Log.Clear();
        return File.ReadAllBytes(Manifest);
    }

    private IEnumerable<string> TemporaryFiles() =>
        Directory.EnumerateFiles(Project, "*" + ProjectProvisioner.TemporarySuffix, SearchOption.AllDirectories);

    [Fact]
    public void A_second_run_replaces_the_manifest_through_its_temporary_file()
    {
        var old = ProvisionedWithCharactersRemoved();

        var report = Apply();

        Assert.True(report.Ok);
        Assert.Equal("updated: 1 items added", report.Items.Single(i => i.Id == "P11").Detail);
        Assert.Equal(
            [("write", Manifest + ProjectProvisioner.TemporarySuffix, false), ("move", Manifest, true)],
            fs.Log.Where(e => e.Path.StartsWith(Manifest, StringComparison.Ordinal) && e.Op is "write" or "move"));
        Assert.NotEqual(old, File.ReadAllBytes(Manifest));
        Assert.Empty(TemporaryFiles());
    }

    [Fact]
    public void A_rollback_puts_the_old_manifest_back_through_its_temporary_file()
    {
        var old = ProvisionedWithCharactersRemoved();
        store.State = DatabaseSchema.Missing;
        store.FailEnsure = true;

        var report = Apply();

        Assert.False(report.Ok);
        Assert.Empty(report.LeftBehind);
        Assert.Equal(old, File.ReadAllBytes(Manifest));
        Assert.Equal(
            [
                ("write", Manifest + ProjectProvisioner.TemporarySuffix, false),
                ("move", Manifest, true),
                ("write", Manifest + ProjectProvisioner.TemporarySuffix, false),
                ("move", Manifest, true),
            ],
            fs.Log.Where(e => e.Path.StartsWith(Manifest, StringComparison.Ordinal) && e.Op is "write" or "move"));
        Assert.Empty(TemporaryFiles());
        Assert.False(File.Exists(P("docs/Characters.md")));
    }

    [Fact]
    public void A_rollback_that_cannot_put_the_manifest_back_or_remove_a_file_lists_them_as_left_behind()
    {
        ProvisionedWithCharactersRemoved();
        store.State = DatabaseSchema.Missing;
        store.FailEnsure = true;
        var moves = 0;
        fs.FailWhen = (op, path) =>
            (op == "move" && path == Manifest && ++moves == 2) || (op == "delete" && path == P("docs/Characters.md"));

        var report = Apply();

        Assert.False(report.Ok);
        Assert.Equal([Manifest, P("docs/Characters.md")], report.LeftBehind);
    }

    [Fact]
    public void Uninstall_lists_a_file_and_a_folder_it_cannot_remove_as_left_behind()
    {
        Assert.True(Apply().Ok);
        fs.FailWhen = (op, path) => op == "delete" && path == P(".claude/agents/floyd.md");

        var plan = provisioner.PlanUninstall(Project, fs, Probe);
        var report = provisioner.Uninstall(plan, fs, removeStore: false, confirmed: false, store);

        Assert.False(report.Ok);
        Assert.Equal([P(".claude/agents/floyd.md")], report.LeftBehind);
        Assert.DoesNotContain(report.Items, i => i.Path == ".claude/agents/floyd.md");
        Assert.True(File.Exists(Manifest));
        Assert.Equal(UninstallAction.KeepNotEmpty, report.Items.Single(i => i.Path == ".claude/agents").Action);
    }

    [Fact]
    public void Uninstall_lists_an_empty_folder_it_cannot_remove_as_left_behind_and_keeps_it()
    {
        Assert.True(Apply().Ok);
        fs.FailWhen = (op, path) => op == "rmdir" && path == P(".agents/skills/picard-orchestration");

        var plan = provisioner.PlanUninstall(Project, fs, Probe);
        var report = provisioner.Uninstall(plan, fs, removeStore: false, confirmed: false, store);

        Assert.Contains(P(".agents/skills/picard-orchestration"), report.LeftBehind);
        Assert.Equal(UninstallAction.KeepNotEmpty, report.Items.Single(i => i.Path == ".agents/skills/picard-orchestration").Action);
        Assert.False(File.Exists(Manifest));
    }

    [Fact]
    public void A_discovered_repository_is_ready_only_with_the_manifest_and_the_database()
    {
        Directory.CreateDirectory(Path.Combine(Project, ".git", "marstown"));
        File.WriteAllText(Path.Combine(Project, ".git", "marstown", "colony.db"), string.Empty);

        var before = Assert.Single(ProjectDiscovery.Discover(root, PhysicalProjectFileSystem.Instance).Projects);
        Directory.CreateDirectory(Path.Combine(Project, ".marstown"));
        File.WriteAllText(Manifest, "{}");
        var after = Assert.Single(ProjectDiscovery.Discover(root, PhysicalProjectFileSystem.Instance).Projects);

        Assert.Equal((ProjectSetup.NeedsSetup, ProjectSetup.Ready), (before.Setup, after.Setup));
    }

    /// <summary>The real disk, logging each write, move (with its overwrite flag), delete and folder removal, and failing one on purpose.</summary>
    private sealed class RecordingFileSystem : IProjectFileSystem
    {
        private readonly PhysicalProjectFileSystem disk = PhysicalProjectFileSystem.Instance;

        public List<(string Op, string Path, bool Overwrite)> Log { get; } = [];

        public Func<string, string, bool> FailWhen { get; set; } = (_, _) => false;

        public bool FileExists(string path) => disk.FileExists(path);

        public bool DirectoryExists(string path) => disk.DirectoryExists(path);

        public long FileLength(string path) => disk.FileLength(path);

        public byte[] ReadAllBytes(string path) => disk.ReadAllBytes(path);

        public void WriteAllBytes(string path, byte[] content)
        {
            Do("write", path, false);
            disk.WriteAllBytes(path, content);
        }

        public void Move(string source, string target, bool overwrite)
        {
            Do("move", target, overwrite);
            disk.Move(source, target, overwrite);
        }

        public void Copy(string source, string target, bool overwrite)
        {
            Do("copy", target, overwrite);
            disk.Copy(source, target, overwrite);
        }

        public void CreateDirectory(string path)
        {
            Do("mkdir", path, false);
            disk.CreateDirectory(path);
        }

        public void DeleteFile(string path)
        {
            Do("delete", path, false);
            disk.DeleteFile(path);
        }

        public void DeleteEmptyDirectory(string path)
        {
            Do("rmdir", path, false);
            disk.DeleteEmptyDirectory(path);
        }

        public bool IsDirectoryEmpty(string path) => disk.IsDirectoryEmpty(path);

        public IReadOnlyList<string> ChildDirectories(string path) => disk.ChildDirectories(path);

        public bool IsReparsePoint(string path) => disk.IsReparsePoint(path);

        public byte[] ReadPrefix(string path, int count) => disk.ReadPrefix(path, count);

        private void Do(string op, string path, bool overwrite)
        {
            Log.Add((op, path, overwrite));
            if (FailWhen(op, path))
            {
                throw new IOException($"injected failure: {op} {path}");
            }
        }
    }
}
