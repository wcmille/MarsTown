using MarsTown.Colony.Permissions;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T010 (research R8, 003 US4 sc.7): the desk's rows in 003's permission table.</summary>
public sealed class DeskPermissionsTests
{
    public static TheoryData<string> CommanderOnly => new(DeskPermissions.CommanderOnly);

    [Fact]
    public void Every_desk_action_is_in_the_table_exactly_once()
    {
        using var fixture = new DeskFixture();
        var names = fixture.Table().Actions.Select(a => a.Name).ToList();

        Assert.Equal(
            ["mark-planned", "back-to-draft", "answer-question", "approve-merge", "reject-merge", "defer-merge", "ask-question"],
            DeskPermissions.All);
        foreach (var action in DeskPermissions.All)
        {
            Assert.Single(names, n => n == action);
        }
    }

    [Theory]
    [MemberData(nameof(CommanderOnly))]
    public void Each_commander_only_row_allows_the_commander_alone(string action)
    {
        using var fixture = new DeskFixture();

        Assert.Equal([Actor.Commander], fixture.Table().Find(action)!.Allowed);
    }

    [Fact]
    public void Ask_question_is_for_agents_and_the_commander_not_Watney()
    {
        using var fixture = new DeskFixture();

        Assert.Equal([Actor.Commander, Actor.Agent], fixture.Table().Find("ask-question")!.Allowed);
    }

    [Theory]
    [InlineData("agent", "refused")]
    [InlineData("watney", "refused")]
    [InlineData("commander", "unavailable")]
    public void A_fake_developer_only_action_is_refused_for_others_and_allowed_for_the_commander(string actor, string status)
    {
        using var fixture = new DeskFixture();
        var table = fixture.Table();
        table.Register("fake-desk-action", [Actor.Commander], "feature 6");
        var service = new ActionService(table, fixture.Folder, fixture.Reader, fixture.Writer, fixture.Clock);

        var result = service.Act(new ActionRequest("fake-desk-action", actor));

        Assert.Equal(status, result.Status);
        Assert.Equal(status == "refused" ? 1 : 0, fixture.Events().Count);
    }
}
