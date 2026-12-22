using MarsTown.Colony.Model;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// The place directory finds a feature's building by full folder name first, then by number, as 003 does: with
/// <c>002-a</c> and <c>2-b</c>, <c>2-b</c> is <c>2-b</c> although <c>002-a</c> also has number 2 and comes first.
/// </summary>
public sealed class PlaceDirectoryLookupTests
{
    private static readonly ColonyPlaceDirectory Places = new(new ColonyModel(
        [Feature("002-a", 2), Feature("2-b", 2)], [], [], [], [], [], [], []));

    private static Feature Feature(string id, int number) =>
        new(id, number, id, "Planned", "Planned", true, "solid", 1, 1, false, 0.5);

    [Theory]
    [InlineData("construction-site", "2-b", "construction-site:2-b")]
    [InlineData("construction-site", "2", "construction-site:002-a")]
    [InlineData("audit-office", "2-b", "construction-site:2-b")]
    [InlineData("audit-office", "2", "construction-site:002-a")]
    public void A_building_is_found_by_full_name_before_number(string placeType, string feature, string id)
    {
        var place = Places.Resolve(placeType, feature);

        Assert.NotNull(place);
        Assert.Equal(id, place.Id);
        Assert.True(place.IsBuilding);
    }
}
