using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>Pins how the colony JSON writes contributed fields: in order, a null value as JSON null, any other value as written.</summary>
public sealed class ContributorFieldsPinTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);

    public ContributorFieldsPinTests()
    {
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        fixture.WriteFile(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nWorkplace: construction site\n");
        fixture.Commit("fixture");
    }

    public void Dispose() => fixture.Dispose();

    private sealed class Contributor(Action<ColonyExtensions> contribute) : IColonyContributor
    {
        public string Name => "pin";

        public void Contribute(ColonyContext context, ColonyExtensions extensions) => contribute(extensions);
    }

    private string Derive(Action<ColonyExtensions> contribute) =>
        ColonyJson.Write(ColonyOpener.Open(fixture.Folder, store: null, [new Contributor(contribute)]));

    [Fact]
    public void Top_level_fields_are_written_in_order_with_null_written_as_null()
    {
        var json = Derive(x =>
        {
            x.SetTopLevel("gap", null);
            x.SetTopLevel("nested", new JsonObject { ["a"] = 1, ["b"] = new JsonArray(true, "x") });
            x.SetTopLevel("text", "plain");
        });

        Assert.EndsWith(",\"gap\":null,\"nested\":{\"a\":1,\"b\":[true,\"x\"]},\"text\":\"plain\"}\n", json);
    }

    [Fact]
    public void The_document_is_compact_with_text_written_as_is_and_one_final_line_feed()
    {
        var json = Derive(x => x.SetTopLevel("text", "café <b> & 'x'"));

        Assert.EndsWith(",\"text\":\"café <b> & 'x'\"}\n", json);
        Assert.Equal(json.Length - 1, json.IndexOf('\n', StringComparison.Ordinal));
        Assert.DoesNotContain('\r', json);
    }

    [Fact]
    public void The_pretty_document_is_indented_with_line_feeds_only_and_one_final_line_feed()
    {
        var json = ColonyJson.Write(ColonyOpener.Open(fixture.Folder, store: null, [new Contributor(x => x.SetTopLevel("text", "café <b>"))]), pretty: true);

        Assert.StartsWith("{\n  \"model_version\": ", json);
        Assert.EndsWith(",\n  \"text\": \"café <b>\"\n}\n", json);
        Assert.DoesNotContain('\r', json);
    }

    [Fact]
    public void Agent_place_and_trash_fields_are_written_with_null_written_as_null()
    {
        var json = Derive(x =>
        {
            x.SetAgentField("Hodor", "mood", null);
            x.SetAgentField("Hodor", "tags", new JsonArray("a", 2));
            x.SetPlaceField("colony-center", "findings", null);
        });

        Assert.Contains("\"mood\":null,\"tags\":[\"a\",2]}", json);
        Assert.Contains("\"findings\":null}", json);
    }

    [Fact]
    public void A_top_level_array_of_row_objects_is_written_in_order_with_every_key_as_given()
    {
        // 017's anonymous_presence: a top-level array of presence rows.
        var json = Derive(x => x.SetTopLevel("anonymous_presence", new JsonArray(
            new JsonObject { ["agent"] = "explore", ["anonymous"] = true, ["name"] = null },
            new JsonObject { ["agent"] = "anonymous", ["file"] = "src/A.cs" })));

        Assert.EndsWith(
            ",\"anonymous_presence\":[{\"agent\":\"explore\",\"anonymous\":true,\"name\":null},{\"agent\":\"anonymous\",\"file\":\"src/A.cs\"}]}\n",
            json);
    }
}
