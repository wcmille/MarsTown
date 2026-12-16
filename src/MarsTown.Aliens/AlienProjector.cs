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

        public void Enter(AlienState state, EventRow row)
        {
            State = state;
            history.Add(new AlienEvent(state, row.Id, row.RecordedAt));
        }

        public Alien Build() => new(Id, Worktree, source, BugId, Description, Test, State, Previous, false, [.. history]);
    }
}
