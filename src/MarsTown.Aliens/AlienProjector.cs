using System.Globalization;
using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>Folds the stored events into aliens and Floyd's hunt state (data-model.md). Pure: the same rows give the same colony.</summary>
public static class AlienProjector
{
    public static AlienColony Project(IEnumerable<EventRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var fold = new Fold();
        foreach (var row in rows.OrderBy(r => r.Id))
        {
            fold.Apply(row);
        }

        return fold.Result();
    }

    /// <summary>The state of the fold: the aliens so far, in the order they appeared, and Floyd's hunt.</summary>
    private sealed class Fold
    {
        private readonly List<Builder> aliens = [];
        private FloydState floyd = FloydState.Home;

        public void Apply(EventRow row)
        {
            switch (row.Kind)
            {
                case "started" when row.Agent == StoreEventReader.Floyd:
                    floyd = floyd == FloydState.Home ? FloydState.Hunting : floyd;
                    break;
                case "done" when row.Agent == StoreEventReader.Floyd:
                    floyd = FloydState.Home;
                    break;
                case "bug_found" when row.Agent == StoreEventReader.Floyd && row.TemplateVersion >= 2:
                    BugFound(row);
                    break;
                case "test_result":
                    TestResult(row);
                    break;
            }

            if (floyd == FloydState.AtSite && !aliens.Any(a => a.BugId is not null && a.IsActive))
            {
                floyd = FloydState.Home;
            }
        }

        public AlienColony Result() => new(
            [.. aliens.Select(a => a.Build())],
            floyd,
            [],
            new HashSet<string>(StringComparer.Ordinal));

        /// <summary>One open alien per bug, <c>&lt;event id&gt;-&lt;index&gt;</c> (A3); Floyd at the site while any is active.</summary>
        private void BugFound(EventRow row)
        {
            var bugs = row.Detail?["bugs"] as JsonArray ?? [];
            var key = new WorktreeKey(row.WorktreePath, row.Branch);
            for (var i = 0; i < bugs.Count; i++)
            {
                var bug = bugs[i] as JsonObject;
                var alien = new Builder(Id(row, i.ToString(CultureInfo.InvariantCulture)), key, AlienSource.FloydReport)
                {
                    BugId = Text(bug, "id"),
                    Description = Text(bug, "description"),
                    Test = Text(bug, "test"),
                };
                alien.Enter(AlienState.Open, row);
                aliens.Add(alien);
            }

            floyd = bugs.Count > 0 ? FloydState.AtSite : FloydState.Home;
        }

        /// <summary>Each red result wounds its alien or makes one; each green kills a wounded alien (data-model.md transitions).</summary>
        private void TestResult(EventRow row)
        {
            var results = row.Detail?["results"] as JsonArray ?? [];
            var key = new WorktreeKey(row.WorktreePath, row.Branch);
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
                    case "green" when Active(key, test) is { State: AlienState.Wounded } wounded:
                        wounded.Enter(AlienState.Dead, row);
                        break;
                }
            }
        }

        /// <summary>
        /// Wounds the active alien of the test, or the open alien of the named bug that has no test yet (A6); otherwise a
        /// new wounded alien <c>&lt;event id&gt;-t&lt;index&gt;</c>, linked to the dead alien of the same test if any.
        /// </summary>
        private void Red(EventRow row, WorktreeKey key, int index, string test, string? bug)
        {
            if ((Active(key, test) ?? Adopt(key, bug, test)) is { } alien)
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

        private Builder? Active(WorktreeKey key, string test) =>
            aliens.FirstOrDefault(a => a.Worktree == key && a.IsActive && string.Equals(a.Test, test, StringComparison.Ordinal));

        private Builder? Adopt(WorktreeKey key, string? bug, string test)
        {
            var alien = bug is null ? null : aliens.FirstOrDefault(a => a.Worktree == key && a.State == AlienState.Open && a.Test is null && a.BugId == bug);
            alien?.Test = test;
            return alien;
        }

        private static string Id(EventRow row, string suffix) => $"{row.Id.ToString(CultureInfo.InvariantCulture)}-{suffix}";

        private static string? Text(JsonObject? node, string name) =>
            node?[name] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    }

    /// <summary>One alien while the fold runs.</summary>
    private sealed class Builder(string id, WorktreeKey worktree, AlienSource source)
    {
        private readonly List<AlienEvent> history = [];

        public string Id { get; } = id;

        public WorktreeKey Worktree { get; } = worktree;

        public string? BugId { get; init; }

        public string? Description { get; init; }

        public string? Test { get; set; }

        public string? Previous { get; init; }

        public AlienState State { get; private set; }

        public bool IsActive => State is AlienState.Open or AlienState.Wounded;

        public void Enter(AlienState state, EventRow row)
        {
            State = state;
            history.Add(new AlienEvent(state, row.Id, row.RecordedAt));
        }

        public Alien Build() => new(Id, Worktree, source, BugId, Description, Test, State, Previous, false, [.. history]);
    }
}
