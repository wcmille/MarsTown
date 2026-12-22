using System.Text.Json.Nodes;

namespace MarsTown.Aliens.Tests.Harness;

/// <summary>One bug of a <c>bug_found</c> report.</summary>
public sealed record Bug(string Id, string Description = "a bug", string? Test = null, JsonNode? Priority = null);

/// <summary>One entry of a <c>test_result</c> report.</summary>
public sealed record Result(string Test, string Color, string? Bug = null, string? Commit = null);

/// <summary>The reports of template v2 (docs/colony-report-template.md) this feature reads.</summary>
public static class Reports
{
    public static JsonObject Started(string agent = "Floyd") => Agent(agent, "started", 1);

    public static JsonObject Done(string agent = "Floyd") => Agent(agent, "done", 1);

    public static JsonObject BugFound(params Bug[] bugs) => BugFoundBy("Floyd", bugs);

    public static JsonObject BugFoundBy(string agent, params Bug[] bugs)
    {
        var report = Agent(agent, "bug_found", 2);
        report["place_type"] = "alien-attack-site";
        report["detail"] = new JsonObject
        {
            ["count"] = bugs.Length,
            ["bugs"] = new JsonArray([.. bugs.Select(b =>
            {
                var bug = new JsonObject { ["id"] = b.Id, ["description"] = b.Description };
                if (b.Test is not null)
                {
                    bug["test"] = b.Test;
                }

                if (b.Priority is not null)
                {
                    bug["priority"] = b.Priority.DeepClone();
                }

                return (JsonNode)bug;
            })]),
        };
        return report;
    }

    /// <summary>A version 1 <c>bug_found</c>: no detail, or a free detail that looks like version 2's but is not checked.</summary>
    public static JsonObject BugFoundV1(bool withDetail = false)
    {
        var report = Agent("Floyd", "bug_found", 1);
        if (withDetail)
        {
            report["detail"] = new JsonObject { ["count"] = 1, ["bugs"] = new JsonArray(new JsonObject { ["id"] = "B1", ["description"] = "v1" }) };
        }

        return report;
    }

    /// <summary>An agent's <c>test_result</c>, source <c>agent</c>.</summary>
    public static JsonObject AgentResults(params Result[] results) => TestResult(Agent("Floyd", "test_result", 2), "agent", "ok", null, results);

    /// <summary>The game's <c>test_result</c> (Start new day, 008): actor commander, agent MarsTown, source game.</summary>
    public static JsonObject GameResults(int sol, params Result[] results) => TestResult(Game("test_result"), "game", "ok", sol, results);

    /// <summary>The game's unreadable run: no results.</summary>
    public static JsonObject GameUnreadable(int sol) => TestResult(Game("test_result"), "game", "unreadable", sol, []);

    public static JsonObject AlienClosed(string alien)
    {
        var report = Game("alien_closed");
        report["detail"] = new JsonObject { ["alien"] = alien, ["reason"] = "lost" };
        return report;
    }

    private static JsonObject TestResult(JsonObject report, string source, string outcome, int? sol, Result[] results)
    {
        var detail = new JsonObject { ["source"] = source, ["outcome"] = outcome };
        if (sol is { } s)
        {
            detail["sol"] = s;
        }

        detail["results"] = new JsonArray([.. results.Select(r =>
        {
            var result = new JsonObject { ["test"] = r.Test, ["result"] = r.Color };
            if (r.Bug is not null)
            {
                result["bug"] = r.Bug;
            }

            if (r.Commit is not null)
            {
                result["commit"] = r.Commit;
            }

            return (JsonNode)result;
        })]);
        report["detail"] = detail;
        return report;
    }

    private static JsonObject Agent(string agent, string kind, int version) => new()
    {
        ["template_version"] = version,
        ["actor"] = "agent",
        ["agent"] = agent,
        ["kind"] = kind,
    };

    private static JsonObject Game(string kind) => new()
    {
        ["template_version"] = 2,
        ["actor"] = "commander",
        ["agent"] = "MarsTown",
        ["kind"] = kind,
    };
}
