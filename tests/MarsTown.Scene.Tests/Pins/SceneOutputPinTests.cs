using System.Security.Cryptography;
using System.Text;
using MarsTown.Scene.Sprites;
using MarsTown.Scene.Tests.Scenarios;

namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins the exact scene output, so a refactor of the scene builder keeps every primitive: for each sample colony and
/// each object kind, a hash of its primitives as <see cref="SceneText"/> writes them, against
/// <c>Pins/scene-pins.txt</c>. The golden images pin pixels but most wait for approval; this pins the draw list.
/// A change that is meant to change the drawing updates the pins file from the path the failure names.
/// Re-recorded 2026-12-22 for 018 T014: every sample alien is unknown and so turns dark green (aliens/alien and
/// presence-0 to 2/alien changed; no other kind did).
/// </summary>
public class SceneOutputPinTests
{
    private static readonly string PinsFile = Path.Combine(AppContext.BaseDirectory, "Pins", "scene-pins.txt");

    private static readonly TickerLine[] TickerLines =
    [
        new("Hodor", "t1", "built a floor", false),
        new(Ticker.Watney, "t2", "noted", true),
        new("Floyd", "t3", "found a bug", true),
        new("Carol", "t4", "cleaned up", false),
        new("Picard", "t5", "merged", false),
    ];

    [Fact]
    public void Every_sample_scene_draws_exactly_the_pinned_primitives_for_each_object_kind()
    {
        var actual = Hashes();
        var pinned = File.ReadAllLines(PinsFile).Where(l => l.Length > 0).Select(l => l.Split(' ')).ToDictionary(p => p[0], p => p[1], StringComparer.Ordinal);

        var changed = actual.Keys.Union(pinned.Keys).Where(k => actual.GetValueOrDefault(k) != pinned.GetValueOrDefault(k)).Order(StringComparer.Ordinal).ToList();
        if (changed.Count > 0)
        {
            var path = Path.Combine(Path.GetTempPath(), "marstown-scene-pins.txt");
            File.WriteAllText(path, Format(actual));
            Assert.Fail($"changed (scene/kind): {string.Join(", ", changed.Take(20))}; the actual pins are in {path}");
        }
    }

    private static string Format(SortedDictionary<string, string> hashes) =>
        string.Concat(hashes.Select(h => $"{h.Key} {h.Value}\n"));

