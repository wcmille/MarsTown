using System.Globalization;
using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>Folds the stored events into aliens and Floyd's hunt state (data-model.md). Pure: the same rows give the same colony.</summary>
public static class AlienProjector
{
    /// <summary>
    /// The colony of <paramref name="rows"/>. With <paramref name="landed"/>, the commits known to be on main, dead aliens
    /// whose fix commit is among them are left out of the sites; they stay in <see cref="AlienColony.Aliens"/> (US6).
    /// With <paramref name="worktreeExists"/>, a Floyd still hunting in a worktree that is gone (his <c>started</c> came, his
    /// <c>done</c> never did) is home, so his site, which has no alien, is not listed.
    /// </summary>
    public static AlienColony Project(IEnumerable<EventRow> rows, IReadOnlySet<string>? landed = null, Func<string, bool>? worktreeExists = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var fold = new Fold();
        foreach (var row in rows.OrderBy(r => r.Id))
        {
            fold.Apply(row);
        }

        return fold.Result(landed, worktreeExists);
    }

    /// <summary>One Floyd's hunt state with his latest event and its worktree, for the site's label.</summary>
    private sealed record FloydMark(FloydState State, long LastId, WorktreeKey Key);

    /// <summary>The state of the fold: the aliens so far, in the order they appeared, and Floyd's hunt.</summary>
    private sealed class Fold
    {
        private readonly List<Builder> aliens = [];
        private readonly List<WorktreeKey> stale = [];
        private readonly List<string> warnings = [];

        // Fix commits of greens that arrived before any alien of their test: the next bug report of that test takes them.
        private readonly Dictionary<(WorktreeKey Key, string Test), string> orphanGreens = [];

        // One Floyd per worktree path, compared ignoring case (FR-017, research R17).
        private readonly Dictionary<string, FloydMark> floyds = new(StringComparer.OrdinalIgnoreCase);

        public void Apply(EventRow row)
        {
            switch (row.Kind)
            {
                case "started" when StoreEventReader.IsFloyd(row.Agent) && FloydOf(row.WorktreePath) == FloydState.Home:
                    SetFloyd(row, FloydState.Hunting);
                    break;
                case "done" when StoreEventReader.IsFloyd(row.Agent):
                    SetFloyd(row, FloydState.Home);
                    break;
                case "bug_found" when StoreEventReader.IsFloyd(row.Agent) && row.TemplateVersion >= 2:
                    SetFloyd(row, BugFound(row) > 0 ? FloydState.AtSite : FloydState.Home);
                    break;
                case "test_result":
                    TestResult(row);
                    break;
                case "alien_closed":
                    var target = Text(row.Detail, "alien");
                    if (OpenToClose(new WorktreeKey(row.WorktreePath, row.Branch), target) is { } closed)
                    {
                        closed.Enter(AlienState.ClosedLost, row);
                    }
                    else
                    {
                        warnings.Add($"alien_closed event {row.Id} matched no open alien for '{target}' ({row.WorktreePath} @ {row.Branch}).");
                    }

                    break;
            }

            SendHomeWithoutAliens();
        }

        private FloydState FloydOf(string path) => floyds.TryGetValue(path, out var mark) ? mark.State : FloydState.Home;

        private void SetFloyd(EventRow row, FloydState state) =>
            floyds[row.WorktreePath] = new FloydMark(state, row.Id, new WorktreeKey(row.WorktreePath, row.Branch));

        /// <summary>A Floyd at his site goes home when none of his aliens is open or wounded (FR-005), per worktree path.</summary>
        private void SendHomeWithoutAliens()
        {
            foreach (var (path, mark) in floyds.Where(f => f.Value.State == FloydState.AtSite).ToList())
            {
                if (!aliens.Any(a => a.BugId is not null && a.IsActive && WorktreeKey.SamePath(a.Worktree.WorktreePath, path)))
                {
                    floyds[path] = mark with { State = FloydState.Home };
                }
            }
        }

        /// <summary>The colony; a failing-test alien is stale while its worktree's latest game run is unreadable (FR-014).</summary>
        public AlienColony Result(IReadOnlySet<string>? landed, Func<string, bool>? worktreeExists)
        {
            var built = aliens.Select(a => a.Build(a.Source == AlienSource.FailingTest && a.IsActive && stale.Contains(a.Worktree))).ToList();
            var tracked = built
                .Where(a => a.Test is not null && (a.IsActive || a.Stale))
                .Select(a => a.Test!)
                .ToHashSet(StringComparer.Ordinal);
            var current = floyds.ToDictionary(f => f.Key, f => f.Value with { State = Present(f.Key, f.Value.State, worktreeExists) }, StringComparer.OrdinalIgnoreCase);
            var states = current.ToDictionary(f => f.Key, f => f.Value.State, StringComparer.OrdinalIgnoreCase);
            return new AlienColony(built, states, [.. stale], tracked)
            {
                Sites = AlienSites.List(built, [.. current.Values.Select(f => (f.State, f.LastId, f.Key))], landed),
                Warnings = [.. warnings],
            };
        }

