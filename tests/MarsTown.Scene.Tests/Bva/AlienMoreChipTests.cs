namespace MarsTown.Scene.Tests.Bva;

public sealed class AlienMoreChipTests
{
    // Boundary: exactly one hidden open or wounded alien. The chip already says "site" for one hidden site, and labels
    // elsewhere count one in the singular ("1 task", "1 finding"); "(1 aliens)" is the plural at a count of one.
    [Fact]
    public void One_hidden_alien_is_counted_in_the_singular_on_the_more_sites_chip()
    {
        var sites = Enumerable.Range(0, 6)
            .Select(i => new AlienSiteView(i, "w" + i, null, "home", 1, 1, false, [new AlienShapeView($"{i}-0", "open", "upright", false, null, null, null, 0)]))
            .ToArray();
        var view = ColonyView.Empty with { Alien = new AlienSitesView(7, 7, false, [.. sites], 1, 1) };

        var text = SceneBuilder.Build(view, []).Primitives.OfType<TextPrimitive>().Single(t => t.Part == "alien_more").Text;

        Assert.Equal("+1 more site (1 alien)", text);
    }
}
