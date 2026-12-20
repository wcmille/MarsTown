using System.Text.Json.Nodes;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>T004 (US3 sc.1, FR-013, data-model States): the settings file in %LOCALAPPDATA%\MarsTown.</summary>
public sealed class SettingsStoreTests
{
    private const string Folder = @"C:\Users\someone\AppData\Local\MarsTown";
    private const string File = Folder + @"\settings.json";
    private readonly MemoryFileSystem fs = new();

    private SettingsStore Store() => new(Folder, fs);

    [Fact]
    public void A_missing_file_reads_the_defaults()
    {
        var read = Store().Read();

        Assert.Equal(SettingsState.Missing, read.State);
        Assert.Equal(new ProjectSettings(@"C:\GitProjects", null, null), read.Settings);
        Assert.Empty(fs.Changed);
    }

    [Fact]
    public void A_valid_file_reads_root_project_and_cli()
    {
        fs.AddFile(File, """{ "version": 1, "root": "D:\\Work", "project": "D:\\Work\\Alpha", "cli": "D:\\Tools\\marstown.dll" }""");

        var read = Store().Read();

        Assert.Equal(SettingsState.Valid, read.State);
        Assert.Equal(new ProjectSettings(@"D:\Work", @"D:\Work\Alpha", @"D:\Tools\marstown.dll"), read.Settings);
    }

    [Fact]
    public void A_valid_file_with_a_utf8_bom_reads_root_project_and_cli()
    {
        byte[] content = [0xEF, 0xBB, 0xBF, .. System.Text.Encoding.UTF8.GetBytes("""{ "version": 1, "root": "D:\\Work", "project": "D:\\Work\\Alpha", "cli": "D:\\Tools\\marstown.dll" }""")];
        fs.AddFile(File, content);

        var read = Store().Read();

        Assert.Equal(SettingsState.Valid, read.State);
        Assert.Equal(new ProjectSettings(@"D:\Work", @"D:\Work\Alpha", @"D:\Tools\marstown.dll"), read.Settings);
    }

    [Fact]
    public void An_empty_root_reads_as_the_default_root()
    {
        fs.AddFile(File, """{ "version": 1, "root": "" }""");

        Assert.Equal(@"C:\GitProjects", Store().Read().Settings.Root);
    }

    [Fact]
    public void Write_creates_the_folder_and_the_file_with_version_1()
    {
        var result = Store().Write(new ProjectSettings(@"C:\GitProjects", null, @"C:\Tools\marstown.dll"));

        Assert.Equal(new SettingsWrite(true, null), result);
        Assert.True(fs.DirectoryExists(Folder));
        var json = JsonNode.Parse(fs.Text(File))!;
        Assert.Equal(1, json["version"]!.GetValue<int>());
        Assert.Equal(@"C:\GitProjects", json["root"]!.GetValue<string>());
        Assert.Equal(@"C:\Tools\marstown.dll", json["cli"]!.GetValue<string>());
        Assert.Null(json["project"]);
        Assert.Equal(new ProjectSettings(@"C:\GitProjects", null, @"C:\Tools\marstown.dll"), Store().Read().Settings);
    }

    [Fact]
    public void A_write_keeps_unknown_fields()
    {
        fs.AddFile(File, """{ "version": 1, "root": "C:\\GitProjects", "theme": { "dark": true }, "later": [1, 2] }""");

        Store().Write(new ProjectSettings(@"C:\GitProjects", @"C:\GitProjects\Alpha", null));

        var json = JsonNode.Parse(fs.Text(File))!;
        Assert.True(json["theme"]!["dark"]!.GetValue<bool>());
        Assert.Equal("[1,2]", json["later"]!.ToJsonString());
        Assert.Equal(@"C:\GitProjects\Alpha", json["project"]!.GetValue<string>());
    }

    [Fact]
    public void A_write_goes_through_the_temporary_file_then_replaces()
    {
        fs.AddFile(File, """{ "version": 1 }""");

        Store().Write(new ProjectSettings(@"C:\GitProjects", null, "x"));

        var changes = fs.Log.Where(e => e.Op is "write" or "move").ToList();
        Assert.Equal([("write", File + ".tmp"), ("move", File)], changes);
        Assert.False(fs.FileExists(File + ".tmp"));
    }

    [Fact]
    public void A_failed_write_returns_the_reason_and_leaves_the_old_file()
    {
        const string old = """{ "version": 1, "cli": "old" }""";
        fs.AddFile(File, old);
        fs.FailWhen = (op, _) => op == "move";

        var result = Store().Write(new ProjectSettings(@"C:\GitProjects", null, "new"));

        Assert.False(result.Ok);
        Assert.Contains("injected failure", result.Reason, StringComparison.Ordinal);
        Assert.Equal(old, fs.Text(File));
    }
}
