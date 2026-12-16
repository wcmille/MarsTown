using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests.Harness;

/// <summary>
/// A desk scenario: a real git repository in a temp folder with a <c>specs/</c> directory, the real 002 store on it,
/// a test clock and the default permission table with the desk's rows registered.
/// </summary>
public sealed class DeskFixture : IDisposable
{
    public DeskFixture()
    {
        Directory.CreateDirectory(Path.Combine(Folder, "specs"));
        Store = new ColonyStore(RepositoryLocator.Locate(Folder), Clock);
    }

    public FixtureRepo Repo { get; } = new();

    public string Folder => Repo.MainPath;

    public TestClock Clock { get; } = new();

    public ColonyStore Store { get; }

    public StoreReader Reader => new(Store);

    public StoreWriter Writer => new(Store);

    /// <summary>Writes <c>specs/<paramref name="id"/>/spec.md</c>; a null status writes no status line.</summary>
    public string WriteSpec(string id, string? status, string newline = "\r\n")
    {
        var lines = new List<string> { $"# Feature Specification: Spec {id}", "" };
        if (status is not null)
        {
            lines.Add($"**Status**: {status}");
            lines.Add("");
        }

        lines.Add("Body.");
        var text = string.Join(newline, lines) + newline;
        var path = SpecPath(id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return text;
    }

    public string SpecPath(string id) => Path.Combine(Folder, "specs", id, "spec.md");

    /// <summary>Stores a report through the store's report path and returns its event id; fails the test when rejected.</summary>
    public long Report(JsonObject report)
    {
        var result = Store.Report(report.ToJsonString());
        return result is ReportStored stored ? stored.EventId : throw new InvalidOperationException(result.ToJson().ToJsonString());
    }

    /// <summary>An agent's desk question (no <c>detail.request</c>).</summary>
    public long Question(string agent, string text) => Report(new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = agent,
        ["kind"] = "question",
        ["message"] = text,
    });

    /// <summary>Picard's pending merge decision row for <paramref name="branch"/>.</summary>
    public long MergeRequest(string branch, string agent = "Picard") => Report(new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = agent,
        ["kind"] = "decision_request",
        ["detail"] = new JsonObject { ["subject_kind"] = "merge", ["subject"] = branch },
    });

    /// <summary>Every stored event, oldest first.</summary>
    public IReadOnlyList<JsonObject> Events() => Store.History(new HistoryFilter()).Rows;

    public PermissionTable Table() => DeskPermissions.Register(PermissionTable.Default);

    /// <summary>The desk's actions on this fixture, with a fresh table holding the desk's rows.</summary>
    public DeskActions Actions() => new(Folder, Store, Table(), Clock);

    /// <summary>The colony JSON as the model derives it read-only from the files and the store.</summary>
    public string ColonyJson() => MarsTown.Colony.ColonyJson.Write(MarsTown.Colony.ColonyOpener.Open(Folder, Reader));

    /// <summary>Runs git in the fixture's main worktree and returns its trimmed output.</summary>
    public string Git(params string[] args) => FixtureRepo.Git(Folder, args);

    /// <summary>Commits everything in the main worktree.</summary>
    public void Commit(string message)
    {
        Git("add", "-A");
        Git("-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "-m", message);
    }

    public void Dispose() => Repo.Dispose();
}