    private static SortedDictionary<string, string> Hashes()
    {
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, scene) in Scenes())
        {
            hashes[$"{name}/banner"] = Hash(scene.Banner ?? "");
            foreach (var kind in scene.Primitives.GroupBy(p => p.Kind))
            {
                hashes[$"{name}/{kind.Key}"] = Hash(SceneText.Serialize(scene with { Primitives = [.. kind] }));
            }

            foreach (var kind in scene.Labels.GroupBy(p => p.Kind))
            {
                hashes[$"{name}/{kind.Key}+hover"] = Hash(SceneText.Serialize(scene with { Primitives = [.. kind] }));
            }
        }

        return hashes;
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16].ToLowerInvariant();

    internal static IEnumerable<(string Name, Scene Scene)> Scenes()
    {
        string[] fixtures = ["agents", "anonymous", "contract-example", "cutaway", "empty", "height", "presence", "presence-none", "progress", "stages", "stale", "tentative", "three-specs"];
        foreach (var f in fixtures)
        {
            var view = ColonyReader.Read(Fixture.Text(f + ".json"));
            yield return (f, SceneBuilder.Build(view));
            yield return (f + "+ticker", SceneBuilder.Build(view, TickerLines));
            yield return (f + "+sprites", SceneBuilder.Build(view, [], null, new Sprites()));
            yield return (f + "+somesprites", SceneBuilder.Build(view, [], null, new Sprites(SpriteKey.SolidFloor, SpriteKey.Window, SpriteKey.Stakes, SpriteKey.RoofFlag)));
        }

        var baseView = ColonyReader.Read(Fixture.Text("three-specs.json"));
        yield return ("refusal", SceneBuilder.Build(baseView with { Refusal = "No colony here." }));
        yield return ("empty-colony", SceneBuilder.Build(ColonyView.Empty));
        yield return ("farm", SceneBuilder.Build(baseView, [], Farm("stale")));
        yield return ("farm-unlabeled", SceneBuilder.Build(baseView, [], new FarmLayer(null, [])));
        var aliens = Aliens();
        yield return ("aliens", SceneBuilder.Build(aliens));
        foreach (var (at, k) in new[] { (null, 0), ("2026-12-16T10:05:00Z", 1), ("2026-12-16T11:00:00Z", 2) })
        {
            yield return ($"presence-{k}", SceneBuilder.Build(aliens with { Agents = PresenceAgents(), PresenceAt = at }, TickerLines, null, new Sprites(SpriteKey.Cutaway)));
        }

        yield return ("sleepers-1", SceneBuilder.Build(Sleepers(1)));
        yield return ("sleepers-3", SceneBuilder.Build(Sleepers(3)));
        yield return ("sample-sheet", SampleSheet.Build(["building", "house", "trash-item", "mystery", "other"]));
    }

    private static FarmLayer Farm(string label) => new(label, [
        new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], new Rgba(46, 125, 50)),
        new FarmMark(FarmMarkKind.Label, [new(0.5, 0.5)], new Rgba(200, 240, 160), "A.cs"),
        new FarmMark(FarmMarkKind.Line, [new(0.25, 0.5), new(0.25, 0.25)], new Rgba(200, 240, 160)),
        new FarmMark(FarmMarkKind.Line, [new(0.25, 0.5)], new Rgba(200, 240, 160)),
        new FarmMark(FarmMarkKind.Triangle, [new(0, 1), new(1, 1), new(0.5, 0.5)], new Rgba(200, 240, 160)),
    ]);

    /// <summary>Three sites: every alien state, stale marks, Floyd at a site, a full site, an empty site and hidden sites.</summary>
    private static ColonyView Aliens() => AlienSiteTests.With(
        2,
        5,
        AlienSiteTests.Site(
            0,
            "at_site",
            5,
            AlienSiteTests.Shape("a", "open", 0),
            AlienSiteTests.Shape("b", "wounded", 1, stale: true),
            AlienSiteTests.Shape("c", "dead", 2, stale: true),
            AlienSiteTests.Shape("d", "closed", 3),
            AlienSiteTests.Shape("e", "open", 5, stale: true) with { Branch = null }),
        AlienSiteTests.Site(1, "away", 12, AlienSiteTests.Open(12, "z")),
        AlienSiteTests.Site(2, "at_site", 0));

    /// <summary>Every animation, a walk between a site and a building, a Floyd at his site, an agent without a house and Watney.</summary>
    private static AgentView[] PresenceAgents() =>
    [
        new("Hodor", "house:hodor", null) { Presence = [new("working", "welding", "construction-site:002-colony-store", true, null, null)] },
        new("Floyd", "house:floyd", null)
        {
            Presence =
            [
                new("working", "welding", "alien-attack-site", false, null, "x") { WorktreePath = "c:/REPO" },
                new("walking", "walking", "construction-site:003-colony-model", false, new WalkView("alien-attack-site", "construction-site:003-colony-model", "2026-12-16T10:00:00Z", "2026-12-16T10:10:00Z"), "y"),
            ],
        },
        new("Picard", "house:picard", null) { Presence = [new("waiting", "standing_with_question_mark", null, false, null, null)] },
        new("Carol", "house:carol", null) { Presence = [new("sleeping", "sleeping", null, false, null, null)] },
        new("Wright", null, "construction-site:002-colony-store"),
        new("Xavier", null, null)
        {
            Presence =
            [
                new("sleeping", "sleeping", null, false, null, null),
                new("walking", "walking", "construction-site:002-colony-store", false, new WalkView("construction-site:002-colony-store", "alien-attack-site", "bad", "bad"), null) { WorktreePath = "C:/work/1" },
            ],
        },
        new("Watney", "house:watney", null),
    ];

    /// <summary>
    /// 005 US7: Hodor with <paramref name="count"/> sleeping worktrees and one at work, beside Floyd's empty house and a
    /// stale store (one figure per house, the roof cut away).
    /// </summary>
    private static ColonyView Sleepers(int count) => ColonyView.Empty with
    {
        Features = [new FeatureView("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4)],
        Agents =
        [
            new("Hodor", "house:hodor", null)
            {
                Presence =
                [
                    .. Enumerable.Range(0, count).Select(i => new PresenceView("sleeping", "sleeping", null, false, null, $"Hodor (b{i})") { WorktreePath = $"C:/work/{count - i}", Branch = $"b{i}" }),
                    new PresenceView("working", "welding", "construction-site:004-map-ui-shell", true, null, "Hodor (main)") { WorktreePath = "C:/work/9", Branch = "main" },
                ],
            },
            new("Floyd", "house:floyd", null) { Presence = [new PresenceView("working", "welding", "construction-site:004-map-ui-shell", true, null, null)] },
        ],
        Warnings = count > 1 ? [new WarningView("store-missing", null, "gone")] : [],
    };

    /// <summary>A sprite for the given keys, or for every key when none is given.</summary>
    private sealed class Sprites(params SpriteKey[] keys) : ISpriteSet
    {
        public SpriteRef? TryGet(SpriteKey key) => keys.Length == 0 || keys.Contains(key) ? new SpriteRef(key + ".png") : null;
    }
}
