using System.Text.RegularExpressions;

namespace MarsTown.Game.Tests;

/// <summary>Task T041: no asset files (FR-013) and a test for every acceptance scenario of spec 004 (SC-005).</summary>
public partial class PolishTests
{
    private static readonly string[] AssetExtensions =
    [
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".dds", ".xnb", ".spritefont", ".mgcb", ".fx",
        ".wav", ".ogg", ".mp3", ".wma", ".ttf", ".otf", ".fnt",
    ];

    /// <summary>The window and taskbar icon (cbf609b): the only asset files allowed; nothing on the map is drawn from them.</summary>
    private static readonly string[] IconFiles = ["src/MarsTown.Game/Icon.bmp", "src/MarsTown.Game/Icon.ico"];

    [Fact]
    public void The_game_and_scene_projects_use_no_asset_files_and_no_content_pipeline()
    {
        var root = RepoRoot();
        var offenses = new List<string>();
        foreach (var project in new[] { "MarsTown.Game", "MarsTown.App", "MarsTown.Scene" })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src", project), "*", SearchOption.AllDirectories).Where(f => !InBuildOutput(f)))
            {
                if (AssetExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()) && !IconFiles.Contains(Path.GetRelativePath(root, file).Replace('\\', '/')))
                {
                    offenses.Add(Path.GetRelativePath(root, file));
                }
                else if (Path.GetExtension(file) is ".cs" or ".csproj" && File.ReadAllText(file) is var text
                    && (text.Contains("Content.Load", StringComparison.Ordinal) || text.Contains("MonoGameContentReference", StringComparison.Ordinal)))
                {
                    offenses.Add(Path.GetRelativePath(root, file) + " loads content");
                }
            }
        }

        Assert.Empty(offenses);
    }

    [Fact]
    public void Every_acceptance_scenario_of_spec_004_has_a_test()
    {
        var root = RepoRoot();
        var spec = File.ReadAllText(Path.Combine(root, "specs", "004-map-ui-shell", "spec.md"));
        var files = Directory.EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !InBuildOutput(f) && (f.Contains("MarsTown.Scene.Tests", StringComparison.Ordinal) || f.Contains("MarsTown.Game.Tests", StringComparison.Ordinal)
                || f.Contains("MarsTown.App.Tests", StringComparison.Ordinal)))
            .Select(File.ReadAllText)
            .ToList();

        var missing = new List<string>();
        foreach (Match story in Story().Matches(spec))
        {
            var number = int.Parse(story.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            var count = Scenario().Matches(story.Groups[2].Value).Count;
            for (var sc = 1; sc <= count; sc++)
            {
                var storyClass = new Regex($@"class Us{number}\w*Tests\b");
                var inClass = new Regex($@"void Sc{sc}_");
                var named = new Regex($@"void Us{number}_sc{sc}_");
                if (!files.Any(t => (storyClass.IsMatch(t) && inClass.IsMatch(t)) || named.IsMatch(t)))
                {
                    missing.Add($"US{number} sc.{sc}");
                }
            }
        }

        Assert.Empty(missing);
        Assert.Equal(14, Story().Matches(spec).Count);
    }

    [GeneratedRegex(@"### User Story (\d+)([\s\S]*?)(?=### |## Requirements)")]
    private static partial Regex Story();

    [GeneratedRegex(@"^\d+\. \*\*Given\*\*", RegexOptions.Multiline)]
    private static partial Regex Scenario();

    private static bool InBuildOutput(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
        || path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test output");
    }
}
