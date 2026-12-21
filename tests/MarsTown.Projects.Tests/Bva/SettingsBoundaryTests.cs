using System.Text;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests.Bva;

/// <summary>Boundary: JSON object keys that appear twice (a hand-edited or merge-resolved file).</summary>
public sealed class SettingsBoundaryTests
{
    private const string Folder = @"C:\Users\someone\AppData\Local\MarsTown";
    private const string File = Folder + @"\settings.json";
    private readonly MemoryFileSystem fs = new();

    // Boundary: a key given twice. SettingsStore's contract: "A read never writes and never throws";
    // such a file is one it cannot trust, so it reads as Unreadable with the defaults.
    [Fact]
    public void A_settings_file_with_a_duplicated_key_reads_as_unreadable_without_throwing()
    {
        fs.AddFile(File, """{ "version": 1, "project": "D:\\Work\\Alpha", "project": "D:\\Work\\Beta" }""");

        var read = new SettingsStore(Folder, fs).Read();

        Assert.Equal(SettingsState.Unreadable, read.State);
    }

    // Boundary: a key given twice in a manifest item. InstallManifest.Read's contract: null when the file is
    // "not one this version can trust (not JSON, wrong shape ...)", so uninstall reports and removes nothing.
    [Fact]
    public void A_manifest_item_with_a_duplicated_key_is_not_trusted_and_does_not_throw()
    {
        var bytes = Encoding.UTF8.GetBytes("""{ "version": 1, "items": [ { "id": "P1", "id": "P2", "path": ".marstown", "mode": "Folder" } ] }""");

        Assert.Null(InstallManifest.Read(bytes));
    }
}
