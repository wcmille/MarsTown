using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests.Floyd;

public sealed class CaseRenameTests
{
    [Fact]
    public void Case_only_rename_does_not_delete_the_mirror_page_it_just_wrote()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/overview.md"] = "# Overview\n",
        });
        var generator = new MirrorGenerator();
        generator.Generate(folder.Root);

        var temp = folder.FullPath("wiki/overview.tmp");
        File.Move(folder.FullPath("wiki/overview.md"), temp);
        File.Move(temp, folder.FullPath("wiki/Overview.md"));

        var result = generator.Generate(folder.Root);

        Assert.Empty(result.Removed);
        Assert.True(folder.Exists("html/wiki/Overview.html"));
    }

    [Fact]
    public void Check_passes_after_a_case_only_rename()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/overview.md"] = "# Overview\n",
        });
        var generator = new MirrorGenerator();
        generator.Generate(folder.Root);

        var temp = folder.FullPath("wiki/overview.tmp");
        File.Move(folder.FullPath("wiki/overview.md"), temp);
        File.Move(temp, folder.FullPath("wiki/Overview.md"));

        generator.Generate(folder.Root);
        var check = new MirrorChecker().Check(folder.Root);

        Assert.Empty(check.Problems);
    }
}
