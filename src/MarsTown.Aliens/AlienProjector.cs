using System.Globalization;
using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>Folds the stored events into aliens and Floyd's hunt state (data-model.md). Pure: the same rows give the same colony.</summary>
public static partial class AlienProjector
{
    /// <summary>
    /// The colony of <paramref name="rows"/>. With <paramref name="landed"/>, the commits known to be on main, dead aliens
    /// whose fix commit is among them are left out of the sites; they stay in <see cref="AlienColony.Aliens"/> (US6).
    /// With <paramref name="worktreeExists"/>, a Floyd still hunting in a worktree that is gone (his <c>started</c> came, his
    /// <c>done</c> never did) is home, so his site, which has no alien, is not listed.
    /// </summary>
    public static AlienColony Project(IEnumerable<EventRow> rows, IReadOnlySet<string>? landed = null, Func<string, bool>? worktreeExists = null) =>
        Project(rows, landed, (FoldCost?)null, worktreeExists);

    /// <summary>As above, counting the fold's work in <paramref name="cost"/>.</summary>
    internal static AlienColony Project(IEnumerable<EventRow> rows, IReadOnlySet<string>? landed, FoldCost? cost, Func<string, bool>? worktreeExists = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var fold = new Fold(cost);
        foreach (var row in rows.OrderBy(r => r.Id))
        {
            fold.Apply(row);
        }

        return fold.Result(landed, worktreeExists);
    }

    /// <summary>One Floyd's hunt state with his latest event and its worktree, for the site's label.</summary>
    private sealed record FloydMark(FloydState State, long LastId, WorktreeKey Key);

    /// <summary>
    /// The state of the fold: the aliens so far, in the order they appeared, and Floyd's hunt. The aliens are also kept
    /// by test, by bug and by id, each in the order they appeared, so a lookup never walks every alien (D7).
    /// </summary>
    private sealed class Fold(FoldCost? cost)
    {
        private readonly List<Builder> aliens = [];
        private readonly List<WorktreeKey> stale = [];
        private readonly List<string> warnings = [];

        private readonly Index<(WorktreeKey Key, string Test)> byTest = new(cost);
        private readonly Index<(WorktreeKey Key, string Bug)> byKeyBug = new(cost);
        private readonly Index<string> byBug = new(cost);
        private readonly Index<string> byId = new(cost);

        // Open or wounded aliens with a bug, per worktree path compared ignoring case: Floyd stays at his site while any.
        private readonly Dictionary<string, int> activeBugs = new(StringComparer.OrdinalIgnoreCase);

        // The paths whose count above changed during the current event.
        private readonly HashSet<string> touched = new(StringComparer.OrdinalIgnoreCase);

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
                        Enter(closed, AlienState.ClosedLost, row);
                    }
                    else
                    {
                        warnings.Add($"alien_closed event {row.Id} matched no open alien for '{target}' ({row.WorktreePath} @ {row.Branch}).");
                    }

