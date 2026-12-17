using System.Text.Json.Nodes;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>T007 (US3 sc.7, US6 sc.1 and sc.2, D10): a settings file that is not ours to trust never crashes a read.</summary>
public sealed class SettingsFileFaultTests
{
    private const string Folder = @"C:\Users\someone\AppData\Local\MarsTown";
    private const string File = Folder + @"\settings.json";
    private static readonly ProjectSettings Defaults = new(@"C:\GitProjects", null, null);
    private readonly MemoryFileSystem fs = new();

    private SettingsStore Store() => new(Folder, fs);

    public static TheoryData<string> UnreadableTexts() => new()
    {
        "not json at all",
        "[1, 2, 3]",
        """{ "root": "C:\\GitProjects" }""",
        """{ "version": "1" }""",
        """{ "version": 1.5 }""",
        """{ "version": 1, "root": 7 }""",
        """{ "version": 1, "cli": ["x"] }""",
        "{ \"version\": 1, \"project\": \"" + new string('a', 2000) + "\" }",
        "{ \"version\": 1, \"pad\": \"" + new string(' ', 65 * 1024) + "\" }",
    };

    [Theory]
    [MemberData(nameof(UnreadableTexts))]
    public void An_unreadable_file_gives_the_defaults(string text)
    {
        fs.AddFile(File, text);

        var read = Store().Read();

        Assert.Equal(SettingsState.Unreadable, read.State);
        Assert.Equal(Defaults, read.Settings);
    }

    [Fact]
    public void A_newer_file_gives_the_defaults_and_is_not_modified_by_a_read()
    {
        fs.AddFile(File, """{ "version": 2, "root": "D:\\Elsewhere" }""");

        var read = Store().Read();

        Assert.Equal(SettingsState.Newer, read.State);
        Assert.Equal(Defaults, read.Settings);
        Assert.Empty(fs.Changed);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("""{ "version": 2, "root": "D:\\Elsewhere" }""")]
    public void The_next_write_keeps_an_unreadable_or_newer_file_as_bad(string text)
    {
        fs.AddFile(File, text);

        var result = Store().Write(new ProjectSettings(@"C:\GitProjects", null, "cli"));

        Assert.True(result.Ok);
        Assert.Equal(text, fs.Text(File + ".bad"));
        Assert.Equal(1, JsonNode.Parse(fs.Text(File))!["version"]!.GetValue<int>());
    }

    [Fact]
    public void A_locked_file_reads_as_unreadable()
    {
        fs.AddFile(File, """{ "version": 1 }""");
        fs.FailWhen = (op, _) => op == "read";

        Assert.Equal(SettingsState.Unreadable, Store().Read().State);
    }

    [Fact]
    public void Two_writers_at_once_leave_one_complete_document()
    {
        var second = true;
        fs.Before = (op, _) =>
        {
            if (op == "move" && second)
            {
                second = false;
                Store().Write(new ProjectSettings(@"C:\GitProjects", @"C:\GitProjects\Beta", "b"));
            }
        };

        Store().Write(new ProjectSettings(@"C:\GitProjects", @"C:\GitProjects\Alpha", "a"));

        var read = Store().Read();
        Assert.Equal(SettingsState.Valid, read.State);
        Assert.Contains(read.Settings.Project, new[] { @"C:\GitProjects\Alpha", @"C:\GitProjects\Beta" });
    }
}
