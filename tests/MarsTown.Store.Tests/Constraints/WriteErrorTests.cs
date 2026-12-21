using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>
/// A report and an explicit database creation fail the same way: a file that is not a database, and a store folder
/// that cannot be created, each give the store's own clear error.
/// </summary>
public sealed class WriteErrorTests
{
    public static TheoryData<string> Writes => ["report", "ensure"];

    private static void Write(ScenarioScript s, string write)
    {
        var store = s.Store("W1");
        if (write == "report")
        {
            store.Report(Reports.Make());
        }
        else
        {
            store.EnsureDatabase();
        }
    }

    [Theory]
    [MemberData(nameof(Writes))]
    public void A_file_that_is_not_a_database_gives_the_not_a_database_error(string write)
    {
        using var s = new ScenarioScript("W1");
        Directory.CreateDirectory(Path.GetDirectoryName(s.Repo.DatabasePath)!);
        File.WriteAllBytes(s.Repo.DatabasePath, [.. Enumerable.Range(0, 4096).Select(i => (byte)(i * 7))]);

        var error = Assert.Throws<StoreException>(() => Write(s, write));

        Assert.Equal($"the colony database is not a valid SQLite database: {s.Repo.DatabasePath}", error.Message);
        Assert.IsType<Microsoft.Data.Sqlite.SqliteException>(error.InnerException);
    }

    [Theory]
    [MemberData(nameof(Writes))]
    public void A_store_folder_that_cannot_be_created_gives_the_cannot_be_created_error(string write)
    {
        using var s = new ScenarioScript("W1");
        File.WriteAllText(Path.Combine(s.Repo.CommonDir, "marstown"), "a file where the folder should be");

        var error = Assert.Throws<StoreException>(() => Write(s, write));

        Assert.StartsWith("the colony database cannot be created: ", error.Message, StringComparison.Ordinal);
        Assert.IsType<IOException>(error.InnerException, exactMatch: false);
        Assert.EndsWith(error.InnerException!.Message, error.Message, StringComparison.Ordinal);
    }
}
