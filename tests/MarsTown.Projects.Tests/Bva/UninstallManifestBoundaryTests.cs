using MarsTown.Cli;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Projects.Tests.Bva;

/// <summary>Boundary: a manifest whose item names a key twice (for example after a hand-resolved merge conflict).</summary>
public sealed class UninstallManifestBoundaryTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly CountingSettings settings = new();

    public UninstallManifestBoundaryTests() => Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "001-a"));

    public void Dispose() => repo.Dispose();

    // Uninstaller.Plan's contract: a manifest InstallManifest.Read cannot trust gives "the MarsTown manifest cannot be
    // read; nothing was removed" and exit code 2, not an unhandled exception.
    [Fact]
    public void Uninstall_with_a_manifest_that_repeats_a_key_refuses_with_exit_2()
    {
        var marstown = Directory.CreateDirectory(Path.Combine(repo.MainPath, ".marstown")).FullName;
        File.WriteAllText(Path.Combine(marstown, "manifest.json"), """{ "version": 1, "items": [ { "id": "P8", "id": "P8", "path": ".marstown", "mode": "Folder" } ] }""");
        using var output = new StringWriter();
        var environment = new ProjectEnvironment(PhysicalProjectFileSystem.Instance, settings, @"D:\MarsTown\marstown.dll", new GitRepositoryProbe(), new ColonyStoreProvisioner(new TestClock()));

        var exit = MarsTownCommand.Run(["project", "uninstall", repo.MainPath], new StringReader(string.Empty), output, repo.OutsidePath, new TestClock(), environment);

        Assert.Equal(2, exit);
        Assert.Contains("cannot be read", output.ToString(), StringComparison.Ordinal);
    }
}
