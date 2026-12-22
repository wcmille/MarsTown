using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T009, FR-012: an anonymous agent waits for the developer at its place, as a named one does (005 FR-016).</summary>
public sealed class AnonymousWaitingTests
{
    private const string F004 = PresenceScenario.Feature004;
    private static readonly PresenceSettings Settings = new(PresenceSettings.DefaultExpiry, PresenceSettings.DefaultWalk);

    [Fact]
    public void An_open_developer_question_waits_at_the_place()
    {
        var asked = Anon.T0.AddMinutes(2);
        var question = Anon.Report(kind: "question", at: asked);
        var rules = new AnonymousRules(Settings, new FakePlaceDirectory(), asked.AddMinutes(1));

        var row = rules.Row(AnonymousPlaceTests.Group([Anon.Report(feature: F004), question]));
        Assert.Equal(AgentState.WaitingForDecision, row?.State);
        Assert.Equal("construction-site:004-map-ui-shell", row?.Place);
        Assert.True(row?.InsideBuilding);
        Assert.Equal(asked, row?.Since);
    }

    [Fact]
    public void An_answered_question_returns_it_to_working()
    {
        var asked = Anon.T0.AddMinutes(2);
        var question = Anon.Report(kind: "question", at: asked);
        var rules = new AnonymousRules(Settings, new FakePlaceDirectory(), asked.AddMinutes(3))
        {
            Answers = new Dictionary<long, DateTimeOffset> { [question.Id] = asked.AddMinutes(2) },
        };

        var row = rules.Row(AnonymousPlaceTests.Group([Anon.Report(feature: F004), question]));
        Assert.Equal(AgentState.Working, row?.State);
        Assert.Equal(asked.AddMinutes(2), row?.Since);
    }

    [Fact]
    public void A_typed_request_is_not_a_developer_question()
    {
        var rules = new AnonymousRules(Settings, new FakePlaceDirectory(), Anon.T0.AddMinutes(3));
        var row = rules.Row(AnonymousPlaceTests.Group([Anon.Report(feature: F004), Anon.Report(kind: "question", at: Anon.T0.AddMinutes(2), typedRequest: true)]));
        Assert.Equal(AgentState.Working, row?.State);
    }

    [Fact]
    public void Through_the_store_an_unnamed_agent_asking_the_developer_waits()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "general-purpose", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Report("W1", "general-purpose", kind: "question", feature: F004);

        var row = Assert.Single(s.Calculator().Snapshot().Rows, r => r.Anonymous);
        Assert.Equal(AgentState.WaitingForDecision, row.State);
    }
}
