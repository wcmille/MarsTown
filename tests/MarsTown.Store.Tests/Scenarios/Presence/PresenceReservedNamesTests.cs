using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>Presence's reserved names are 003's (template-v2 section 5), compared ignoring case.</summary>
public sealed class PresenceReservedNamesTests
{
    [Fact]
    public void The_reserved_names_are_the_four_names_of_the_registry_in_any_case()
    {
        Assert.True(PresenceCalculator.ReservedNames.SetEquals(["commander", "WATNEY", "StatusSync", "marstown"]));
        Assert.Equal(MarsTown.Colony.Registry.ReservedNames.All.Count, PresenceCalculator.ReservedNames.Count);
    }
}
