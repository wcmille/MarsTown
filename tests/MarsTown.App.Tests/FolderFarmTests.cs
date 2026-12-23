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

    /// <summary>The farm's texts with <paramref name="hover"/> under the pointer: the farm, or a plot (008 FR-024).</summary>
    private static List<string> FarmTexts(MapSession session, string hover = "farm") =>
        [.. session.Scene.WithHover(hover).Primitives.OfType<TextPrimitive>().Where(t => t.Kind == "farm").Select(t => t.Text)];

    [Fact]
    public void With_no_report_the_farm_is_empty_and_says_no_data()
    {
        var session = Open(folder, clock);

        // 008 FR-024 (changed on purpose, T051): "no data" is in the farm's hover title only.
        Assert.Equal(["Farm · no data"], FarmTexts(session));
        Assert.DoesNotContain(session.Scene.Primitives.OfType<TextPrimitive>(), t => t.Kind == "farm");
        Assert.Single(session.Scene.Primitives, p => p.Part == "farm_pane"); // 008 D5: one fallow slab
    }

    [Fact]
    public void A_report_gives_a_fresh_farm_with_a_plot_per_file()
    {
        WriteReport();

        var session = Open(folder, clock);

        Assert.Contains("Farm", FarmTexts(session));
        Assert.Equal(["A.cs"], FarmTexts(session, "farm-plot:src/A.cs"));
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

    /// <summary>The screen point of unit point (u, v) on a farm <paramref name="depth"/> tiles deep (008 US5).</summary>
    private static Point2 At(double u, double v, int depth)
    {
        var x = Layout.FarmTile.X + (u * Layout.FarmWidth);
        var y = Layout.FarmTile.Y + (v * depth);
        return new Point2(
            (int)Math.Round(Layout.OriginX + ((x - y) * Layout.TileWidth / 2), MidpointRounding.AwayFromZero),
            (int)Math.Round(Layout.OriginY + ((x + y) * Layout.TileHeight / 2), MidpointRounding.AwayFromZero));
    }

    private void WriteSpecs(int count)
    {
        for (var i = 1; i < count; i++)
        {
            Write($"specs/10{i}-extra/spec.md", $"# Feature Specification: Extra {i}\n\n**Status**: Planned\n");
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void T045_the_farm_is_as_deep_as_the_folders_building_rows_and_its_plots_fill_it(int specs)
    {
        // 008 T045, US5: one spec is written by the constructor; five specs are two building rows.
        WriteSpecs(specs);
        WriteReport();
        var depth = Layout.FarmDepth(specs);

        var session = Open(folder, clock);

        var pane = Assert.IsType<PolygonPrimitive>(Assert.Single(session.Scene.Primitives, p => p.Part == "farm_pane"));
        Assert.Equal([At(0, 0, depth), At(1, 0, depth), At(1, 1, depth), At(0, 1, depth)], pane.Points);
        // 008 FR-024 (changed on purpose, T051): the plot's name is its hover label, above the plot's top corner.
        var label = session.Scene.WithHover("farm-plot:src/A.cs").Primitives.OfType<TextPrimitive>().Single(t => t.Text == "A.cs");
        Assert.True(label.Position.Y < At(0, 0, depth).Y, "the label is above the plot");
    }

    [Fact]
    public void T049_with_seven_houses_the_plots_are_laid_out_in_the_wider_farms_shape()
    {
        // 008 T049, FR-022, FR-020: seven houses make five buildings in a line, so the farm is 7 wide; one spec is one row.
        for (var i = 0; i < 7; i++)
        {
            Write($".claude/agents/a{i}.md", $"---\nname: a{i}\n---\n\nWorkplace: construction site\n");
        }

        Write("dev_tools/hotspots.md", """
            # Hotspots

            Run 2026-12-16 09:10, commit `abc1234` (2026-12-15), csharp.

            ## Hotspots (top 40, measured files only)

            | # | file | risk | LOC | cx | br% | line% | fast% | churn | Ca | Ce | LCOM4 | top fn | fns>=15 | flags |
            |---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
            | 1 | `src/A.cs` | 12 | 100 | 40 | 80 | 90 | 70 | 10 | 1 | 1 | 1 | 5 | 0 |  |
            | 2 | `src/B.cs` | 12 | 100 | 40 | 80 | 90 | 70 | 10 | 1 | 1 | 1 | 5 | 0 |  |
            """);
        Write("dev_tools/summary.md", "# Code metrics summary\n\nRun 2026-12-16 09:10, commit `abc1234` (2026-12-15), csharp.\n");
        Write("src/A.cs", "class A {}\n");
        Write("src/B.cs", "class B {}\n");

        var session = Open(folder, clock);

        // Two equal plots split the 7 by 6 farm across its longer side, tx: each 3.5 wide and 6 deep.
        var tile = Layout.FarmTileFor(5);
        var depth = Layout.FarmDepth(1, 5);
        var panes = session.Scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "farm_pane").ToList();
        Assert.Equal(2, panes.Count);
        Assert.Equal(Layout.Project(tile.X, tile.Y), panes[0].Points[0]);
        Assert.Equal(Layout.Project(tile.X + 7, tile.Y + depth), panes.Select(p => p.Points[2]).Single(p => p != panes[0].Points[2]));
        Assert.Contains(panes, p => p.Points[1] == new Point2(Layout.OriginX + (int)((tile.X + 3.5 - tile.Y) * 32), Layout.OriginY + (int)((tile.X + 3.5 + tile.Y) * 16)));
    }

    [Fact]
    public void T045_with_five_specs_and_no_report_the_fallow_slab_covers_the_deeper_farm()
    {
        WriteSpecs(5);

        var session = Open(folder, clock);

        var pane = Assert.IsType<PolygonPrimitive>(Assert.Single(session.Scene.Primitives, p => p.Part == "farm_pane"));
        var depth = Layout.FarmDepth(5);
        Assert.Equal([At(0, 0, depth), At(1, 0, depth), At(1, 1, depth), At(0, 1, depth)], pane.Points);
    }

    [Fact]
    public void Opening_the_folder_for_the_farm_creates_no_store()
    {
        WriteReport();

        Open(folder, clock);

        Assert.False(File.Exists(Path.Combine(folder, ".git", "marstown", "colony.db")));
    }
}
