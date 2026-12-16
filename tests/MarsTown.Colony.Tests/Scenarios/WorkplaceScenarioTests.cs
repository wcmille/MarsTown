using System.Text.Json.Nodes;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>
/// Feature 014 T004 and T018: Scrooge, Xavier and Wright at their workplaces, the not-listed and unknown-type
/// fallbacks, and the registry, pinned with this feature's fixtures. Characterization of 003 (research R0).
/// </summary>
public sealed class WorkplaceScenarioTests
{
    [Fact]
    public void US1_1_3_4_Scrooge_Xavier_and_Wright_stand_at_their_workplaces() =>
        ScenarioRunner.Run("workplaces-at-work", ScenarioRunner.DeriveParts("agents", "places", "warnings"));

    [Fact]
    public void US1_4_5_Wright_naming_the_farm_is_at_the_farm_and_a_type_not_listed_leaves_Scrooge_home_with_a_warning() =>
        ScenarioRunner.Run("workplaces-listed-types", ScenarioRunner.DeriveParts("agents", "warnings"));

    [Fact]
    public void US1_4_with_two_listed_types_a_Wright_report_naming_none_leaves_him_at_his_house()
    {
        var scenario = ScenarioRunner.Load("workplaces-listed-types");
        scenario["script"] = new JsonArray(JsonNode.Parse("""{"step":"report","report":{"actor":"agent","agent":"Wright","kind":"progress"}}"""));
        scenario["expected"] = JsonNode.Parse("""
            {"agents":[
              {"name":"Scrooge","known":true,"house":"house:scrooge","workplace_types":["audit-office"],"place":"house:scrooge","last_report":null},
              {"name":"Wright","known":true,"house":"house:wright","workplace_types":["farm","architecture-place"],"place":"house:wright",
               "last_report":{"kind":"progress","feature":null,"place_type":null,"recorded_at":"2026-12-16T10:00:00.000Z","live":true}}],
             "warnings":[]}
            """);

        var result = ScenarioRunner.Check("workplaces-listed-types (no type named)", scenario, ScenarioRunner.DeriveParts("agents", "warnings"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void US3_1_an_unknown_workplace_type_leaves_the_agent_home_and_is_listed_as_data() =>
        ScenarioRunner.Run("workplaces-unknown-type", ScenarioRunner.DeriveParts("agents", "warnings"));

    [Fact]
    public void US3_2_the_registry_lists_the_places_of_Scrooge_Xavier_and_Wright_beside_the_others()
    {
        Assert.Contains(PlaceTypes.AuditOffice, PlaceTypes.All);
        Assert.Contains(PlaceTypes.ReviewOffice, PlaceTypes.All);
        Assert.Contains(PlaceTypes.Farm, PlaceTypes.All);
        Assert.Contains(PlaceTypes.ConstructionSite, PlaceTypes.All);
    }

    [Fact]
    public void SC_002_every_place_named_in_the_projects_Agent_Workplaces_file_is_in_the_registry()
    {
        var entries = AgentFileReader.ReadWorkplaces(RepositoryRoot());

        Assert.Equal(["audit-office"], entries["scrooge"]);
        Assert.Equal(["review-office"], entries["xavier"]);
        Assert.Contains(PlaceTypes.Farm, entries["wright"]);
        Assert.All(entries.Values.SelectMany(t => t), type => Assert.True(PlaceTypes.IsKnown(type), $"'{type}' is not in the place registry"));
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test output");
    }
}
