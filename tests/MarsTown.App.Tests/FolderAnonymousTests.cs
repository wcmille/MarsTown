using System.Diagnostics;
using System.Text.Json.Nodes;
using MarsTown.Scene;
using MarsTown.Store;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 017 T023: a window opened on a project folder draws an unnamed agent's reports as a red figure that appears at
/// the colony center, walks to its feature's building, and walks back and vanishes when it is done.
/// </summary>
public sealed class FolderAnonymousTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-anonymous-" + Guid.NewGuid().ToString("N"));
    private readonly Clock clock = new();

    public FolderAnonymousTests()
    {
        Directory.CreateDirectory(folder);
        Git("init", "-q", "-b", "main");
        Git("-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", "init");
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Planned\n");
        Write(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nHodor.\n");
        Write(".claude/agents/picard.md", "---\nname: picard\n---\n\nPicard.\n");
        Write("docs/Agent_Workplaces.md", "# Agent workplaces\n\n- hodor: construction-site\n- picard: colony-center\n");
        Write("specs/004-map-ui-shell/tasks.md", "# Tasks\n\n- [ ] T001 A task\n");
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
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 22, 7, 0, 0, TimeSpan.Zero);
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

    private static string Started(string agent, string? feature = null, string kind = "started")
    {
        var report = new JsonObject { ["template_version"] = 2, ["actor"] = "agent", ["agent"] = agent, ["kind"] = kind };
        if (feature is not null)
        {
            report["feature"] = feature;
        }

        return report.ToJsonString();
    }

    private static Dictionary<string, Point2> RedFeet(Scene.Scene scene) =>
        scene.Primitives.OfType<PolygonPrimitive>()
            .Where(p => p.Part == "agent" && p.Color == Palette.Anonymous)
            .ToDictionary(p => p.ObjectId, p => new Point2((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, p.Points.Max(q => q.Y)), StringComparer.Ordinal);

    [Fact]
    public void An_unnamed_agent_appears_at_the_center_walks_to_its_building_and_vanishes_after_done()
    {
        Report(Started("general-purpose"));
        var session = MapSession.ForFolder(folder, clock);
        session.Update(TimeSpan.Zero, focused: false);

        var atCenter = Assert.Single(RedFeet(session.Scene));
        Assert.Equal("anon:general-purpose:0", atCenter.Key);
        Assert.Equal("colony-center", Assert.Single(session.View.Anonymous).Place);

        clock.UtcNow = clock.UtcNow.AddSeconds(30);
        Report(Started("general-purpose", "004", kind: "progress"));
        clock.UtcNow = clock.UtcNow.AddSeconds(10);
        session.Update(TimeSpan.FromSeconds(2), focused: false);

        Assert.Equal("construction-site:004-map-ui-shell", Assert.Single(session.View.Anonymous).Place);
        Assert.NotEqual(atCenter.Value, Assert.Single(RedFeet(session.Scene)).Value);
        Assert.Contains(session.Scene.Primitives, p => p.ObjectId == "building:004-map-ui-shell" && p.Part == "cutaway");
        Assert.Contains("Helper general-purpose arrived at construction-site:004-map-ui-shell", Ticker(session));

        Report(Started("general-purpose", kind: "done"));
        clock.UtcNow = clock.UtcNow.AddSeconds(5);
        session.Update(TimeSpan.FromSeconds(4), focused: false);
        Assert.Equal("walking", Assert.Single(session.View.Anonymous).State);
        Assert.Contains("Helper general-purpose left construction-site:004-map-ui-shell", Ticker(session));

        clock.UtcNow = clock.UtcNow.AddSeconds(5);
        session.Update(TimeSpan.FromSeconds(6), focused: false);
        Assert.Empty(session.View.Anonymous);
        Assert.Empty(RedFeet(session.Scene));
        // 003 still lists the name as an unknown agent with its warning (FR-001); it has no house or place, so no figure.
        Assert.DoesNotContain(session.Scene.Primitives, p => p.ObjectId.Contains("general-purpose", StringComparison.Ordinal));
    }

    [Fact]
    public void In_a_store_with_lower_case_hook_names_only_Picard_of_the_named_agents_stands_at_the_center()
    {
        Report(Started("hodor", "004"));
        Report(Started("picard"));
        Report(Started("general-purpose"));
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        var session = MapSession.ForFolder(folder, clock);
        session.Update(TimeSpan.Zero, focused: false);

        var atCenter = session.View.Agents.Where(a => a.Presence.Any(r => r.Place == "colony-center")).Select(a => a.Name.ToLowerInvariant());
        Assert.Equal(["picard"], atCenter);
        Assert.Equal("construction-site:004-map-ui-shell", session.View.Agents.Single(a => a.Name.Equals("hodor", StringComparison.OrdinalIgnoreCase)).Presence.Single().Place);
        Assert.Equal("colony-center", Assert.Single(session.View.Anonymous).Place);
    }
}
