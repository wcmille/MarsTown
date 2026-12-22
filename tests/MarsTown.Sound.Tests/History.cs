using System.Text.Json.Nodes;

namespace MarsTown.Sound.Tests;

/// <summary>History rows for tests, as the store's history query returns them.</summary>
internal static class History
{
    public static JsonObject Row(long id, string kind, string? message = null, JsonObject? detail = null, string agent = "Hodor")
    {
        var row = new JsonObject { ["event_id"] = id, ["kind"] = kind, ["agent"] = agent, ["recorded_at"] = "2026-12-21T10:00:00Z" };
        if (message is not null)
        {
            row["message"] = message;
        }

        if (detail is not null)
        {
            row["detail"] = detail;
        }

        return row;
    }

    public static string Json(params JsonObject[] rows) => new JsonArray([.. rows]).ToJsonString();

    public static JsonObject TestResult(long id, params string[] results) =>
        Row(id, "test_result", "Sol 3 test run", new JsonObject
        {
            ["source"] = "game",
            ["outcome"] = "ok",
            ["results"] = new JsonArray([.. results.Select((r, i) => (JsonNode)new JsonObject { ["test"] = $"T{i}", ["result"] = r })]),
        });

    /// <summary>Events 1 to <paramref name="count"/> of kind started, as a frame.</summary>
    public static SoundFrame Started(int count, int first = 1) =>
        new([.. Enumerable.Range(first, count).Select(i => new SoundEvent(i, SoundKind.AgentStarts))], null);
}
