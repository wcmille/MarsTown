namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 005 task T026: the four presence placeholders (welding, walking, sleeping, waiting) and the roof cutaway in one
/// colony, rendered through the command. The image is approved (2026-12-16).
/// </summary>
public class PresenceGoldenTests
{
    [Fact(Skip = "005 T066: the walk now starts on a spot (FR-025); awaiting approval of Golden/candidates/presence.png")]
    public void The_four_presence_placeholders_match_the_approved_golden() => GoldenTests.AssertGolden("presence");

    [Fact]
    public void Presence_rows_change_the_image_and_the_render_is_repeatable()
    {
        var withPresence = GoldenTests.RenderThroughCommand("presence.json");

        Assert.Equal(withPresence, GoldenTests.RenderThroughCommand("presence.json"));
        Assert.NotEqual(GoldenTests.RenderThroughCommand("presence-none.json"), withPresence);
    }
}
