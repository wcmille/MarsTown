using System.Text;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T016 (research R4 as changed): Mark Planned edits the status line through 003's SpecStatusEditor only.</summary>
public sealed class MarkPlannedEditTests
{
    [Theory]
    [InlineData("\r\n", false)]
    [InlineData("\n", false)]
    [InlineData("\r\n", true)]
    public void Only_the_status_line_changes_and_every_other_byte_is_kept(string newline, bool bom)
    {
        using var fixture = new DeskFixture();
        var text = fixture.WriteSpec("001-a", "Draft", newline);
        var path = fixture.SpecPath("001-a");
        if (bom)
        {
            File.WriteAllBytes(path, [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)]);
        }

        var result = fixture.Actions().MarkPlanned(DeskActor.Commander, "001-a", confirmed: true);

        Assert.Equal(DeskResult.Done, result.Status);
        var expected = Encoding.UTF8.GetBytes(text.Replace("**Status**: Draft", "**Status**: Planned (2026-12-16)", StringComparison.Ordinal));
        Assert.Equal(bom ? [.. Encoding.UTF8.Preamble, .. expected] : expected, File.ReadAllBytes(path));
    }

    [Fact]
    public void A_non_commander_leaves_the_file_byte_for_byte()
    {
        using var fixture = new DeskFixture();
        fixture.WriteSpec("001-a", "Draft");
        var before = File.ReadAllBytes(fixture.SpecPath("001-a"));

        fixture.Actions().MarkPlanned(DeskActor.Agent("Hodor"), "001-a", confirmed: true);

        Assert.Equal(before, File.ReadAllBytes(fixture.SpecPath("001-a")));
    }
}
