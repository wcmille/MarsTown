using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

public sealed class HarnessSmokeTests
{
    [Fact]
    public void Fixture_repo_has_real_worktrees_on_their_branches_and_an_outside_folder()
    {
        using var repo = new FixtureRepo();
        repo.AddWorktree("W1", "b1");
        repo.AddDetachedWorktree("W3");

        Assert.Equal("main", FixtureRepo.Git(repo.MainPath, "branch", "--show-current"));
        Assert.Equal("b1", FixtureRepo.Git(repo.PathOf("W1"), "branch", "--show-current"));
        Assert.Equal(string.Empty, FixtureRepo.Git(repo.PathOf("W3"), "branch", "--show-current"));
        var common = FixtureRepo.Git(repo.PathOf("W1"), "rev-parse", "--path-format=absolute", "--git-common-dir");
        Assert.Equal(repo.CommonDir, Path.GetFullPath(common));
        Assert.True(Directory.Exists(repo.OutsidePath));
    }

    [Fact]
    public void Test_clock_stays_where_it_is_set()
    {
        var clock = new TestClock();
        Assert.Equal(TestClock.DefaultStart, clock.UtcNow);
        clock.Advance(TimeSpan.FromMinutes(29));
        Assert.Equal(TestClock.DefaultStart.AddMinutes(29), clock.UtcNow);
    }

    [Fact]
    public void Json_comparison_is_structural()
    {
        JsonAssert.Equal("""{"a":1,"b":[1,2]}""", JsonNode.Parse("""{ "b": [1, 2], "a": 1 }"""));
        Assert.ThrowsAny<Exception>(() => JsonAssert.Equal("""{"a":1}""", JsonNode.Parse("""{"a":2}""")));
        Assert.ThrowsAny<Exception>(() => JsonAssert.Equal("""{"b":[1,2]}""", JsonNode.Parse("""{"b":[2,1]}""")));
    }

    [Fact]
    public void System_clock_gives_the_current_utc_time()
    {
        var before = DateTimeOffset.UtcNow;
        var now = new SystemClock().UtcNow;
        var after = DateTimeOffset.UtcNow;

        Assert.Equal(TimeSpan.Zero, now.Offset);
        Assert.InRange(now, before, after);
    }
}
