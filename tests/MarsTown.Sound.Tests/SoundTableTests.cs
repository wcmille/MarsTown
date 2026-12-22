namespace MarsTown.Sound.Tests;

/// <summary>015 FR-014 and D1: one data table, a row per kind, rows 1 to 9 enabled and 10 to 13 off.</summary>
public sealed class SoundTableTests
{
    [Fact]
    public void Has_one_row_per_kind_in_the_spec_order()
    {
        Assert.Equal(Enum.GetValues<SoundKind>(), SoundTable.Default.Select(r => r.Kind));
    }

    [Fact]
    public void Rows_one_to_nine_are_enabled_and_ten_to_thirteen_are_off()
    {
        Assert.Equal(13, SoundTable.Default.Count);
        Assert.All(SoundTable.Default.Take(9), r => Assert.True(r.Enabled, r.Kind.ToString()));
        Assert.All(SoundTable.Default.Skip(9), r => Assert.False(r.Enabled, r.Kind.ToString()));
    }

    [Fact]
    public void Every_row_has_an_event_a_character_and_a_recipe()
    {
        Assert.NotEmpty(SoundTable.Default);
        Assert.All(SoundTable.Default, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Event));
            Assert.False(string.IsNullOrWhiteSpace(r.Character));
            Assert.NotEmpty(r.Recipe);
            Assert.All(r.Recipe, t => Assert.True(t.Seconds > 0));
        });
    }

    [Fact]
    public void Row_finds_a_kind()
    {
        Assert.Equal(SoundKind.TestRed, SoundTable.Default.Row(SoundKind.TestRed).Kind);
    }
}
