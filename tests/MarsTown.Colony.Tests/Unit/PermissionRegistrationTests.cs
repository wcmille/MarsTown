using MarsTown.Colony.Permissions;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T042 (research R15, template-v2 section 9 item 2): later features register their rows.</summary>
public sealed class PermissionRegistrationTests
{
    /// <summary>The later rows of template-v2 section 9, with the actors this test gives them and their feature.</summary>
    public static TheoryData<string, Actor[], string> LaterRows => new()
    {
        { "back-to-draft", [Actor.Commander], "feature 6" },
        { "ask-question", [Actor.Agent], "feature 6" },
        { "answer-question", [Actor.Commander], "feature 6" },
        { "reject-merge", [Actor.Commander], "feature 6" },
        { "defer-merge", [Actor.Commander], "feature 6" },
        { "report", [Actor.Agent, Actor.Watney], "feature 7" },
        { "code-change", [Actor.Agent], "feature 7" },
        { "approve-carol-list", [Actor.Commander], "feature 10" },
        { "build-house", [Actor.Commander], "feature 11" },
        { "build-facility", [Actor.Commander], "feature 11" },
        { "demolish-facility", [Actor.Commander], "feature 11" },
        { "approve-download", [Actor.Commander], "feature 11" },
    };

    [Fact]
    public void Register_adds_a_row_and_the_built_in_rows_stay()
    {
        var table = PermissionTable.Default;

        var row = table.Register("build-house", [Actor.Commander], "feature 11");

        Assert.Same(row, table.Find("build-house"));
        Assert.Equal(
            ["mark-planned", "start-new-day", "approve-merge", "demolish-house", "say", "sync-status", "build-house"],
            table.Actions.Select(a => a.Name));
        Assert.Null(PermissionTable.Default.Find("build-house"));
    }

    [Theory]
    [InlineData("mark-planned")]
    [InlineData("Build_House")]
    [InlineData("build house")]
    [InlineData("-build")]
    [InlineData("build-")]
    [InlineData("")]
    public void An_existing_name_or_a_name_not_in_kebab_case_is_refused_naming_it(string name)
    {
        var error = Assert.Throws<ArgumentException>(() => PermissionTable.Default.Register(name, [Actor.Commander], "feature 99"));

        Assert.Contains($"'{name}'", error.Message);
    }

    [Theory]
    [MemberData(nameof(LaterRows))]
    public void A_registered_action_is_allowed_or_refused_by_the_table_and_names_its_feature(string action, Actor[] allowed, string owner)
    {
        using var fixture = new ColonyFixture(git: true);
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        var clock = new TestClock();
        var store = new FakeStore(clock);
        var table = PermissionTable.Default;
        table.Register(action, allowed, owner);
        var service = new ActionService(table, fixture.Folder, store, store, clock);

        foreach (var actor in Actors.All)
        {
            var result = service.Act(new ActionRequest(action, actor.Name(), "001-a"));

            Assert.Equal(allowed.Contains(actor) ? ActionResult.Unavailable : ActionResult.Refused, result.Status);
            Assert.Equal("001-a", result.Feature);
            Assert.Equal(allowed.Contains(actor) ? $"defined by {owner}" : $"only {string.Join(" or ", allowed.Select(a => a.Name()))} may {action}", result.Reason);
        }

        Assert.Equal(Actors.All.Count - allowed.Length, store.Reports.Count);
        Assert.All(store.Reports, r => Assert.Equal("001-a", r["feature"]!.GetValue<string>()));
    }
}
