namespace MarsTown.Scene.Tests;

/// <summary>Task T005: the scene reads 003's colony JSON (contracts/colony-input.md) and never fails on it (FR-008).</summary>
public class ColonyReaderTests
{
    [Fact]
    public void Reads_the_features_of_the_contract_example_in_order()
    {
        var view = ColonyReader.Read(Fixture.Text("contract-example.json"));

        Assert.Equal(
            [
                new FeatureView("004-map-ui-shell", 4, "Map, UI Shell and Watney's Data Core", "Draft", true, "annotated-hologram", 4, 6, false, 0.4),
                new FeatureView("draft-idea", null, "Draft idea", "Draft", false, "blueprint", 0, 0, true, 0.0),
            ],
            view.Features);
    }

    [Fact]
    public void Reads_agents_and_leaves_out_reserved_names()
    {
        var view = ColonyReader.Read(Fixture.Text("contract-example.json"));

        Assert.Equal(
            [
                new AgentView("Hodor", "house:hodor", "construction-site:004-map-ui-shell") { WorkplaceTypes = ["construction-site"] },
                new AgentView("Floyd", "house:floyd", null),
            ],
            view.Agents);
    }

    [Fact]
    public void Reads_warnings_object_kinds_and_the_model_version()
    {
        var view = ColonyReader.Read(Fixture.Text("contract-example.json"));

        Assert.Equal(1, view.ModelVersion);
        Assert.Equal([new WarningView("store-missing", "store", "No colony store yet.")], view.Warnings);
        Assert.Equal(["building", "house", "data-core"], view.ObjectKinds);
        Assert.Null(view.Refusal);
        Assert.False(view.IsEmptyColony);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{ \"model_version\": 1 }")]
    [InlineData("{ \"model_version\": 1, \"features\": [], \"agents\": [] }")]
    [InlineData("{ not json")]
    [InlineData("[1, 2, 3]")]
    [InlineData("null")]
    [InlineData("{ \"features\": \"not a list\", \"agents\": 7, \"warnings\": {} }")]
    public void Missing_or_broken_input_gives_an_empty_colony(string json)
    {
        var view = ColonyReader.Read(json);

        Assert.Empty(view.Features);
        Assert.Empty(view.Agents);
        Assert.True(view.IsEmptyColony);
        Assert.Null(view.Refusal);
    }

    [Fact]
    public void Null_input_gives_an_empty_colony()
    {
        Assert.True(ColonyReader.Read(null).IsEmptyColony);
    }

    [Fact]
    public void Missing_or_wrongly_typed_fields_of_a_feature_take_their_defaults()
    {
        var view = ColonyReader.Read("""
            { "features": [ { "id": "x", "tasks_done": "four", "progress": null }, 42, "text" ] }
            """);

        Assert.Equal([new FeatureView("x", null, null, null, null, null, 0, 0, false, 0.0)], view.Features);
    }

    [Fact]
    public void A_newer_model_version_is_refused_with_a_message()
    {
        var view = ColonyReader.Read("""{ "model_version": 2, "features": [ { "id": "a" } ] }""");

        Assert.Empty(view.Features);
        Assert.Equal("This colony was written by a newer MarsTown (model version 2); this map reads version 1.", view.Refusal);
    }
}