        /// <summary>A hunt that never reported an alien and whose worktree is gone is over: no <c>done</c> will come.</summary>
        private static FloydState Present(string path, FloydState state, Func<string, bool>? worktreeExists) =>
            state == FloydState.Hunting && worktreeExists is not null && !worktreeExists(path) ? FloydState.Home : state;

        /// <summary>
        /// One open alien per bug, <c>&lt;event id&gt;-&lt;index&gt;</c> (A3); gives the number of bugs. A new alien whose test
        /// has an orphan green is dead at once.
        /// </summary>
        private int BugFound(EventRow row)
        {
            var bugs = row.Detail?["bugs"] as JsonArray ?? [];
            var key = new WorktreeKey(row.WorktreePath, row.Branch);
            var created = new List<Builder>();
            for (var i = 0; i < bugs.Count; i++)
            {
                var bug = bugs[i] as JsonObject;
                var test = Text(bug, "test");
                var priority = PriorityOf(bug);
                if (test is not null && Active(key, test) is { } same)
                {
                    // One alien per test (FR-007): the bug names the test of an alien that is already fighting.
                    same.BugId = Text(bug, "id");
                    same.Description = Text(bug, "description");

                    // 018 FR-006: the latest report that gives a priority wins; one with none leaves it.
                    same.Priority = priority ?? same.Priority;
                    continue;
                }

                var alien = new Builder(Id(row, i.ToString(CultureInfo.InvariantCulture)), key, AlienSource.FloydReport)
                {
                    BugId = Text(bug, "id"),
                    Description = Text(bug, "description"),
                    Test = test,
                    Priority = priority ?? AlienPriority.Unknown,
                };
                alien.Enter(AlienState.Open, row);
                aliens.Add(alien);
                created.Add(alien);
            }

            // After the loop, so a second bug of the report with the same test has joined its alien first.
            foreach (var alien in created)
            {
                if (alien.Test is { } test && orphanGreens.Remove((key, test), out var commit))
                {
                    alien.FixCommit = commit;
                    alien.Enter(AlienState.Dead, row);
                }
            }

            return bugs.Count;
        }

        /// <summary>
        /// Each red result wounds its alien or makes one; each green kills a wounded alien, or an open one when it names a
        /// fix commit (data-model.md transitions), or gives its commit to the test's latest alien when that one is dead with
        /// no fix commit.
        /// </summary>
        private void TestResult(EventRow row)
        {
            var results = row.Detail?["results"] as JsonArray ?? [];
            var key = new WorktreeKey(row.WorktreePath, row.Branch);
            var unreadable = row.IsUnreadable;
            if (row.IsGameRun)
            {
                MarkStale(key, unreadable);
            }

            if (unreadable)
            {
                return;
            }

            for (var i = 0; i < results.Count; i++)
            {
                var result = results[i] as JsonObject;
                if (Text(result, "test") is not { } test)
                {
                    continue;
                }

                switch (Text(result, "result"))
                {
                    case "red":
                        Red(row, key, i, test, Text(result, "bug"));
                        break;
                    case "green":
                        Green(row, key, test, Text(result, "bug"), Text(result, "commit"));
                        break;
                }
            }
        }

        /// <summary>
        /// Kills the active alien matched by test in this worktree, or by bug id (same worktree first, then
        /// cross-worktree) when no test match exists: a wounded one always, an open one (no red was reported) only when the
        /// green names a fix commit. A later green with a commit fills a missing fix commit on a dead alien. A green with a
        /// commit that finds no alien of its test or bug at all is kept as an orphan for a later bug report.
        /// </summary>
        private void Green(EventRow row, WorktreeKey key, string test, string? bug, string? commit)
        {
            if ((Active(key, test) ?? ActiveByBug(key, bug)) is { } active)
            {
                if (active.State == AlienState.Wounded || commit is not null)
                {
                    active.FixCommit = commit;
                    active.Enter(AlienState.Dead, row);
                }

                return;
            }

            if (commit is null)
            {
                return;
            }

            var latest = Latest(key, test) ?? LatestByBug(key, bug);
            if (latest is null)
            {
                orphanGreens.TryAdd((key, test), commit);
            }
            else if (latest is { State: AlienState.Dead, FixCommit: null })
            {
                // A later green names the fix of an alien that died without one (US6); state and history stay.
                latest.FixCommit = commit;
            }
        }

        /// <summary>The most recent alien of the test in the worktree, whatever its state.</summary>
        private Builder? Latest(WorktreeKey key, string test) =>
            aliens.LastOrDefault(a => a.Worktree == key && string.Equals(a.Test, test, StringComparison.Ordinal));

        /// <summary>The most recent alien of the bug, preferring the same worktree before falling back across worktrees.</summary>
        private Builder? LatestByBug(WorktreeKey key, string? bug) =>
            bug is null
                ? null
                : aliens.LastOrDefault(a => a.Worktree == key && a.BugId == bug)
                  ?? aliens.LastOrDefault(a => a.BugId == bug);

