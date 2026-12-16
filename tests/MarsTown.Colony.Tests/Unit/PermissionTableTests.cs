using MarsTown.Colony.Permissions;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T023: the permission table (US4 sc.7, FR-011, FR-016).</summary>
public sealed class PermissionTableTests
{
    private static readonly PermissionTable Table = PermissionTable.Default;

    [Fact]
    public void Every_action_appears_exactly_once_with_its_allowed_actors()
    {
        Assert.Equal(
            ["mark-planned", "start-new-day", "approve-merge", "demolish-house", "say", "sync-status"],
            Table.Actions.Select(a => a.Name));
        Assert.All(Table.Actions, a => Assert.NotEmpty(a.Allowed));
        Assert.All(Table.Actions, a => Assert.Same(a, Table.Find(a.Name)));
    }

    [Theory]
    [InlineData("mark-planned")]
    [InlineData("start-new-day")]
    [InlineData("approve-merge")]
    [InlineData("demolish-house")]
    public void Developer_only_actions_are_allowed_for_the_commander_alone(string name)
    {
        var action = Table.Find(name)!;

        Assert.Equal([Actor.Commander], action.Allowed);
        Assert.False(action.Allows(Actor.Watney));
        Assert.False(action.Allows(Actor.Agent));
        Assert.False(string.IsNullOrWhiteSpace(action.RefusalReason));
    }

    [Fact]
    public void Only_Watney_says_things_and_anyone_may_run_the_status_sync()
    {
        Assert.Equal([Actor.Watney], Table.Find("say")!.Allowed);
        Assert.Equal(Actors.All, Table.Find("sync-status")!.Allowed);
    }

    [Fact]
    public void The_actions_owned_by_later_features_name_them()
    {
        Assert.Equal("feature 8", Table.Find("start-new-day")!.OwnedBy);
        Assert.Equal("feature 6", Table.Find("approve-merge")!.OwnedBy);
        Assert.Equal("feature 11", Table.Find("demolish-house")!.OwnedBy);
        Assert.Null(Table.Find("mark-planned")!.OwnedBy);
    }

    [Theory]
    [InlineData("commit")]
    [InlineData("merge")]
    [InlineData("push")]
    public void There_is_no_commit_merge_or_push_action(string name)
    {
        Assert.Null(Table.Find(name));
        Assert.DoesNotContain(Table.Actions, a => a.Name.Contains(name, StringComparison.Ordinal) && a.Name != "approve-merge");
    }

    [Theory]
    [InlineData("commander", Actor.Commander)]
    [InlineData("watney", Actor.Watney)]
    [InlineData("agent", Actor.Agent)]
    public void Actors_have_wire_names(string name, Actor actor)
    {
        Assert.Equal(name, actor.Name());
        Assert.Equal(actor, Actors.Parse(name));
    }

    [Fact]
    public void An_unknown_actor_name_does_not_parse() => Assert.Null(Actors.Parse("developer"));
}
