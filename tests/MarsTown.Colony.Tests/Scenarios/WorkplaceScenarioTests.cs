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
    public void US1_4_D11_with_the_farm_his_only_type_a_Wright_report_naming_none_puts_him_at_the_farm()
    {
        var scenario = ScenarioRunner.Load("workplaces-listed-types");
        scenario["script"] = new JsonArray(JsonNode.Parse("""{"step":"report","report":{"actor":"agent","agent":"Wright","kind":"progress"}}"""));
        scenario["expected"] = JsonNode.Parse("""
            {"agents":[
              {"name":"Scrooge","known":true,"house":"house:scrooge","workplace_types":["audit-office"],"place":"house:scrooge","last_report":null},
              {"name":"Wright","known":true,"house":"house:wright","workplace_types":["farm"],"place":"farm",
               "last_report":{"kind":"progress","feature":null,"place_type":null,"recorded_at":"2026-12-16T10:00:00.000Z","live":true}}],
             "warnings":[]}
            """);

        var result = ScenarioRunner.Check("workplaces-listed-types (no type named)", scenario, ScenarioRunner.DeriveParts("agents", "warnings"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void D11_a_Wright_report_still_naming_architecture_place_leaves_him_home_with_place_type_not_listed()
    {
        var scenario = ScenarioRunner.Load("workplaces-listed-types");
        scenario["script"] = new JsonArray(JsonNode.Parse("""{"step":"report","report":{"actor":"agent","agent":"Wright","kind":"progress","place_type":"architecture-place"}}"""));
        scenario["expected"] = JsonNode.Parse("""
            {"agents":[
              {"name":"Scrooge","known":true,"house":"house:scrooge","workplace_types":["audit-office"],"place":"house:scrooge","last_report":null},
              {"name":"Wright","known":true,"house":"house:wright","workplace_types":["farm"],"place":"house:wright",
               "last_report":{"kind":"progress","feature":null,"place_type":"architecture-place","recorded_at":"2026-12-16T10:00:00.000Z","live":true}}],
             "warnings":[{"code":"place-type-not-listed","subject":"Wright","message":"report names place type 'architecture-place', which is not in the agent's Workplace: list; the agent stays at its house"}]}
            """);

        var result = ScenarioRunner.Check("workplaces-listed-types (architecture-place)", scenario, ScenarioRunner.DeriveParts("agents", "warnings"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void D11_architecture_place_is_no_longer_a_registry_type()
    {
        Assert.False(PlaceTypes.IsKnown("architecture-place"));
        Assert.DoesNotContain("architecture-place", PlaceTypes.All);
    }

    [Fact]
    public void US1_7_11_Scrooge_naming_a_feature_is_at_its_building_and_Xavier_stays_at_the_review_office() =>
        ScenarioRunner.Run("workplaces-scrooge-building", ScenarioRunner.DeriveParts("agents", "warnings"));

    [Theory]
    [InlineData(null, "audit-office", null)]
    [InlineData("099-nothing", "audit-office", "report names feature '099-nothing', which has no spec; the agent goes to the audit office")]
    public void US1_8_Scrooge_with_no_feature_or_a_feature_with_no_spec_is_at_the_audit_office(string? feature, string place, string? warning)
    {
        var scenario = ScenarioRunner.Load("workplaces-scrooge-building");
        var report = new JsonObject { ["actor"] = "agent", ["agent"] = "Scrooge", ["kind"] = "started", ["feature"] = feature };
        scenario["script"] = new JsonArray(new JsonObject { ["step"] = "report", ["report"] = report });
        var warnings = new JsonArray();
        if (warning is not null)
        {
            warnings.Add(new JsonObject { ["code"] = "place-feature-missing", ["subject"] = "Scrooge", ["message"] = warning });
        }

        warnings.Add(new JsonObject { ["code"] = "status-out-of-step", ["subject"] = "004-map-ui-shell", ["message"] = "the store has no copy; the spec file says Draft" });
        scenario["expected"] = new JsonObject
        {
            ["scrooge_place"] = place,
            ["warnings"] = warnings,
        };

        var result = ScenarioRunner.Check("workplaces-scrooge-building (" + (feature ?? "no feature") + ")", scenario, context =>
        {
            var colony = JsonNode.Parse(ScenarioRunner.DeriveColony(context))!.AsObject();
            var scrooge = colony["agents"]!.AsArray().Single(a => (string)a!["name"]! == "Scrooge")!;
            return new JsonObject { ["scrooge_place"] = scrooge["place"]!.DeepClone(), ["warnings"] = colony["warnings"]!.DeepClone() }.ToJsonString();
        });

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
