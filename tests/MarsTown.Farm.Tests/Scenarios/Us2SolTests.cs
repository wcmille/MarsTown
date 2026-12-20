using System.Text.Json;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Sols;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us2SolTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "marstown-tests", "sols-" + Guid.NewGuid().ToString("N"));

    public Us2SolTests() => Directory.CreateDirectory(root);

    internal static Snapshot SampleSnapshot(int sol) => new(
        sol,
        new DateOnly(2026, 12, 16),
        """{"model_version":1,"features":[]}""",
        FarmDeriver.Derive(
            Us1PlotTests.Report([Us1PlotTests.File("src/B.cs", 10, 30), Us1PlotTests.File("src/A.cs", 40, 90), Us1PlotTests.File("src/Old.cs", 5, 90)]),
            FarmState.Fresh,
            new PlotRect(0, 0, 300, 200),
            p => p != "src/Old.cs"),
        TestRunResult.Ran([new TestOutcome("T2", TestColor.Green), new TestOutcome("T1", TestColor.Red)]));

    private static void Touch(string worktree, params int[] sols)
    {
        Directory.CreateDirectory(SnapshotStore.Folder(worktree));
        foreach (var sol in sols)
        {
            File.WriteAllText(Path.Combine(SnapshotStore.Folder(worktree), SnapshotStore.FileName(sol)), "{}");
        }
    }

    [Fact]
    public void No_snapshots_gives_counter_zero_and_the_first_day_writes_sol_0001()
    {
        Assert.Equal(0, SolCounter.Current(root));
        Assert.Equal(1, SolCounter.Next(root));

        var path = SnapshotStore.Write(root, SampleSnapshot(1));

        Assert.Equal(Path.Combine(root, "snapshots", "sol-0001.json"), path);
        Assert.True(File.Exists(path));
        Assert.Equal(1, SolCounter.Current(root));
    }

    [Fact]
    public void Snapshots_one_to_three_give_next_four_and_are_listed_in_order()
    {
        Touch(root, 3, 1, 2);
        File.WriteAllText(Path.Combine(SnapshotStore.Folder(root), "notes.json"), "{}");

        Assert.Equal(3, SolCounter.Current(root));
        Assert.Equal(4, SolCounter.Next(root));
        Assert.Equal([1, 2, 3], SnapshotStore.List(SnapshotStore.Folder(root)));
    }

    [Fact]
    public void The_file_has_the_contract_keys_in_order_with_the_date()
    {
        var path = SnapshotStore.Write(root, SampleSnapshot(4));

        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var top = doc.RootElement;
        Assert.Equal(
            ["snapshot_version", "sol", "date", "model_version", "colony", "farm", "tests", "gone_files"],
            top.EnumerateObject().Select(p => p.Name));
        Assert.Equal(1, top.GetProperty("snapshot_version").GetInt32());
        Assert.Equal(4, top.GetProperty("sol").GetInt32());
        Assert.Equal("2026-12-16", top.GetProperty("date").GetString());
        Assert.Equal(1, top.GetProperty("model_version").GetInt32());
        Assert.Equal(JsonValueKind.Array, top.GetProperty("colony").GetProperty("features").ValueKind);

        var farm = top.GetProperty("farm");
        Assert.Equal(["state", "report", "plots"], farm.EnumerateObject().Select(p => p.Name));
        Assert.Equal("fresh", farm.GetProperty("state").GetString());
        Assert.Equal("2026-12-16 09:10", farm.GetProperty("report").GetProperty("run_date").GetString());
        Assert.Equal("abc1234", farm.GetProperty("report").GetProperty("commit").GetString());
        var plots = farm.GetProperty("plots").EnumerateArray().ToList();
        Assert.Equal(["src/A.cs", "src/B.cs"], plots.Select(p => p.GetProperty("path").GetString()));
        Assert.Equal(["path", "label", "weight", "state", "rect"], plots[0].EnumerateObject().Select(p => p.Name));
        Assert.Equal("broken", plots[1].GetProperty("state").GetString());
        Assert.Equal(4, plots[0].GetProperty("rect").GetArrayLength());

        var tests = top.GetProperty("tests");
        Assert.Equal("ran", tests.GetProperty("status").GetString());
        Assert.Equal(
            ["T1:red", "T2:green"],
            tests.GetProperty("results").EnumerateArray().Select(r => $"{r.GetProperty("name").GetString()}:{r.GetProperty("outcome").GetString()}"));
        Assert.Equal(["src/Old.cs"], top.GetProperty("gone_files").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public void An_unreadable_test_run_and_an_empty_farm_are_written_as_such()
    {
        var snapshot = SampleSnapshot(2) with
        {
            Farm = FarmDeriver.Derive(null, FarmState.Empty, new PlotRect(0, 0, 10, 10)),
            Tests = TestRunResult.Unreadable("no trx"),
        };

        using var doc = JsonDocument.Parse(SnapshotStore.Serialize(snapshot));

        Assert.Equal("empty", doc.RootElement.GetProperty("farm").GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("farm").GetProperty("report").ValueKind);
        Assert.Equal("unreadable", doc.RootElement.GetProperty("tests").GetProperty("status").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("tests").GetProperty("results").GetArrayLength());
    }

    [Fact]
    public void The_same_inputs_give_identical_bytes()
    {
        var other = Path.Combine(root, "other");

        var first = File.ReadAllBytes(SnapshotStore.Write(root, SampleSnapshot(4)));
        var second = File.ReadAllBytes(SnapshotStore.Write(other, SampleSnapshot(4)));

        Assert.True(first.Length > 100);
        Assert.Equal(first, second);
    }

    [Fact]
    public void A_failed_write_leaves_no_file_and_no_temp_file()
    {
        Directory.CreateDirectory(Path.Combine(SnapshotStore.Folder(root), SnapshotStore.FileName(4)));

        Assert.Throws<SnapshotWriteException>(() => SnapshotStore.Write(root, SampleSnapshot(4)));

        Assert.Empty(Directory.GetFiles(SnapshotStore.Folder(root)));
    }

    [Fact]
    public void The_counter_follows_the_main_checkout_and_next_is_the_max_of_both_plus_one()
    {
        using var repo = new FixtureRepo();
        var worktree = repo.AddWorktree("w1", "b1");
        Touch(repo.MainPath, 1, 2, 3, 4, 5);
        Touch(worktree, 1, 2, 3);

        Assert.Equal(RepositoryPath(repo.MainPath), RepositoryPath(MainCheckout.Root(worktree)));
        Assert.Equal(5, SolCounter.Current(worktree));
        Assert.Equal(6, SolCounter.Next(worktree));

        Touch(worktree, 6, 7);

        Assert.Equal(5, SolCounter.Current(worktree));
        Assert.Equal(8, SolCounter.Next(worktree));
    }

    [Fact]
    public void An_overflowing_sol_filename_is_skipped_without_throwing()
    {
        Touch(root, 1, 2);
        File.WriteAllText(Path.Combine(SnapshotStore.Folder(root), "sol-9999999999999.json"), "{}");

        Assert.Equal([1, 2], SnapshotStore.List(SnapshotStore.Folder(root)));
    }

    private static string RepositoryPath(string path) => Path.GetFullPath(path).TrimEnd('\\', '/');

    public void Dispose()
    {
        try
        {
            Directory.Delete(root, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }
}
