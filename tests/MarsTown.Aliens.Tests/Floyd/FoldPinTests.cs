using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>
/// Pins the whole colony (aliens, Floyds, stale worktrees, tracked tests, warnings and sites) of a long seeded mix of
/// every event the fold reads, across worktrees that share a path, its case or its branch, so a faster fold (D7) is
/// shown to give the same colony.
/// </summary>
public sealed class FoldPinTests
{
    /// <summary>The SHA-256 of <see cref="Describe"/> for the colony of <see cref="Script"/> as the fold gave it at 9ecc4f8.</summary>
    private const string PinnedHash = "879DA53FFFD337F71425DC7BC20AB1EDCF43ADE92CF1BC593E7C689EEA931326";

    /// <summary>The SHA-256 of the hunts and sites after every fifth event of the first 300, as the fold gave them at 9ecc4f8.</summary>
    private const string PinnedPrefixHash = "51D3AA4B9F1A4FC5B30B024B3136E2E07151DF3E457FE70CE38F67F7053D4B6B";

    private static readonly WorktreeKey[] Worktrees =
    [
        new("C:/repo/W1", "b1"),
        new("c:/REPO/w1", "b1"),
        new("C:/repo/W1", "b9"),
        new("C:/repo/W2", "b2"),
        new("C:/repo/W3", "b3"),
    ];

    private static readonly IReadOnlySet<string> Landed = new HashSet<string>(StringComparer.Ordinal) { "c1", "c3" };

    [Fact]
    public void A_long_seeded_mix_of_events_gives_the_pinned_colony()
    {
        var colony = AlienProjector.Project(Script(1500).Rows, Landed);

        Assert.Equal(PinnedHash, Hash(Describe(colony)));
    }

    [Fact]
    public void Each_prefix_of_the_mix_gives_the_pinned_hunts_and_sites()
    {
        var rows = Script(300).Rows;
        var text = new StringBuilder();
        for (var length = 5; length <= rows.Count; length += 5)
        {
            var colony = AlienProjector.Project(rows.Take(length), Landed);
            text.AppendJoin(',', colony.Floyds.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={f.Value}")).Append(';')
                .AppendJoin(',', colony.Sites.Select(s => $"{s.WorktreePath}@{s.Branch}={s.Floyd}/{s.Aliens.Count}/{s.LandedBodies}")).Append('\n');
        }

        Assert.Equal(PinnedPrefixHash, Hash(text.ToString()));
    }

    [Fact]
    public void Floyd_goes_home_when_his_bugs_are_dead_though_a_failing_test_alien_still_fights()
    {
        var events = new EventScript();
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1")));
        events.Add(Reports.AgentResults(new Result("N.C.Other", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.Fix", "green", "B1", "c9")));

        var colony = events.Project();

        Assert.Equal(FloydState.Home, colony.FloydOf(EventScript.W1.WorktreePath));
        Assert.Equal(1, colony.OpenWoundedCount);
    }

    /// <summary>A seeded mix of hunts, bug reports, results and closes: small pools of tests, bugs and commits so they meet.</summary>
    internal static EventScript Script(int count)
    {
        var events = new EventScript();
        var random = new Seeded(20261222);
        var bugReports = new List<long>();
        for (var i = 0; i < count; i++)
        {
            var key = Worktrees[random.Next(Worktrees.Length)];
            switch (random.Next(10))
            {
                case 0:
                    events.Add(Reports.Started(random.Next(2) == 0 ? "Floyd" : "floyd"), key);
                    break;
                case 1:
                    events.Add(Reports.Done(), key);
                    break;
                case 2:
                case 3:
                    var bugs = Enumerable.Range(0, random.Next(4)).Select(_ => RandomBug(random)).ToArray();
                    bugReports.Add(events.Add(random.Next(8) == 0 ? Reports.BugFoundBy("Hodor", bugs) : Reports.BugFound(bugs), key));
                    break;
                case 4:
                case 5:
                case 6:
                    events.Add(Reports.AgentResults([.. Enumerable.Range(0, 1 + random.Next(3)).Select(_ => RandomResult(random))]), key);
                    break;
                case 7:
                    events.Add(random.Next(4) == 0 ? Reports.GameUnreadable(i) : Reports.GameResults(i, [.. Enumerable.Range(0, random.Next(3)).Select(_ => RandomResult(random))]), key);
                    break;
                default:
                    var target = random.Next(3) switch
                    {
                        0 when bugReports.Count > 0 => $"{bugReports[random.Next(bugReports.Count)]}-{random.Next(3)}",
                        1 => "B" + random.Next(15),
                        _ => "nothing",
                    };
                    events.Add(Reports.AlienClosed(target), key);
                    break;
            }
        }

        return events;
    }

    /// <summary>Every field of the colony and of its sites, one line each, in their order.</summary>
    internal static string Describe(AlienColony colony)
    {
        var text = new StringBuilder(colony.ToJson().ToJsonString()).Append('\n');
        foreach (var site in colony.Sites)
        {
            text.Append(site.Index).Append(' ').Append(site.WorktreePath).Append(' ').Append(site.Branch).Append(' ')
                .Append(site.Floyd).Append(' ').Append(site.LandedBodies).Append(' ')
                .AppendJoin(',', site.Aliens.Select(a => a.Id)).Append('\n');
        }

        return text.ToString();
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static Bug RandomBug(Seeded random) => new(
        "B" + random.Next(15),
        "bug " + random.Next(100),
        random.Next(3) == 0 ? null : "N.C.T" + random.Next(10),
        random.Next(5) switch
        {
            0 => null,
            1 => JsonValue.Create(7),
            _ => JsonValue.Create(random.Next(3) + 1),
        });

    private static Result RandomResult(Seeded random) => new(
        "N.C.T" + random.Next(10),
        random.Next(2) == 0 ? "red" : "green",
        random.Next(3) == 0 ? "B" + random.Next(15) : null,
        random.Next(3) == 0 ? "c" + random.Next(6) : null);

    /// <summary>A linear congruential generator, so the script never depends on the runtime's <see cref="Random"/>.</summary>
    private sealed class Seeded(ulong seed)
    {
        private ulong state = seed;

        public int Next(int bound)
        {
            state = (state * 6364136223846793005UL) + 1442695040888963407UL;
            return (int)((state >> 33) % (ulong)bound);
        }
    }
}
