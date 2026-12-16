using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>The <c>Workplace:</c> line format (contracts/workplace-line.md).</summary>
public sealed class WorkplaceLineTests
{
    private const string Header = "---\nname: hodor\ndescription: builds features\n---\n";

    [Fact]
    public void One_type_is_read()
    {
        Assert.Equal(["construction-site"], WorkplaceLine.Parse(Header + "Workplace: construction-site\nBody text.\n"));
    }

    [Fact]
    public void Several_types_are_read_in_order_and_order_does_not_matter_to_readers()
    {
        Assert.Equal(["farm", "architecture-place"], WorkplaceLine.Parse(Header + "Workplace: farm, architecture-place\n"));
    }

    [Fact]
    public void A_missing_line_gives_no_types()
    {
        Assert.Empty(WorkplaceLine.Parse(Header + "Hodor builds features.\nA workplace is mentioned here: not a line.\n"));
    }

    [Fact]
    public void Extra_spaces_and_windows_line_ends_are_ignored()
    {
        Assert.Equal(["farm", "architecture-place"], WorkplaceLine.Parse(Header + "  Workplace:   farm ,   architecture-place   \r\nNext\r\n"));
    }

    [Fact]
    public void Spaces_underscores_and_capitals_mean_the_same_hyphenated_type()
    {
        Assert.Equal(["trash-area", "colony-center", "construction-site"], WorkplaceLine.Parse(Header + "Workplace: Trash Area, colony_center, CONSTRUCTION-site\n"));
    }

    [Fact]
    public void An_unknown_spelling_is_kept_as_text_for_the_reader_to_warn_about()
    {
        Assert.Equal(["moon-base"], WorkplaceLine.Parse(Header + "Workplace: moon base\n"));
    }

    [Fact]
    public void Empty_entries_and_repeats_are_dropped_and_only_the_first_line_counts()
    {
        Assert.Equal(["farm"], WorkplaceLine.Parse(Header + "Workplace: farm, , Farm\nWorkplace: data-core\n"));
    }

    [Theory]
    [InlineData("construction-site", "construction-site")]
    [InlineData("Construction Site", "construction-site")]
    [InlineData(" alien_attack  site ", "alien-attack-site")]
    public void Report_place_types_are_normalized_the_same_way(string placeType, string expected)
    {
        Assert.Equal(expected, WorkplaceLine.Normalize(placeType));
    }
}
