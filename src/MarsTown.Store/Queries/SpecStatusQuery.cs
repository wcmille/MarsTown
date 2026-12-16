using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>"Which specs are Planned?" (User Story 7): the latest recorded status of each spec, by feature.</summary>
internal static class SpecStatusQuery
{
    public static QueryResult Run(SqliteConnection? connection, string? status)
    {
        if (status is not null && !ReportTemplate.SpecStatuses.Contains(status))
        {
            throw new StoreException($"unknown status '{status}'; allowed statuses: {string.Join(", ", ReportTemplate.SpecStatuses)}");
        }

        var rows = new List<JsonObject>();
        var skipped = new List<JsonObject>();
        if (connection is not null)
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT event_id, template_version, feature, status, changed_by, changed_at, worktree_path, branch, agent, recorded_at
                  FROM v_spec_status
                 WHERE $status IS NULL OR status = $status
                 ORDER BY feature;
                """;
            command.Parameters.AddWithValue("$status", (object?)status ?? DBNull.Value);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (!EventRows.Skip(reader, 0, 1, skipped))
                {
                    rows.Add(new JsonObject
                    {
                        ["feature"] = reader.GetString(2),
                        ["status"] = reader.GetString(3),
                        ["changed_by"] = reader.IsDBNull(4) ? null : reader.GetString(4),
                        ["changed_at"] = reader.IsDBNull(5) ? null : reader.GetString(5),
                        ["worktree_path"] = reader.GetString(6),
                        ["branch"] = reader.GetString(7),
                        ["agent"] = reader.GetString(8),
                        ["recorded_at"] = reader.GetString(9),
                        ["event_id"] = reader.GetInt64(0),
                    });
                }
            }
        }

        return new QueryResult("spec-status", null, rows, skipped);
    }
}
