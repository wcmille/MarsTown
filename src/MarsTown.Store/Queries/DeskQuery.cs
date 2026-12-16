using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>The version 2 views (contract section 7): open questions, decisions and state events, oldest first.</summary>
internal static class DeskQuery
{
    public static QueryResult OpenQuestions(SqliteConnection? connection) => Run(connection, "open-questions", "v_open_questions");

    public static QueryResult PendingDecisions(SqliteConnection? connection) =>
        Run(connection, "pending-decisions", "v_pending_decisions", ["deferred"], (r, row) => row["deferred"] = r.GetBoolean(12));

    public static QueryResult Decisions(SqliteConnection? connection) => Run(connection, "decisions", "v_decisions", DecisionColumns, Decision);

    public static QueryResult PendingActions(SqliteConnection? connection) =>
        Run(connection, "pending-actions", "v_pending_actions", DecisionColumns, Decision);

    public static QueryResult SubjectState(SqliteConnection? connection) =>
        Run(connection, "subject-state", "v_subject_state", ["subject", "subject_agent", "state"], (r, row) =>
        {
            row["subject"] = r.GetString(12);
            row["subject_agent"] = r.IsDBNull(13) ? null : r.GetString(13);
            row["state"] = r.GetString(14);
        });

    private static readonly string[] DecisionColumns = ["actionable", "acted_on"];

    private static void Decision(SqliteDataReader reader, JsonObject row)
    {
        row["actionable"] = reader.GetBoolean(12);
        row["acted_on"] = reader.GetBoolean(13);
    }

    private static QueryResult Run(
        SqliteConnection? connection, string name, string view, string[]? extraColumns = null, Action<SqliteDataReader, JsonObject>? extras = null)
    {
        if (connection is null)
        {
            return new QueryResult(name, null, [], []);
        }

        using var command = connection.CreateCommand();
        var columns = extraColumns is null ? EventRows.Columns : $"{EventRows.Columns}, {string.Join(", ", extraColumns)}";
        command.CommandText = $"SELECT {columns} FROM {view} ORDER BY id;";
        return EventRows.Query(name, command, extras);
    }
}
