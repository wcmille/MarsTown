using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T009 (research R7): the desk section is part of the colony JSON through 003's contributor hook.</summary>
public sealed class DeskContributorTests
{
    [Fact]
    public void The_colony_JSON_holds_the_desk_section_as_the_desk_view_writes_it()
    {
        using var fixture = new DeskFixture();
        fixture.WriteSpec("001-a", "Draft");
        fixture.Question("Hodor", "which of A or B?");
        var registry = DeskBeacons.Default();

        var colony = ColonyOpener.Open(fixture.Folder, fixture.Reader, [new DeskContributor(registry, fixture.Folder, fixture.Store)]);

        var desk = JsonNode.Parse(ColonyJson.Write(colony))!["desk"];
        JsonAssert.Equal(JsonNode.Parse(DeskView.Write(registry, DeskContext.Open(fixture.Folder, fixture.Store)))!["desk"]!.ToJsonString(), desk);
        Assert.DoesNotContain(colony.Warnings, w => w.Code == "contributor-failed");
    }
}
