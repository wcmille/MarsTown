using System.Diagnostics;
using System.Text.Json.Nodes;
using MarsTown.Scene;
using MarsTown.Store;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 005 task T031: a window opened on a project folder reads presence from the folder's store, draws it, and
/// puts its arrival, departure and expiry lines in the ticker.
/// </summary>
public sealed class FolderPresenceTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-presence-" + Guid.NewGuid().ToString("N"));
    private readonly Clock clock = new();

    public FolderPresenceTests()
    {
        Directory.CreateDirectory(folder);
        Git("init", "-q", "-b", "main");
        Git("-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", "init");
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Planned\n");
        Write(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nHodor.\n");
        Write("docs/Agent_Workplaces.md", "# Agent workplaces\n\n- hodor: construction-site\n");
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

    private void Report(string json)
    {
        var store = new ColonyStore(RepositoryLocator.Locate(folder), clock);
        Assert.IsType<ReportStored>(store.Report(json));
    }

    private static List<string> Ticker(MapSession session) =>
        [.. session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text)];

    [Fact]
    public void A_reporting_agent_is_drawn_welding_in_its_building_and_its_expiry_reaches_the_ticker()
    {
        // Spec 012 FR-008: only a building with tasks has a roof to cut away, so the feature gets a task.
        Write("specs/004-map-ui-shell/tasks.md", "# Tasks\n\n- [ ] T001 A task\n");
        Report(new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "started", ["feature"] = "004" }.ToJsonString());
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        var session = MapSession.ForFolder(folder, clock);

        session.Update(TimeSpan.Zero, focused: false);

        Assert.Single(session.View.Agents.Single(a => a.Name == "Hodor").Presence);
        Assert.Contains(session.Scene.Primitives, p => p.ObjectId == "agent:hodor" && p.Part == "spark");
        Assert.Contains(session.Scene.Primitives, p => p.ObjectId == "building:004-map-ui-shell" && p.Part == "cutaway");

        clock.UtcNow = clock.UtcNow.AddMinutes(29);
        session.Update(TimeSpan.FromSeconds(2), focused: false);

        Assert.Contains("Hodor went quiet and walks home from construction-site:004-map-ui-shell", Ticker(session));
    }

    [Fact]
    public void Opening_the_folder_creates_no_store()
    {
        var session = MapSession.ForFolder(folder, clock);

        session.Update(TimeSpan.Zero, focused: false);

        Assert.False(File.Exists(Path.Combine(folder, ".git", "marstown", "colony.db")));
        Assert.All(session.View.Agents, a => Assert.Equal("sleeping", Assert.Single(a.Presence).State));
    }
}
