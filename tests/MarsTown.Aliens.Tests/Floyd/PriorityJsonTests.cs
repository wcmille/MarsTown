using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>
/// 018 T007 (FR-007, FR-010, US4 sc.2 and 3): the colony JSON and the site shapes carry each alien's priority, and
/// priority changes nothing else: state, order, count label, which sites are listed and when a body retires.
/// </summary>
public sealed class PriorityJsonTests
{
    private static EventScript Hunt(bool triaged)
    {
        JsonNode? P(int p) => triaged ? p : null;
        var events = new EventScript();
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(
            new Bug("B1", Test: "N.C.A", Priority: P(1)),
            new Bug("B2", Test: "N.C.B", Priority: P(3)),
            new Bug("B3", Test: "N.C.C", Priority: P(2)),
            new Bug("B4", Test: "N.C.D"),
            new Bug("B5", Test: "N.C.E", Priority: P(1))));
        events.Add(Reports.AgentResults(new Result("N.C.B", "red"), new Result("N.C.C", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.C", "green", Commit: "abc1234"), new Result("N.C.E", "green", Commit: "def5678")));
        events.Add(Reports.AlienClosed("B4"));
        events.Add(Reports.BugFound(new Bug("C1", Priority: P(3))), W2);
        return events;
    }

    private static readonly HashSet<string> Landed = new(StringComparer.Ordinal) { "def5678" };

    [Fact]
    public void Each_alien_of_the_colony_json_carries_its_priority_word()
    {
        var json = Hunt(triaged: true).Project().ToJson();

        Assert.Equal(
            ["high", "low", "medium", "unknown", "high", "low"],
            json["aliens"]!.AsArray().Select(a => (string?)a!["priority"]));
    }

    [Fact]
    public void Each_shape_of_a_site_carries_its_priority_word_dead_and_closed_ones_too()
    {
        var sites = AlienSiteLayout.Build(AlienProjector.Project(Hunt(triaged: true).Rows, Landed)).ToJson()["sites"]!.AsArray();

        var shapes = sites[0]!["shapes"]!.AsArray().Select(s => ((string?)s!["state"], (string?)s["priority"])).ToList();

        Assert.Equal([("open", "high"), ("wounded", "low"), ("dead", "medium"), ("closed", "unknown")], shapes);
        Assert.Equal("low", (string?)Assert.Single(sites[1]!["shapes"]!.AsArray())!["priority"]);
    }

    [Fact]
    public void A_colony_without_triage_has_only_unknown_aliens_and_shapes()
    {
        var colony = AlienProjector.Project(Hunt(triaged: false).Rows, Landed);

        Assert.All(colony.ToJson()["aliens"]!.AsArray(), a => Assert.Equal("unknown", (string?)a!["priority"]));
        Assert.All(
            AlienSiteLayout.Build(colony).ToJson()["sites"]!.AsArray().SelectMany(s => s!["shapes"]!.AsArray()),
            s => Assert.Equal("unknown", (string?)s!["priority"]));
    }

    [Fact]
    public void Two_colonies_that_differ_only_in_priority_are_equal_apart_from_the_priority_keys()
    {
        var triaged = AlienProjector.Project(Hunt(triaged: true).Rows, Landed);
        var plain = AlienProjector.Project(Hunt(triaged: false).Rows, Landed);

        Assert.True(
            JsonNode.DeepEquals(WithoutPriority(AlienSiteLayout.Build(triaged).ToJson()), WithoutPriority(AlienSiteLayout.Build(plain).ToJson())),
            "the site layout differs by more than priority");
        Assert.True(JsonNode.DeepEquals(WithoutPriority(triaged.ToJson()), WithoutPriority(plain.ToJson())), "the colony differs by more than priority");
        Assert.NotEqual(AlienSiteLayout.Build(triaged).ToJson().ToJsonString(), AlienSiteLayout.Build(plain).ToJson().ToJsonString());
    }

    private static JsonNode WithoutPriority(JsonNode node)
    {
        var copy = node.DeepClone();
        Strip(copy);
        return copy;
    }

    private static void Strip(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject o:
                o.Remove("priority");
                foreach (var (_, child) in o)
                {
                    Strip(child);
                }

                break;
            case JsonArray a:
                foreach (var child in a)
                {
                    Strip(child);
                }

                break;
        }
    }
}
