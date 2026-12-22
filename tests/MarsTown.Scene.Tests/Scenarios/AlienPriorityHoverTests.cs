namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 018 T015 (US3, FR-009): hovering an alien names its priority in words after its worktree and branch; nothing of the
/// priority is drawn on the map otherwise.
/// </summary>
public class AlienPriorityHoverTests
{
    private static readonly string[] Words = ["High (1)", "Medium (2)", "Low (3)", "Unknown"];

    private static string? HoverText(AlienShapeView shape)
    {
        var view = AlienSiteTests.With(sites: AlienSiteTests.Site(0, "at_site", 1, shape));
        var spot = SceneBuilder.AlienSlotSpot(0, shape.Slot);
        return Hover.At(SceneBuilder.Build(view, []), view, spot with { Y = spot.Y - 6 });
    }

    [Theory]
    [InlineData("high", "High (1)")]
    [InlineData("medium", "Medium (2)")]
    [InlineData("low", "Low (3)")]
    [InlineData("unknown", "Unknown")]
    public void Hovering_an_alien_names_its_worktree_branch_and_priority(string priority, string words)
    {
        var shape = AlienSiteTests.Shape("41-0", "open", 0, worktree: "C:/work/a-parser", branch: "fix-parser") with { Priority = priority };

        Assert.Equal($"C:/work/a-parser \u00b7 fix-parser \u00b7 {words}", HoverText(shape));
    }

    [Fact]
    public void An_alien_with_no_worktree_reads_just_its_priority()
    {
        var shape = AlienSiteTests.Shape("41-0", "open", 0) with { Worktree = null, Branch = null, Priority = "low" };

        Assert.Equal("Low (3)", HoverText(shape));
    }

    [Fact]
    public void An_alien_with_no_branch_reads_its_worktree_and_priority()
    {
        var shape = AlienSiteTests.Shape("41-0", "open", 0, worktree: "C:/work/a") with { Branch = null, Priority = "high" };

        Assert.Equal("C:/work/a \u00b7 High (1)", HoverText(shape));
    }

    [Fact]
    public void No_priority_words_are_drawn_on_the_map_while_nothing_is_hovered()
    {
        var shapes = new[] { "high", "medium", "low", "unknown" }.Select((p, i) => AlienSiteTests.Shape($"a{i}", "open", i) with { Priority = p }).ToArray();
        var scene = SceneBuilder.Build(AlienSiteTests.With(sites: AlienSiteTests.Site(0, "at_site", 4, shapes)), []);

        var texts = scene.Primitives.Concat(scene.Labels).OfType<TextPrimitive>().Select(t => t.Text).ToList();

        Assert.DoesNotContain(texts, t => Words.Any(w => t.Contains(w, StringComparison.Ordinal)));
    }
}
