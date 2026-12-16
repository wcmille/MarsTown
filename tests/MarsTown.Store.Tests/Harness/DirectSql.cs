using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Harness;

/// <summary>Direct SQL, as an agent with only a SQLite client would use it (FR-013).</summary>
public static class DirectSql
{
    /// <summary>
    /// Inserts a report: the columns taken from the report (or placeholders when it is not JSON),
    /// with one column optionally overridden.
    /// </summary>
    public static void Insert(SqliteConnection db, string worktreePath, string branch, string report, (string Column, string Value)? overrideColumn = null)
    {
        string Column(string name, string fromReport, string placeholder) =>
            overrideColumn?.Column == name ? "$override" : $"CASE WHEN json_valid($r) THEN {fromReport} ELSE {placeholder} END";

        using var command = db.CreateCommand();
        command.CommandText = $"""
            INSERT INTO events (worktree_path, branch, template_version, actor, agent, kind, feature, place_type, message, detail, report)
            SELECT $wt, $br,
                   {Column("template_version", "json_extract($r, '$.template_version')", "1")},
                   {Column("actor", "json_extract($r, '$.actor')", "'agent'")},
                   {Column("agent", "json_extract($r, '$.agent')", "'Hodor'")},
                   {Column("kind", "json_extract($r, '$.kind')", "'started'")},
                   {Column("feature", "json_extract($r, '$.feature')", "NULL")},
                   {Column("place_type", "json_extract($r, '$.place_type')", "NULL")},
                   {Column("message", "json_extract($r, '$.message')", "NULL")},
                   {Column("detail", "json_extract($r, '$.detail')", "NULL")},
                   $r;
            """;
        command.Parameters.AddWithValue("$wt", worktreePath);
        command.Parameters.AddWithValue("$br", branch);
        command.Parameters.AddWithValue("$r", report);
        if (overrideColumn is { } o)
        {
            object value = o.Column == "template_version" ? long.Parse(o.Value, CultureInfo.InvariantCulture) : o.Value;
            command.Parameters.AddWithValue("$override", value);
        }

        command.ExecuteNonQuery();
    }

    public static void Execute(SqliteConnection db, string sql)
    {
        using var command = db.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public static object? Scalar(SqliteConnection db, string sql)
    {
        using var command = db.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
