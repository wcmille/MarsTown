using System.Text.Json.Nodes;

namespace MarsTown.Store;

/// <summary>
/// The answer to a query: its name, an optional answer ("nobody" or "on it"), the rows,
/// and the events skipped because they were written under a newer template version.
/// </summary>
public sealed record QueryResult(string Query, string? Answer, IReadOnlyList<JsonObject> Rows, IReadOnlyList<JsonObject> Skipped)
{
    public JsonObject ToJson()
    {
        var json = new JsonObject { ["status"] = "ok", ["query"] = Query };
        if (Answer is not null)
        {
            json["answer"] = Answer;
        }

        json["rows"] = new JsonArray([.. Rows.Select(r => r.DeepClone())]);
        json["skipped"] = new JsonArray([.. Skipped.Select(r => r.DeepClone())]);
        return json;
    }
}
