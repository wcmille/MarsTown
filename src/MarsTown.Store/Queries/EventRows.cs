using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>Reads event rows into JSON. Stored text is returned as JSON strings, never interpreted (FR-014).</summary>
internal static class EventRows
{
    /// <summary>The event columns, in the order <see cref="Read"/> expects.</summary>
    public const string Columns =
        "id, recorded_at, worktree_path, branch, template_version, actor, agent, kind, feature, place_type, message, detail";

    /// <summary>Runs <paramref name="command"/> (selecting <see cref="Columns"/>) and returns the result.</summary>
    public static QueryResult Query(string name, SqliteCommand command, Action<SqliteDataReader, JsonObject>? extras = null)
    {
        var (rows, skipped) = ReadAll(command, 4, reader =>
        {
            var row = Read(reader);
            extras?.Invoke(reader, row);
            return row;
        });
        return new QueryResult(name, null, rows, skipped);
    }

    /// <summary>
    /// Runs <paramref name="command"/>, whose column 0 is the event id and column <paramref name="versionOrdinal"/>
    /// its template version: each row as <paramref name="read"/> makes it, and the rows skipped for a newer version.
    /// </summary>
    public static (List<JsonObject> Rows, List<JsonObject> Skipped) ReadAll(
        SqliteCommand command, int versionOrdinal, Func<SqliteDataReader, JsonObject> read)
    {
        var rows = new List<JsonObject>();
        var skipped = new List<JsonObject>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (!Skip(reader, 0, versionOrdinal, skipped))
            {
                rows.Add(read(reader));
            }
        }

        return (rows, skipped);
    }

    /// <summary>
    /// True, and listed in <paramref name="skipped"/>, when the row was written under a newer template version
    /// than this tool knows (Edge Cases: older tools say what they skipped).
    /// </summary>
    private static bool Skip(SqliteDataReader reader, int idOrdinal, int versionOrdinal, List<JsonObject> skipped)
    {
        var version = reader.GetInt64(versionOrdinal);
        if (version <= ReportTemplate.LatestVersion)
        {
            return false;
        }

        skipped.Add(new JsonObject { ["event_id"] = reader.GetInt64(idOrdinal), ["template_version"] = version });
        return true;
    }

    private static JsonObject Read(SqliteDataReader reader) => new()
    {
        ["event_id"] = reader.GetInt64(0),
        ["recorded_at"] = reader.GetString(1),
        ["worktree_path"] = reader.GetString(2),
        ["branch"] = reader.GetString(3),
        ["template_version"] = reader.GetInt64(4),
        ["actor"] = reader.GetString(5),
        ["agent"] = reader.GetString(6),
        ["kind"] = reader.GetString(7),
        ["feature"] = Text(reader, 8),
        ["place_type"] = Text(reader, 9),
        ["message"] = Text(reader, 10),
        ["detail"] = reader.IsDBNull(11) ? null : JsonNode.Parse(reader.GetString(11), documentOptions: ReportValidator.JsonOptions),
    };

    /// <summary>An optional text column: null when the row holds none.</summary>
    public static string? Text(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
