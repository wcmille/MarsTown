using System.Diagnostics;
using System.Text.Json.Nodes;
using MarsTown.Scene;
using MarsTown.Store;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 008 task T031: a window opened on a project folder shows the farm from the folder's CodeMetrics report,
/// empty and labeled with no report, stale after a failed Start new day (US3 sc.1 and sc.2, FR-009).
/// </summary>
public sealed class FolderFarmTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-farm-" + Guid.NewGuid().ToString("N"));
    private readonly Clock clock = new();

    public FolderFarmTests()
    {
        Directory.CreateDirectory(folder);
        Git("init", "-q", "-b", "main");
        Git("-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", "init");
        Write("specs/008-farm-and-sols/spec.md", "# Feature Specification: Farm\n\n**Status**: Planned\n");
    }

    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
            // A file still held; the temp folder is cleaned later.
        }
    }

    private sealed class Clock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
    }

    private void Write(string path, string text)
    {
        var full = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private void Git(params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi)!;
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    private void WriteReport()
    {
        Write("dev_tools/summary.md", "# Code metrics summary\n\nRun 2026-12-16 09:10, commit `abc1234` (2026-12-15), csharp.\n");
        Write("src/A.cs", "class A {}\n");
        Write("dev_tools/hotspots.md", """
            # Hotspots

            Run 2026-12-16 09:10, commit `abc1234` (2026-12-15), csharp.

            ## Hotspots (top 40, measured files only)

            | # | file | risk | LOC | cx | br% | line% | fast% | churn | Ca | Ce | LCOM4 | top fn | fns>=15 | flags |
            |---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
            | 1 | `src/A.cs` | 12 | 100 | 40 | 80 | 90 | 70 | 10 | 1 | 1 | 1 | 5 | 0 |  |
            """);
    }

    private static MapSession Open(string folder, IClock clock)
    {
        var session = MapSession.ForFolder(folder, clock);
        session.Update(TimeSpan.Zero, focused: false);
        return session;
    }

    private static List<string> FarmTexts(MapSession session) =>
        [.. session.Scene.WithHover("farm").Primitives.OfType<TextPrimitive>().Where(t => t.ObjectId == "farm").Select(t => t.Text)];

    [Fact]
    public void With_no_report_the_farm_is_empty_and_says_no_data()
    {
        var session = Open(folder, clock);

        Assert.Contains("Farm · no data", FarmTexts(session));
        Assert.DoesNotContain(session.Scene.Primitives, p => p.Part == "farm_pane");
    }

    [Fact]
    public void A_report_gives_a_fresh_farm_with_a_plot_per_file()
    {
        WriteReport();

        var session = Open(folder, clock);

        Assert.Contains("Farm", FarmTexts(session));
        Assert.Contains("A.cs", FarmTexts(session));
        Assert.Single(session.Scene.Primitives, p => p.Part == "farm_pane");
    }

    [Fact]
    public void After_a_failed_new_day_the_farm_is_stale_and_keeps_its_plots()
    {
        WriteReport();
        var store = new ColonyStore(RepositoryLocator.Locate(folder), clock);
        Assert.IsType<ReportStored>(store.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = "MarsTown",
            ["kind"] = "progress",
            ["place_type"] = "farm",
            ["message"] = "The CodeMetrics run failed; the day did not advance: exit code 1",
            ["detail"] = new JsonObject { ["event"] = "new_day_failed", ["reason"] = "exit code 1" },
        }.ToJsonString()));

        var session = Open(folder, clock);

        Assert.Contains("Farm · stale", FarmTexts(session));
        Assert.Single(session.Scene.Primitives, p => p.Part == "farm_pane");
    }

    [Fact]
    public void Opening_the_folder_for_the_farm_creates_no_store()
    {
        WriteReport();

        Open(folder, clock);

        Assert.False(File.Exists(Path.Combine(folder, ".git", "marstown", "colony.db")));
    }
}
