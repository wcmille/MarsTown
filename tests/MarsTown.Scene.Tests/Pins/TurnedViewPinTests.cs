using System.Security.Cryptography;
using System.Text;
using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins the whole scene, draw order included, of sample colonies in each turned view (1 to 7), against
/// <c>Pins/turned-view-pins.txt</c>; the scene output pins hold view 0 only. Recorded 2026-12-22 before the draw order
/// was made faster (S3), so the faster order must give the same scenes.
/// </summary>
public class TurnedViewPinTests
{
    private static readonly string PinsFile = Path.Combine(AppContext.BaseDirectory, "Pins", "turned-view-pins.txt");

    [Fact]
    public void Every_turned_view_of_the_sample_colonies_draws_exactly_the_pinned_scene()
    {
        var actual = new SortedDictionary<string, string>(StringComparer.Ordinal);
        string[] fixtures = ["agents", "anonymous", "cutaway", "height", "presence", "stages", "stale", "three-specs"];
        foreach (var f in fixtures)
        {
            var view = ColonyReader.Read(Fixture.Text(f + ".json"));
            for (var turn = 1; turn < 8; turn++)
            {
                var scene = SceneBuilder.Build(view, [], null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = turn });
                actual[$"{f}/{turn}"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(SceneText.Serialize(scene))))[..16].ToLowerInvariant();
            }
        }

        var pinned = File.ReadAllLines(PinsFile).Where(l => l.Length > 0).Select(l => l.Split(' ')).ToDictionary(p => p[0], p => p[1], StringComparer.Ordinal);
        var changed = actual.Keys.Union(pinned.Keys).Where(k => actual.GetValueOrDefault(k) != pinned.GetValueOrDefault(k)).Order(StringComparer.Ordinal).ToList();
        if (changed.Count > 0)
        {
            var path = Path.Combine(Path.GetTempPath(), "marstown-turned-view-pins.txt");
            File.WriteAllText(path, string.Concat(actual.Select(h => $"{h.Key} {h.Value}\n")));
            Assert.Fail($"changed (colony/view): {string.Join(", ", changed.Take(20))}; the actual pins are in {path}");
        }
    }
}
