using System.Text.RegularExpressions;

namespace MarsTown.Game.Tests;

/// <summary>Task T038, FR-015: the map is read-only. No code in the game or scene projects runs git or writes files, except the render commands' output.</summary>
public partial class ReadOnlyTests
{
    [Fact]
    public void No_source_file_of_the_game_or_the_scene_runs_git_or_writes_files_except_the_render_output()
    {
        var root = RepoRoot();
        var offenses = new List<string>();
        foreach (var project in new[] { "MarsTown.Game", "MarsTown.App", "MarsTown.Scene" })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var allowed = Path.GetFileName(file) == "Program.cs" && lines[i].Contains("File.WriteAllBytes(output, bytes)", StringComparison.Ordinal);
                    if (!allowed && Forbidden().IsMatch(lines[i]))
                    {
                        offenses.Add($"{Path.GetRelativePath(root, file)}:{i + 1}: {lines[i].Trim()}");
                    }
                }
            }
        }

        Assert.Empty(offenses);
    }

    [Fact]
    public void The_render_commands_are_the_only_writes_through_one_helper_called_twice()
    {
        var program = File.ReadAllText(Path.Combine(RepoRoot(), "src", "MarsTown.Game", "Program.cs"));

        Assert.Equal(1, Regex.Count(program, @"File\.WriteAllBytes\(output,"));
        Assert.Equal(2, Regex.Count(program, @"TryWrite\(output, SceneImage"));
    }

    [GeneratedRegex(@"""git""|Process\.Start|ProcessStartInfo|File\.(Write|Append|Create|Delete|Move|Copy|Replace|Open)|Directory\.(Create|Delete|Move)|StreamWriter|FileStream|FileMode\.")]
    private static partial Regex Forbidden();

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