                    break;
            }

            touched.Add(row.WorktreePath);
            SendHomeWithoutAliens();
        }

        private FloydState FloydOf(string path) => floyds.TryGetValue(path, out var mark) ? mark.State : FloydState.Home;

        private void SetFloyd(EventRow row, FloydState state) =>
            floyds[row.WorktreePath] = new FloydMark(state, row.Id, new WorktreeKey(row.WorktreePath, row.Branch));

        /// <summary>
        /// A Floyd at his site goes home when none of his aliens is open or wounded (FR-005), per worktree path. Only the
        /// paths the event touched can change: a Floyd reaches his site by his own event, and a count reaches 0 by a change.
        /// </summary>
        private void SendHomeWithoutAliens()
        {
            foreach (var path in touched)
            {
                cost?.Visit();
                if (floyds.TryGetValue(path, out var mark) && mark.State == FloydState.AtSite && activeBugs.GetValueOrDefault(path) == 0)
                {
                    floyds[path] = mark with { State = FloydState.Home };
                }
            }

            touched.Clear();
        }

        /// <summary>Adds a new alien, last in every order.</summary>
        private void Add(Builder alien)
        {
            aliens.Add(alien);
            Index(alien);
        }

        /// <summary>Moves <paramref name="alien"/> into <paramref name="state"/>, keeping the indexes in step.</summary>
        private void Enter(Builder alien, AlienState state, EventRow row)
        {
            Unindex(alien);
            alien.Enter(state, row);
            Index(alien);
        }

        private void SetTest(Builder alien, string? test)
        {
            Unindex(alien);
            alien.Test = test;
            Index(alien);
        }

        private void SetBug(Builder alien, string? bug)
        {
            Unindex(alien);
            alien.BugId = bug;
            Index(alien);
        }

        private void Index(Builder alien) => Reindex(alien, add: true);

        private void Unindex(Builder alien) => Reindex(alien, add: false);

        private void Reindex(Builder alien, bool add)
        {
            byId.Update(alien.Id, alien, add);
            if (alien.Test is { } test)
            {
                byTest.Update((alien.Worktree, test), alien, add);
            }

            if (alien.BugId is { } bug)
            {
                byKeyBug.Update((alien.Worktree, bug), alien, add);
                byBug.Update(bug, alien, add);
                if (alien.IsActive)
                {
                    var path = alien.Worktree.WorktreePath;
                    activeBugs[path] = activeBugs.GetValueOrDefault(path) + (add ? 1 : -1);
                    touched.Add(path);
                }
            }
        }

        /// <summary>The colony; a failing-test alien is stale while its worktree's latest game run is unreadable (FR-014).</summary>
        public AlienColony Result(IReadOnlySet<string>? landed, Func<string, bool>? worktreeExists)
        {
            var staleKeys = stale.ToHashSet();
            var built = aliens.Select(a => a.Build(a.Source == AlienSource.FailingTest && a.IsActive && staleKeys.Contains(a.Worktree))).ToList();
            var tracked = built
                .Where(a => a.Test is not null && (a.IsActive || a.Stale))
                .Select(a => a.Test!)
                .ToHashSet(StringComparer.Ordinal);
            var current = floyds.ToDictionary(f => f.Key, f => f.Value with { State = Present(f.Key, f.Value.State, worktreeExists) }, StringComparer.OrdinalIgnoreCase);
            var states = current.ToDictionary(f => f.Key, f => f.Value.State, StringComparer.OrdinalIgnoreCase);
            return new AlienColony(built, states, [.. stale], tracked)
            {
                Sites = AlienSites.List(built, [.. current.Values.Select(f => (f.State, f.LastId, f.Key))], landed, cost),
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
                    SetBug(same, Text(bug, "id"));
                    same.Description = Text(bug, "description");

                    // 018 FR-006: the latest report that gives a priority wins; one with none leaves it.
                    same.Priority = priority ?? same.Priority;
                    continue;
                }

                var alien = new Builder(Id(row, i.ToString(CultureInfo.InvariantCulture)), key, AlienSource.FloydReport, aliens.Count)
                {
                    BugId = Text(bug, "id"),
                    Description = Text(bug, "description"),
                    Test = test,
                    Priority = priority ?? AlienPriority.Unknown,
                };
                Add(alien);
                Enter(alien, AlienState.Open, row);
                created.Add(alien);
            }

            // After the loop, so a second bug of the report with the same test has joined its alien first.
            foreach (var alien in created)
            {
                if (alien.Test is { } test && orphanGreens.Remove((key, test), out var commit))
                {
                    alien.FixCommit = commit;
                    Enter(alien, AlienState.Dead, row);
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
                    Enter(active, AlienState.Dead, row);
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
        private Builder? Latest(WorktreeKey key, string test) => byTest[(key, test)]?.Last;

        /// <summary>The most recent alien of the bug, preferring the same worktree before falling back across worktrees.</summary>
        private Builder? LatestByBug(WorktreeKey key, string? bug) =>
            bug is null ? null : byKeyBug[(key, bug)]?.Last ?? byBug[bug]?.Last;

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
                    Enter(alien, AlienState.Wounded, row);
                }

                return;
            }

            var dead = byTest[(key, test)]?.LastDead;
            var created = new Builder(Id(row, "t" + index.ToString(CultureInfo.InvariantCulture)), key, AlienSource.FailingTest, aliens.Count)
            {
                Test = test,
                Previous = dead?.Id,
            };
            Add(created);
            Enter(created, AlienState.Wounded, row);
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

        private Builder? Active(WorktreeKey key, string test) => byTest[(key, test)]?.FirstActive;

        private Builder? ActiveByBug(WorktreeKey key, string? bug) =>
            bug is null ? null : byKeyBug[(key, bug)]?.FirstActive ?? byBug[bug]?.FirstActive;

        private Builder? OpenToClose(WorktreeKey key, string? id) =>
            id is null
                ? null
                : byId[id]?.FirstOpenIn(key)
                  ?? byKeyBug[(key, id)]?.FirstOpen
                  ?? byId[id]?.FirstOpen
                  ?? byBug[id]?.FirstOpen;

        private Builder? Adopt(WorktreeKey key, string? bug, string test)
        {
            if (bug is null)
            {
                return null;
            }

            var alien = byKeyBug[(key, bug)]?.FirstOpen;
            if (alien is null && byKeyBug[(key, bug)]?.FirstActive is null)
            {
                alien = byBug[bug]?.FirstOpen;
            }

            if (alien is not null)
            {
                SetTest(alien, test);
            }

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

    /// <summary>
    /// One alien while the fold runs; <paramref name="order"/> is its place among the aliens. Its test, bug and state
    /// change only through the fold, which keeps its indexes in step.
    /// </summary>
    private sealed class Builder(string id, WorktreeKey worktree, AlienSource source, int order)
    {
        private readonly List<AlienEvent> history = [];

        public string Id { get; } = id;

        public int Order { get; } = order;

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
