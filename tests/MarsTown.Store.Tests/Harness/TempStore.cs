using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Harness;

/// <summary>
/// A colony store in a temp folder with no git repository, for rule tests that need a store but not git:
/// the folder stands in for the common directory and "W1" on branch "b1" for the worktree.
/// </summary>
public sealed class TempStore : IDisposable
{
    public TempStore()
    {
        Root = Path.Combine(Path.GetTempPath(), "marstown-tests", "store-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        Repository = new RepositoryInfo(Root, Path.Combine(Root, "W1"), "b1");
    }

    public string Root { get; }

    public RepositoryInfo Repository { get; }

    public TestClock Clock { get; } = new();

    public string WorktreePath => Repository.WorktreePath;

    public ColonyStore Store() => new(Repository, Clock);

    public JsonObject Report(string reportJson) => Store().Report(reportJson).ToJson();

    public int EventCount() => Store().History(new HistoryFilter()).Rows.Count;

    public SqliteConnection OpenDatabase()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Repository.DatabasePath, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }
}
