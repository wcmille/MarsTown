using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>User Story 6 - the animation table (FR-007, SC-005).</summary>
public sealed class AnimationTableTests
{
    [Fact]
    public void US6_1_every_state_the_model_defines_has_an_animation()
    {
        foreach (var state in Enum.GetValues<AgentState>())
        {
            Assert.True(AnimationTable.Default.Entries.ContainsKey(state), $"no animation for state {state}");
        }

        Assert.Empty(AnimationTable.Default.MissingStates());
    }

    [Fact]
    public void US6_2_a_state_with_no_entry_is_named()
    {
        var partial = new AnimationTable(new Dictionary<AgentState, AnimationId>
        {
            [AgentState.Sleeping] = AnimationId.Sleeping,
            [AgentState.Working] = AnimationId.Welding,
        });

        Assert.Equal([AgentState.Walking, AgentState.WaitingForDecision], partial.MissingStates());
        var error = Assert.Throws<KeyNotFoundException>(() => partial.For(AgentState.Walking));
        Assert.Contains("Walking", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AgentState.Sleeping, AnimationId.Sleeping)]
    [InlineData(AgentState.Walking, AnimationId.Walking)]
    [InlineData(AgentState.Working, AnimationId.Welding)]
    [InlineData(AgentState.WaitingForDecision, AnimationId.StandingWithQuestionMark)]
    public void US6_3_each_state_maps_to_its_placeholder(AgentState state, AnimationId animation)
    {
        Assert.Equal(animation, AnimationTable.Default.For(state));
    }
}
