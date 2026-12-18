namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>004 US12 (FR-029, FR-030): the building lines grow with the house row, and the alien sites move with the last column.</summary>
public class Us12ColumnsTests
{
    internal static ColonyView Colony(int houses, int buildings, AlienSitesView? aliens = null) => ColonyView.Empty with
    {
        Features = [.. Enumerable.Range(0, buildings).Select(i => FeatureFixture.Feature("solid", "Planned", 2, 2, id: $"f{i}", number: i))],
        Agents = [.. Enumerable.Range(0, houses).Select(i => new AgentView($"a{i}", $"house:a{i}", null))],
        Alien = aliens,
    };

    private static int Left(Scene scene, string objectId, string part) =>
        scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == objectId && p.Part == part).Points.Min(p => p.X);

    [Theory]
    [InlineData(0, 4)]
    [InlineData(6, 4)]
    public void Sc1_up_to_6_houses_a_line_holds_4_buildings(int houses, int perRow) => Wraps(houses, perRow);

    [Theory]
    [InlineData(7, 5)]
    [InlineData(8, 6)]
    [InlineData(10, 7)]
    public void Sc2_past_6_houses_the_line_grows(int houses, int perRow) => Wraps(houses, perRow);

    private static void Wraps(int houses, int perRow)
    {
        var scene = SceneBuilder.Build(Colony(houses, perRow + 1));

        // Building N starts the second line, 3 tiles down ty from building 0: 96 px left of it.
        Assert.Equal(Left(scene, "building:f0", "lot") - 96, Left(scene, $"building:f{perRow}", "lot"));
        Assert.Equal(Left(scene, "building:f0", "lot") + (96 * (perRow - 1)), Left(scene, $"building:f{perRow - 1}", "lot"));
    }

    [Theory]
    [InlineData(6, 4)]
    [InlineData(10, 7)]
    public void Sc3_the_alien_sites_stand_just_past_the_last_column(int houses, int perRow)
    {
        var aliens = AlienSiteTests.With(0, 0, AlienSiteTests.Site(0, "away", 0)).Alien;

        var scene = SceneBuilder.Build(Colony(houses, perRow, aliens));

        var site = Layout.Project((3 * perRow) + 3, Layout.AlienSiteFirstY + Layout.AlienSiteSize);
        Assert.Equal(site.X, Left(scene, "alien-site:0", "alien_site"));
    }

    [Fact]
    public void No_two_footprints_overlap_for_0_to_20_houses_and_0_to_40_buildings()
    {
        static (string Name, int X, int Y, int W, int H) Box(string name, Tile t, int w, int h) => (name, t.X, t.Y, w, h);
        for (var houses = 0; houses <= 20; houses++)
        {
            var n = Layout.BuildingsPerRow(houses);
            for (var buildings = 0; buildings <= 40; buildings++)
            {
                List<(string Name, int X, int Y, int W, int H)> boxes =
                [
                    Box("core", Layout.DataCoreTile, 1, 1),
                    Box("center", Layout.ColonyCenterTile, 2, 2),
                    Box("audit", Layout.WorkplaceTile("audit-office")!.Value, 2, 2),
                    Box("review", Layout.WorkplaceTile("review-office")!.Value, 2, 2),
                    Box("farm", Layout.FarmTile, Layout.FarmWidth, Layout.FarmDepth(buildings, n)),
                    .. Enumerable.Range(0, houses).Select(i => Box($"house {i}", Layout.HouseTile(i), 1, 1)),
                    .. Enumerable.Range(0, buildings).Select(i => Box($"building {i}", Layout.BuildingTile(i, n), 2, 2)),
                    .. Enumerable.Range(0, Layout.MaxAlienSites).Select(i => Box($"site {i}", Layout.AlienSiteTile(i, n), 4, 4)),
                ];
                for (var i = 0; i < boxes.Count; i++)
                {
                    for (var j = i + 1; j < boxes.Count; j++)
                    {
                        var (a, b) = (boxes[i], boxes[j]);
                        Assert.False(
                            a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H,
                            $"{a.Name} overlaps {b.Name} with {houses} houses and {buildings} buildings");
                    }
                }
            }
        }
    }
}