        /// <summary>
        /// Wounds the active alien of the test, or adopts an open alien of the named bug (preferring the same worktree,
        /// then cross-worktree, even if a tentative test name was already set), or keeps an already-active alien of that
        /// bug wounded without duplicating it; otherwise creates a new wounded alien <c>&lt;event id&gt;-t&lt;index&gt;</c>,
        /// linked to the dead alien of the same test if any.
        /// </summary>
        private void Red(EventRow row, WorktreeKey key, int index, string test, string? bug)
        {
            // The test fails again, so an earlier green of it fixes nothing.
            orphanGreens.Remove((key, test));
            if ((Active(key, test) ?? Adopt(key, bug, test) ?? ActiveByBug(key, bug)) is { } alien)
            {
                if (alien.State == AlienState.Open)
                {
                    alien.Enter(AlienState.Wounded, row);
                }

                return;
            }

            var dead = aliens.LastOrDefault(a => a.Worktree == key && a.Test == test && a.State == AlienState.Dead);
            var created = new Builder(Id(row, "t" + index.ToString(CultureInfo.InvariantCulture)), key, AlienSource.FailingTest)
            {
                Test = test,
                Previous = dead?.Id,
            };
            created.Enter(AlienState.Wounded, row);
            aliens.Add(created);
        }

        /// <summary>The game's latest run of a worktree decides its stale mark: unreadable sets it, readable clears it.</summary>
        private void MarkStale(WorktreeKey key, bool unreadable)
        {
            stale.Remove(key);
            if (unreadable)
            {
                stale.Add(key);
            }
        }

        private Builder? Active(WorktreeKey key, string test) =>
            aliens.FirstOrDefault(a => a.Worktree == key && a.IsActive && string.Equals(a.Test, test, StringComparison.Ordinal));

        private Builder? ActiveByBug(WorktreeKey key, string? bug) =>
            bug is null
                ? null
                : aliens.FirstOrDefault(a => a.Worktree == key && a.IsActive && a.BugId == bug)
                  ?? aliens.FirstOrDefault(a => a.IsActive && a.BugId == bug);

        private Builder? OpenToClose(WorktreeKey key, string? id) =>
            id is null
                ? null
                : aliens.FirstOrDefault(a => a.Worktree == key && a.State == AlienState.Open && a.Id == id)
                  ?? aliens.FirstOrDefault(a => a.Worktree == key && a.State == AlienState.Open && a.BugId == id)
                  ?? aliens.FirstOrDefault(a => a.State == AlienState.Open && a.Id == id)
                  ?? aliens.FirstOrDefault(a => a.State == AlienState.Open && a.BugId == id);

        private Builder? Adopt(WorktreeKey key, string? bug, string test)
        {
            if (bug is null)
            {
                return null;
            }

            var alien = aliens.FirstOrDefault(a => a.Worktree == key && a.State == AlienState.Open && a.BugId == bug);
            if (alien is null && !aliens.Any(a => a.Worktree == key && a.IsActive && a.BugId == bug))
            {
                alien = aliens.FirstOrDefault(a => a.State == AlienState.Open && a.BugId == bug);
            }

            alien?.Test = test;
            return alien;
        }

        /// <summary>
        /// The priority a bug gives (018 FR-005): 1 high, 2 medium, 3 low; null when it gives none or a value the store
        /// would reject, read softly so an event written past the check never fails the projection.
        /// </summary>
        private static AlienPriority? PriorityOf(JsonObject? bug) =>
            bug?["priority"] is JsonValue value && value.GetValueKind() == System.Text.Json.JsonValueKind.Number && int.TryParse(value.ToJsonString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number switch
                {
                    1 => AlienPriority.High,
                    2 => AlienPriority.Medium,
                    3 => AlienPriority.Low,
                    _ => null,
                }
                : null;

        private static string Id(EventRow row, string suffix) => $"{row.Id.ToString(CultureInfo.InvariantCulture)}-{suffix}";

        private static string? Text(JsonObject? node, string name) => EventRow.Text(node, name);
    }

    /// <summary>One alien while the fold runs.</summary>
    private sealed class Builder(string id, WorktreeKey worktree, AlienSource source)
    {
        private readonly List<AlienEvent> history = [];

        public string Id { get; } = id;

        public WorktreeKey Worktree { get; } = worktree;

        public AlienSource Source { get; } = source;

        public string? BugId { get; set; }

        public string? Description { get; set; }

        public string? Test { get; set; }

        public string? Previous { get; init; }

        /// <summary>The commit of the green result that killed it (US6), or null.</summary>
        public string? FixCommit { get; set; }

        /// <summary>Floyd's triage of the bug (018); never changed by a state change.</summary>
        public AlienPriority Priority { get; set; }

        public AlienState State { get; private set; }

        public bool IsActive => State is AlienState.Open or AlienState.Wounded;

        public void Enter(AlienState state, EventRow row)
        {
            State = state;
            history.Add(new AlienEvent(state, row.Id, row.RecordedAt));
        }

        public Alien Build(bool stale) => new(Id, Worktree, Source, BugId, Description, Test, State, Previous, stale, [.. history], FixCommit, Priority);
    }
}
